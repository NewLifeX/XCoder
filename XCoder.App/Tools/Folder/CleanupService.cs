using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using NewLife;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>可清理项类型</summary>
public enum CleanupKind
{
    /// <summary>回收站</summary>
    RecycleBin,

    /// <summary>临时目录或缓存目录</summary>
    Temp,
}

/// <summary>可清理项</summary>
public sealed class CleanupTarget
{
    /// <summary>唯一键</summary>
    public String Key { get; init; } = "";

    /// <summary>显示名称</summary>
    public String Name { get; init; } = "";

    /// <summary>目录路径；回收站在 Windows 下为空表示全部磁盘</summary>
    public String Path { get; init; } = "";

    /// <summary>类型</summary>
    public CleanupKind Kind { get; init; }

    /// <summary>已统计大小（字节）</summary>
    public Int64 Size { get; set; }

    /// <summary>文件/条目数</summary>
    public Int64 Files { get; set; }

    /// <summary>是否已统计</summary>
    public Boolean Measured { get; set; }

    /// <summary>是否允许清理</summary>
    public Boolean CanClear { get; set; }

    /// <summary>提示或不可清理原因</summary>
    public String Hint { get; set; } = "";
}

/// <summary>清理结果</summary>
/// <param name="FreedSize">释放字节数</param>
/// <param name="FreedFiles">释放条目数</param>
/// <param name="Failed">删除失败的条目数</param>
/// <param name="RemainingSize">清理后仍占用字节数</param>
public sealed record CleanupResult(Int64 FreedSize, Int64 FreedFiles, Int32 Failed, Int64 RemainingSize);

/// <summary>磁盘清理服务：回收站与常见临时目录的统计和清理</summary>
/// <remarks>
/// 回收站在 Windows 使用 Shell API 读取/清空，在 macOS/Linux 扫描并清理用户废纸篓；
/// 临时目录只删除目录内容，不删除目录本身，正在使用或无权限的条目会跳过并计数。
/// 清理属于不可恢复操作，调用方必须先做二次确认。
/// </remarks>
public static class CleanupService
{
    private const UInt32 SHERB_NOCONFIRMATION = 1;
    private const UInt32 SHERB_NOPROGRESSUI = 2;
    private const UInt32 SHERB_NOSOUND = 4;

    private static readonly StringComparer _pathComparer = OperatingSystem.IsLinux()
        ? StringComparer.Ordinal
        : StringComparer.OrdinalIgnoreCase;

    /// <summary>创建当前平台的可清理项清单（尚未统计大小）</summary>
    /// <returns>可清理项</returns>
    public static IReadOnlyList<CleanupTarget> CreateTargets()
    {
        var list = new List<CleanupTarget>
        {
            new()
            {
                Key = "recycle",
                Name = "回收站",
                Path = GetRecyclePath(),
                Kind = CleanupKind.RecycleBin,
                Hint = "清空后无法恢复",
            },
        };

        var seen = new HashSet<String>(_pathComparer);
        void Add(String key, String name, String? path)
        {
            if (path.IsNullOrWhiteSpace()) return;

            String full;
            try { full = System.IO.Path.GetFullPath(path!); }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException) { return; }

            if (!seen.Add(full)) return;
            list.Add(new CleanupTarget
            {
                Key = key,
                Name = name,
                Path = full,
                Kind = CleanupKind.Temp,
                Hint = "正在使用的文件会跳过",
            });
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        if (OperatingSystem.IsWindows())
        {
            Add("temp:user", "临时文件（当前用户）", System.IO.Path.GetTempPath());
            Add("temp:windows", "Windows 临时目录", System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"));
        }
        else if (OperatingSystem.IsMacOS())
        {
            Add("temp:system", "系统临时目录", System.IO.Path.GetTempPath());
            Add("cache:user", "用户缓存", System.IO.Path.Combine(home, "Library", "Caches"));
        }
        else
        {
            Add("temp:system", "系统临时目录", "/tmp");
            Add("temp:var", "系统临时目录（/var/tmp）", "/var/tmp");

            var cache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
            if (cache.IsNullOrEmpty()) cache = System.IO.Path.Combine(home, ".cache");
            Add("cache:user", "用户缓存", cache);
        }

        return list;
    }

    /// <summary>统计可清理项大小</summary>
    /// <param name="target">可清理项</param>
    /// <param name="token">取消令牌</param>
    /// <returns>任务</returns>
    public static Task MeasureAsync(CleanupTarget target, CancellationToken token = default)
    {
        if (target == null) throw new ArgumentNullException(nameof(target));

        return Task.Run(() =>
        {
            token.ThrowIfCancellationRequested();
            if (target.Kind == CleanupKind.RecycleBin) MeasureRecycleBin(target);
            else MeasureDirectory(target);

            target.Measured = true;
        }, token);
    }

    /// <summary>清理可清理项</summary>
    /// <param name="target">可清理项</param>
    /// <param name="token">取消令牌</param>
    /// <returns>清理结果</returns>
    public static Task<CleanupResult> ClearAsync(CleanupTarget target, CancellationToken token = default)
    {
        if (target == null) throw new ArgumentNullException(nameof(target));

        return Task.Run(() =>
        {
            token.ThrowIfCancellationRequested();
            return target.Kind == CleanupKind.RecycleBin
                ? ClearRecycleBin(target, token)
                : ClearDirectory(target, token);
        }, token);
    }

    #region 统计
    private static void MeasureRecycleBin(CleanupTarget target)
    {
        if (OperatingSystem.IsWindows())
        {
            var info = new SHQUERYRBINFO { cbSize = Marshal.SizeOf<SHQUERYRBINFO>() };
            var hr = 0;
            try { RunWindowsShell(() => hr = SHQueryRecycleBin(null, ref info)); }
            catch (Exception ex)
            {
                target.Size = 0;
                target.Files = 0;
                target.CanClear = false;
                target.Hint = "无法读取回收站：" + ex.Message;
                return;
            }

            if (hr != 0)
            {
                target.Size = 0;
                target.Files = 0;
                target.CanClear = false;
                target.Hint = "无法读取回收站（可能需要管理员权限）";
                return;
            }

            target.Size = info.i64Size;
            target.Files = info.i64NumItems;
            target.CanClear = info.i64Size > 0;
            target.Hint = target.CanClear ? "清空后无法恢复" : "回收站为空";
            return;
        }

        var files = OperatingSystem.IsMacOS() ? target.Path : System.IO.Path.Combine(target.Path, "files");
        MeasurePath(target, files, "回收站为空");
    }

    private static void MeasureDirectory(CleanupTarget target)
    {
        if (target.Path.IsNullOrWhiteSpace() || !Directory.Exists(target.Path))
        {
            target.Size = 0;
            target.Files = 0;
            target.CanClear = false;
            target.Hint = "目录不存在";
            return;
        }

        MeasurePath(target, target.Path, "目录为空");
        if (target.Size > 0)
        {
            target.CanClear = CanWriteDirectory(target.Path);
            if (!target.CanClear) target.Hint = "需要管理员权限或目录不可写";
        }
    }

    private static void MeasurePath(CleanupTarget target, String path, String emptyHint)
    {
        if (!Directory.Exists(path))
        {
            target.Size = 0;
            target.Files = 0;
            target.CanClear = false;
            target.Hint = emptyHint;
            return;
        }

        try
        {
            var result = FolderScanner.Scan(path);
            target.Size = result.TotalSize;
            target.Files = result.TotalFiles;
            target.CanClear = target.Size > 0;
            target.Hint = target.Size > 0
                ? result.Skipped > 0 ? $"部分目录无权限，已跳过 {result.Skipped} 个" : "清理后无法恢复"
                : emptyHint;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DirectoryNotFoundException)
        {
            target.Size = 0;
            target.Files = 0;
            target.CanClear = false;
            target.Hint = "无法读取：" + ex.Message;
        }
    }
    #endregion

    #region 清理
    private static CleanupResult ClearRecycleBin(CleanupTarget target, CancellationToken token)
    {
        var oldSize = target.Size;
        var oldFiles = target.Files;

        if (OperatingSystem.IsWindows())
        {
            var hr = 0;
            RunWindowsShell(() => hr = SHEmptyRecycleBin(IntPtr.Zero, null, SHERB_NOCONFIRMATION | SHERB_NOPROGRESSUI | SHERB_NOSOUND));
            if (hr != 0) throw new IOException($"清空回收站失败（错误码 0x{hr:X}）");
        }
        else if (OperatingSystem.IsMacOS())
        {
            if (!TryRun("osascript", "-e", "tell application \"Finder\" to empty trash"))
            {
                if (Directory.Exists(target.Path)) ClearDirectoryContents(target.Path, token);
            }
        }
        else
        {
            if (!TryRun("gio", "trash", "--empty"))
            {
                var root = target.Path;
                var files = System.IO.Path.Combine(root, "files");
                var info = System.IO.Path.Combine(root, "info");
                if (Directory.Exists(files)) ClearDirectoryContents(files, token);
                if (Directory.Exists(info)) ClearDirectoryContents(info, token);
            }
        }

        MeasureRecycleBin(target);
        target.Measured = true;
        return new CleanupResult(
            Math.Max(0, oldSize - target.Size),
            Math.Max(0, oldFiles - target.Files),
            0,
            target.Size);
    }

    private static CleanupResult ClearDirectory(CleanupTarget target, CancellationToken token)
    {
        var oldSize = target.Size;
        var oldFiles = target.Files;
        var failed = 0;

        if (Directory.Exists(target.Path))
        {
            try { failed = ClearDirectoryContents(target.Path, token); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { failed++; }
        }

        MeasureDirectory(target);
        target.Measured = true;
        return new CleanupResult(
            Math.Max(0, oldSize - target.Size),
            Math.Max(0, oldFiles - target.Files),
            failed,
            target.Size);
    }

    private static Int32 ClearDirectoryContents(String path, CancellationToken token)
    {
        var failed = 0;
        try
        {
            foreach (var entry in Directory.EnumerateFileSystemEntries(path))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    DeleteEntry(entry);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
                {
                    failed++;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            failed++;
        }

        return failed;
    }

    private static void DeleteEntry(String path)
    {
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.Directory) != 0)
        {
            // 链接只删除链接本身，避免递归目标
            Directory.Delete(path, (attributes & FileAttributes.ReparsePoint) == 0);
        }
        else
        {
            try
            {
                File.Delete(path);
            }
            catch (UnauthorizedAccessException)
            {
                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
            }
        }
    }

    private static Boolean CanWriteDirectory(String path)
    {
        try
        {
            var probe = System.IO.Path.Combine(path, "." + Guid.NewGuid().ToString("N") + ".tmp");
            using (var stream = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.WriteByte(0);
            }
            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return false;
        }
    }
    #endregion

    #region 平台
    private static String GetRecyclePath()
    {
        if (OperatingSystem.IsWindows()) return "";

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsMacOS()) return System.IO.Path.Combine(home, ".Trash");

        var data = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (data.IsNullOrEmpty()) data = System.IO.Path.Combine(home, ".local", "share");
        return System.IO.Path.Combine(data!, "Trash");
    }

    private static void RunWindowsShell(Action action)
    {
        if (!OperatingSystem.IsWindows() || Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
        {
            action();
            return;
        }

        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }

    private static Boolean TryRun(String file, params String[] args)
    {
        try
        {
            var psi = new ProcessStartInfo(file)
            {
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            foreach (var arg in args) psi.ArgumentList.Add(arg);

            using var process = Process.Start(psi);
            if (process == null) return false;

            var error = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.ReadToEndAsync();
            process.WaitForExit();
            Task.WaitAll(error, output);
            return process.ExitCode == 0;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            return false;
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHQUERYRBINFO
    {
        public Int32 cbSize;
        public Int64 i64Size;
        public Int64 i64NumItems;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern Int32 SHQueryRecycleBin(String? pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern Int32 SHEmptyRecycleBin(IntPtr hwnd, String? pszRootPath, UInt32 dwFlags);
    #endregion
}
