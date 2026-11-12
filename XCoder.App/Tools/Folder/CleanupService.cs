using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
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

    /// <summary>NuGet 包缓存</summary>
    NuGet,

    /// <summary>系统日志 journal</summary>
    Journal,

    /// <summary>轮转日志归档</summary>
    LogArchive,
}

/// <summary>可清理项</summary>
public sealed class CleanupTarget
{
    /// <summary>唯一键</summary>
    public String Key { get; init; } = "";

    /// <summary>显示名称</summary>
    public String Name { get; init; } = "";

    /// <summary>目录路径；回收站在 Windows 下为空表示全部磁盘</summary>
    public String Path { get; set; } = "";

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

    /// <summary>建议做法（如缓存迁移到其他磁盘），可为空</summary>
    public String Suggestion { get; set; } = "";
}

/// <summary>清理结果</summary>
/// <param name="FreedSize">释放字节数</param>
/// <param name="FreedFiles">释放条目数</param>
/// <param name="Failed">删除失败的条目数</param>
/// <param name="RemainingSize">清理后仍占用字节数</param>
public sealed record CleanupResult(Int64 FreedSize, Int64 FreedFiles, Int32 Failed, Int64 RemainingSize);

/// <summary>磁盘清理服务：回收站、临时目录、NuGet 包缓存与系统日志的统计和清理</summary>
/// <remarks>
/// 回收站在 Windows 使用 Shell API 读取/清空，在 macOS/Linux 扫描并清理用户废纸篓；
/// 临时目录只删除目录内容，不删除目录本身，正在使用或无权限的条目会跳过并计数。
/// 轮转日志只删除归档文件，正在写入的 .log 保持不动；journal 使用 journalctl 收缩。
/// 清理属于不可恢复操作，调用方必须先做二次确认。
/// </remarks>
public static class CleanupService
{
    private const UInt32 SHERB_NOCONFIRMATION = 1;
    private const UInt32 SHERB_NOPROGRESSUI = 2;
    private const UInt32 SHERB_NOSOUND = 4;
    private const String LogRoot = "/var/log";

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

        AddNuGetTargets(list, seen);

        if (OperatingSystem.IsLinux())
        {
            var journal = CreateJournalTarget();
            if (journal != null) list.Add(journal);

            if (Directory.Exists(LogRoot)) list.Add(CreateLogArchiveTarget());
        }

        return list;
    }

    /// <summary>NuGet 包缓存：全局包与 HTTP 缓存目录</summary>
    /// <param name="list">可清理项列表</param>
    /// <param name="seen">已加入的目录，避免重复</param>
    private static void AddNuGetTargets(List<CleanupTarget> list, HashSet<String> seen)
    {
        void Add(String key, String name, String? path)
        {
            if (path.IsNullOrWhiteSpace()) return;

            String full;
            try { full = System.IO.Path.GetFullPath(path!); }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException) { return; }

            if (!Directory.Exists(full) || !seen.Add(full)) return;
            list.Add(new CleanupTarget
            {
                Key = key,
                Name = name,
                Path = full,
                Kind = CleanupKind.NuGet,
                Hint = "清理后首次还原会重新下载",
            });
        }

        Add("nuget:global", "NuGet 包缓存", ResolveNuGetDirectory("global-packages", GetNuGetGlobalPackages()));
        Add("nuget:http", "NuGet 下载缓存", ResolveNuGetDirectory("http-cache", GetNuGetHttpCache()));
    }

    private static readonly Dictionary<String, String> _nugetPaths = [];
    private static readonly Object _nugetLock = new();

    /// <summary>解析 NuGet 缓存目录：CLI 结果优先，失败时用环境变量/默认路径</summary>
    /// <param name="kind">global-packages 或 http-cache</param>
    /// <param name="fallback">兜底路径</param>
    private static String ResolveNuGetDirectory(String kind, String fallback)
    {
        lock (_nugetLock)
        {
            if (_nugetPaths.TryGetValue(kind, out var cached)) return cached;
        }

        var path = ResolveNuGetPathByCli(kind);
        if (path.IsNullOrEmpty()) path = fallback;

        lock (_nugetLock) _nugetPaths[kind] = path;
        return path;
    }

    private static String GetNuGetGlobalPackages()
    {
        var env = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
        if (!env.IsNullOrWhiteSpace()) return env!;

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return System.IO.Path.Combine(home, ".nuget", "packages");
    }

    private static String GetNuGetHttpCache()
    {
        var env = Environment.GetEnvironmentVariable("NUGET_HTTP_CACHE_PATH");
        if (!env.IsNullOrWhiteSpace()) return env!;

        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (local.IsNullOrWhiteSpace())
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return System.IO.Path.Combine(home, ".local", "share", "NuGet", "v3-cache");
        }

        return System.IO.Path.Combine(local, "NuGet", "v3-cache");
    }

    private static CleanupTarget CreateJournalTarget()
    {
        var dir = "/var/log/journal";
        var hasDirectory = Directory.Exists(dir);
        if (!hasDirectory && !ExistsInPath("journalctl")) return null;

        return new CleanupTarget
        {
            Key = "log:journal",
            Name = "系统日志（journal）",
            Path = hasDirectory ? dir : "",
            Kind = CleanupKind.Journal,
            Hint = "保留最近 3 天",
        };
    }

    private static CleanupTarget CreateLogArchiveTarget() => new()
    {
        Key = "log:archive",
        Name = "日志归档（/var/log）",
        Path = LogRoot,
        Kind = CleanupKind.LogArchive,
        Hint = "只清理轮转的旧日志",
    };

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
            switch (target.Kind)
            {
                case CleanupKind.RecycleBin:
                    MeasureRecycleBin(target);
                    break;
                case CleanupKind.NuGet:
                    MeasureNuGet(target);
                    break;
                case CleanupKind.Journal:
                    MeasureJournal(target);
                    break;
                case CleanupKind.LogArchive:
                    MeasureLogArchives(target);
                    break;
                default:
                    MeasureDirectory(target);
                    break;
            }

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
            return target.Kind switch
            {
                CleanupKind.RecycleBin => ClearRecycleBin(target, token),
                CleanupKind.NuGet => ClearNuGet(target, token),
                CleanupKind.Journal => ClearJournal(target, token),
                CleanupKind.LogArchive => ClearLogArchives(target, token),
                _ => ClearDirectory(target, token),
            };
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

    private static void MeasureNuGet(CleanupTarget target)
    {
        // dotnet 可能被 NuGet.Config 改写到别处，以 CLI 解析结果为准；解析失败时沿用默认位置
        var kind = target.Key == "nuget:http" ? "http-cache" : "global-packages";
        var resolved = ResolveNuGetPathByCli(kind);
        if (!resolved.IsNullOrEmpty()) target.Path = resolved;

        MeasureDirectory(target);
        if (target.Size <= 0) return;

        target.Hint = "清理后首次还原会重新下载";
        target.Suggestion = BuildNuGetSuggestion(target);
    }

    private static String BuildNuGetSuggestion(CleanupTarget target)
    {
        var root = System.IO.Path.GetPathRoot(target.Path);
        if (root.IsNullOrEmpty()) return "";

        // 只在缓存所在盘确实吃紧、且缓存本身不小的时候提示迁移，避免打扰
        var tight = false;
        try
        {
            var drive = new DriveInfo(root!);
            if (drive.IsReady && drive.TotalSize > 0)
            {
                var free = (Double)drive.AvailableFreeSpace / drive.TotalSize;
                tight = free < 0.15;
            }
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException) { }

        if (!tight || target.Size < 1L * 1024 * 1024 * 1024) return "";

        var env = target.Key == "nuget:http" ? "NUGET_HTTP_CACHE_PATH" : "NUGET_PACKAGES";
        var example = System.IO.Path.Combine(FindSpaciousRoot(root!), "nuget-packages");
        return OperatingSystem.IsWindows()
            ? $"可迁移到空间更大的磁盘：setx {env} {example}，重启 VS 后生效"
            : $"可迁移到空间更大的磁盘：把 export {env}={example} 写入 ~/.profile 后重新登录";
    }

    private static String FindSpaciousRoot(String exclude)
    {
        var best = "";
        var bestFree = -1L;
        var skip = exclude.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);

        try
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (!drive.IsReady || drive.DriveType != DriveType.Fixed) continue;

                var name = drive.Name.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
                if (name.Equals(skip, StringComparison.OrdinalIgnoreCase)) continue;
                if (drive.AvailableFreeSpace <= bestFree) continue;

                bestFree = drive.AvailableFreeSpace;
                best = drive.Name;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        return best.Length > 0 ? best : exclude;
    }

    private static void MeasureJournal(CleanupTarget target)
    {
        var size = -1L;
        if (TryRunCapture("journalctl", out var output, "--disk-usage", "--no-pager"))
            size = ParseJournalDiskUsage(output);

        // 没有 journalctl 时退化为直接统计 journal 目录
        if (size < 0 && !target.Path.IsNullOrEmpty() && Directory.Exists(target.Path))
        {
            try
            {
                var result = FolderScanner.Scan(target.Path);
                size = result.TotalSize;
                target.Files = result.TotalFiles;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DirectoryNotFoundException) { }
        }

        if (size < 0)
        {
            target.Size = 0;
            target.Files = 0;
            target.CanClear = false;
            target.Hint = "无法读取系统日志";
            return;
        }

        target.Size = size;
        if (size <= 0)
        {
            target.CanClear = false;
            target.Hint = "日志已是最少";
            return;
        }

        var writable = !target.Path.IsNullOrEmpty() && Directory.Exists(target.Path) && CanWriteDirectory(target.Path);
        target.CanClear = writable;
        target.Hint = writable
            ? "保留最近 3 天的日志"
            : "需要管理员权限：sudo journalctl --vacuum-time=3d";
    }

    private static void MeasureLogArchives(CleanupTarget target)
    {
        var list = EnumerateLogArchives(target.Path, out var skipped);

        var size = 0L;
        foreach (var file in list)
        {
            try { size += new FileInfo(file).Length; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }

        target.Size = size;
        target.Files = list.Count;
        target.CanClear = list.Count > 0;

        if (list.Count == 0) target.Hint = "没有可清理的旧日志";
        else if (skipped > 0) target.Hint = $"只清理轮转归档，已跳过 {skipped} 个无权限目录";
        else if (!Environment.IsPrivilegedProcess) target.Hint = "多数文件需要管理员权限，无权限的会跳过";
        else target.Hint = "只删除轮转归档，正在写入的日志保持不动";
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

    private static CleanupResult ClearNuGet(CleanupTarget target, CancellationToken token)
    {
        var oldSize = target.Size;
        var oldFiles = target.Files;
        var kind = target.Key == "nuget:http" ? "http-cache" : "global-packages";
        var failed = 0;

        // 优先走 dotnet 官方命令，包目录内可能有硬链接与版本目录约定
        if (!TryRun("dotnet", "nuget", "locals", kind, "--clear"))
        {
            if (Directory.Exists(target.Path))
            {
                try { failed = ClearDirectoryContents(target.Path, token); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { failed++; }
            }
        }

        MeasureNuGet(target);
        target.Measured = true;
        return new CleanupResult(
            Math.Max(0, oldSize - target.Size),
            Math.Max(0, oldFiles - target.Files),
            failed,
            target.Size);
    }

    private static CleanupResult ClearJournal(CleanupTarget target, CancellationToken token)
    {
        var oldSize = target.Size;

        token.ThrowIfCancellationRequested();
        if (!TryRun("journalctl", "--vacuum-time=3d"))
            throw new IOException("清理系统日志失败，请在终端执行：sudo journalctl --vacuum-time=3d");

        MeasureJournal(target);
        target.Measured = true;
        return new CleanupResult(Math.Max(0, oldSize - target.Size), 0, 0, target.Size);
    }

    private static CleanupResult ClearLogArchives(CleanupTarget target, CancellationToken token)
    {
        var oldSize = target.Size;
        var oldFiles = target.Files;
        var failed = 0;

        foreach (var file in EnumerateLogArchives(target.Path, out _))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                File.Delete(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                failed++;
            }
        }

        MeasureLogArchives(target);
        target.Measured = true;
        return new CleanupResult(
            Math.Max(0, oldSize - target.Size),
            Math.Max(0, oldFiles - target.Files),
            failed,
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

    #region 解析
    /// <summary>解析 journalctl --disk-usage 的输出</summary>
    /// <param name="output">命令输出，如“Archived and active journals take up 147.3M in the file system.”</param>
    /// <returns>占用字节数；无法解析时返回 -1</returns>
    /// <remarks>输出受系统语言影响，调用方应设置 LC_ALL=C 保证英文格式。</remarks>
    public static Int64 ParseJournalDiskUsage(String output)
    {
        if (output.IsNullOrWhiteSpace()) return -1;

        var index = output.IndexOf("take up", StringComparison.OrdinalIgnoreCase);
        if (index < 0) return -1;

        var rest = output[(index + "take up".Length)..].Trim();
        var token = new String(rest.TakeWhile(c => !Char.IsWhiteSpace(c)).ToArray());
        if (token.IsNullOrEmpty()) return -1;

        var unit = 1L;
        // journalctl 形如 147.3M 或 0B
        if (token.Length > 1 && Char.ToUpperInvariant(token[^1]) == 'B') token = token[..^1];

        if (token.Length > 0)
        {
            var last = Char.ToUpperInvariant(token[^1]);
            if (last is 'K' or 'M' or 'G' or 'T' or 'P')
            {
                unit = last switch
                {
                    'K' => 1L << 10,
                    'M' => 1L << 20,
                    'G' => 1L << 30,
                    'T' => 1L << 40,
                    _ => 1L << 50,
                };
                token = token[..^1];
            }
        }

        return Double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? (Int64)(value * unit)
            : -1;
    }

    /// <summary>判断文件名是否为轮转日志归档（可安全删除的旧日志）</summary>
    /// <param name="fileName">文件名（不含目录）</param>
    /// <returns>是否为归档文件</returns>
    /// <remarks>正在写入的 syslog、auth.log 等不算归档，只认压缩件与数字轮转后缀。</remarks>
    public static Boolean IsLogArchive(String fileName)
    {
        if (fileName.IsNullOrWhiteSpace()) return false;

        if (fileName.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ||
            fileName.EndsWith(".xz", StringComparison.OrdinalIgnoreCase) ||
            fileName.EndsWith(".bz2", StringComparison.OrdinalIgnoreCase) ||
            fileName.EndsWith(".zst", StringComparison.OrdinalIgnoreCase) ||
            fileName.EndsWith(".old", StringComparison.OrdinalIgnoreCase) ||
            fileName.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) ||
            fileName.EndsWith(".prev", StringComparison.OrdinalIgnoreCase))
            return true;

        // syslog.1、daemon.log.3 这类数字轮转后缀
        var dot = fileName.LastIndexOf('.');
        if (dot <= 0 || dot == fileName.Length - 1) return false;

        return Int32.TryParse(fileName[(dot + 1)..], out var index) && index >= 0;
    }

    private static List<String> EnumerateLogArchives(String root, out Int32 skipped)
    {
        var list = new List<String>();
        var skip = 0;

        if (root.IsNullOrWhiteSpace() || !Directory.Exists(root))
        {
            skipped = 0;
            return list;
        }

        var stack = new Stack<(String Path, Int32 Depth)>();
        stack.Push((root, 0));
        while (stack.Count > 0)
        {
            var (dir, depth) = stack.Pop();
            try
            {
                foreach (var entry in new DirectoryInfo(dir).EnumerateFileSystemInfos())
                {
                    // 符号链接可能指向别处，一律跳过
                    if (entry.LinkTarget != null) continue;

                    if (entry is DirectoryInfo sub)
                    {
                        if (depth >= 4) continue;
                        // journal 是二进制日志，由 journal 清理项单独处理
                        if (sub.Name.Equals("journal", StringComparison.OrdinalIgnoreCase)) continue;

                        stack.Push((sub.FullName, depth + 1));
                    }
                    else if (IsLogArchive(entry.Name))
                    {
                        list.Add(entry.FullName);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                skip++;
            }
        }

        skipped = skip;
        return list;
    }

    private static Boolean ExistsInPath(String file)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (path.IsNullOrWhiteSpace()) return false;

        foreach (var dir in path!.Split(System.IO.Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                if (File.Exists(System.IO.Path.Combine(dir, file))) return true;
            }
            catch (Exception ex) when (ex is ArgumentException or IOException) { }
        }

        return false;
    }

    private static String ResolveNuGetPathByCli(String kind)
    {
        if (!TryRunCapture("dotnet", out var output, "nuget", "locals", kind, "--list")) return "";

        var prefix = kind + ":";
        foreach (var line in output.Split('\n'))
        {
            var text = line.Trim();
            if (!text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;

            var path = text[prefix.Length..].Trim();
            if (path.Length > 0 && Directory.Exists(path)) return path;
        }

        return "";
    }

    private static Boolean TryRunCapture(String file, out String output, params String[] args)
    {
        output = "";
        try
        {
            var psi = new ProcessStartInfo(file)
            {
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            // 固定英文输出，便于解析 journal 等单位文本
            psi.Environment["LC_ALL"] = "C";
            psi.Environment["LANG"] = "C";
            foreach (var arg in args) psi.ArgumentList.Add(arg);

            using var process = Process.Start(psi);
            if (process == null) return false;

            var error = process.StandardError.ReadToEndAsync();
            output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            error.Wait();
            return process.ExitCode == 0;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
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
