using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NewLife;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>删除方式</summary>
public enum DeleteMode
{
    /// <summary>移入回收站/废纸篓，可恢复</summary>
    Recycle,

    /// <summary>永久删除，不可恢复</summary>
    Permanent,
}

/// <summary>文件与目录删除：默认走系统回收站，永久删除需调用方二次确认</summary>
/// <remarks>
/// Windows 使用 Shell 的 SHFileOperation(FOF_ALLOWUNDO) 移入回收站；macOS 优先 Finder 移入废纸篓，
/// 失败时回退到 ~/.Trash；Linux 优先 gio trash，失败时按 freedesktop Trash 规范写入 ~/.local/share/Trash。
/// 网络位置与部分移动介质没有回收站，调用方应根据 <see cref="CanRecycle"/> 提示用户。
/// </remarks>
public static class DeleteService
{
    private const UInt32 FO_DELETE = 3;
    private const UInt16 FOF_SILENT = 0x0004;
    private const UInt16 FOF_NOCONFIRMATION = 0x0010;
    private const UInt16 FOF_ALLOWUNDO = 0x0040;
    private const UInt16 FOF_NOERRORUI = 0x0400;

    /// <summary>检查路径是否允许删除（拒绝根目录、系统目录、应用目录与用户主目录）</summary>
    /// <param name="path">目标路径</param>
    /// <param name="reason">不允许时的原因</param>
    /// <returns>是否允许删除</returns>
    public static Boolean CanDelete(String path, out String reason)
    {
        reason = "";
        if (path.IsNullOrEmpty())
        {
            reason = "路径为空";
            return false;
        }

        String full;
        try { full = Path.GetFullPath(path); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or IOException)
        {
            reason = "路径无效";
            return false;
        }

        var trimmed = TrimEnd(full);
        var root = TrimEnd(Path.GetPathRoot(full) ?? "");
        if (trimmed.Length == 0 || String.Equals(trimmed, root, PathComparison))
        {
            reason = "不能删除磁盘根目录";
            return false;
        }

        if (!File.Exists(full) && !Directory.Exists(full))
        {
            reason = "路径不存在";
            return false;
        }

        if (IsProtectedPath(full))
        {
            reason = "系统或应用目录受保护";
            return false;
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!home.IsNullOrEmpty() && PathEquals(full, home))
        {
            reason = "不能删除用户主目录";
            return false;
        }

        var app = AppContext.BaseDirectory;
        if (!app.IsNullOrEmpty() && IsSameOrChild(app!, full))
        {
            reason = "不能删除正在运行的应用目录";
            return false;
        }

        return true;
    }

    /// <summary>检查目标所在位置是否支持回收站</summary>
    /// <param name="path">目标路径</param>
    /// <param name="reason">不支持时的原因</param>
    /// <returns>是否支持</returns>
    public static Boolean CanRecycle(String path, out String reason)
    {
        reason = "";
        if (path.IsNullOrEmpty()) return false;

        if (OperatingSystem.IsWindows())
        {
            try
            {
                var root = Path.GetPathRoot(path);
                if (root.IsNullOrEmpty()) { reason = "无法识别所在磁盘"; return false; }
                if (root.StartsWith(@"\\", StringComparison.Ordinal))
                {
                    reason = "网络位置没有回收站";
                    return false;
                }

                var drive = new DriveInfo(root);
                if (drive.DriveType is DriveType.Network)
                {
                    reason = "网络位置没有回收站";
                    return false;
                }

                if (drive.DriveType is DriveType.CDRom or DriveType.NoRootDirectory or DriveType.Unknown)
                {
                    reason = "该磁盘不支持回收站";
                    return false;
                }

                return true;
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
            {
                reason = "无法访问回收站";
                return false;
            }
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (home.IsNullOrEmpty())
        {
            reason = "无法定位用户目录";
            return false;
        }

        if (OperatingSystem.IsMacOS())
        {
            var trash = Path.Combine(home, ".Trash");
            if (CanWriteDirectory(trash)) return true;

            reason = "废纸篓不可写";
            return false;
        }

        // Linux：gio 会处理挂载点回收站；没有 gio 时使用用户主目录回收站
        if (HasCommand("gio")) return true;

        var data = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (data.IsNullOrEmpty()) data = Path.Combine(home, ".local", "share");
        var linuxTrash = Path.Combine(data!, "Trash");
        if (CanWriteDirectory(linuxTrash)) return true;

        reason = "回收站不可写";
        return false;
    }

    /// <summary>取当前平台的回收站说明</summary>
    /// <returns>面向用户的提示</returns>
    public static String GetRecycleHint()
    {
        if (OperatingSystem.IsWindows())
            return "将移入回收站，可从回收站还原。网络位置或部分移动盘可能直接永久删除。";
        if (OperatingSystem.IsMacOS())
            return "将移入废纸篓，可从废纸篓还原。";
        return "将移入回收站（~/.local/share/Trash），可从文件管理器还原。";
    }

    /// <summary>删除文件或目录</summary>
    /// <param name="path">目标路径</param>
    /// <param name="isDirectory">是否为目录</param>
    /// <param name="mode">删除方式</param>
    /// <param name="token">取消令牌</param>
    /// <returns>任务</returns>
    public static async Task DeleteAsync(String path, Boolean isDirectory, DeleteMode mode, CancellationToken token = default)
    {
        if (!CanDelete(path, out var reason)) throw new InvalidOperationException(reason);

        if (mode == DeleteMode.Permanent)
        {
            await Task.Run(() => PermanentDelete(path, isDirectory), token).ConfigureAwait(false);
            return;
        }

        if (!CanRecycle(path, out reason)) throw new InvalidOperationException(reason);

        if (OperatingSystem.IsWindows())
        {
            await Task.Run(() => RecycleWindows(path), token).ConfigureAwait(false);
        }
        else if (OperatingSystem.IsMacOS())
        {
            if (!await TryFinderTrashAsync(path, token).ConfigureAwait(false))
            {
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                await Task.Run(() => MoveToTrash(path, Path.Combine(home, ".Trash"), false), token).ConfigureAwait(false);
            }
        }
        else
        {
            if (!await TryGioTrashAsync(path, token).ConfigureAwait(false))
            {
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                var data = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
                if (data.IsNullOrEmpty()) data = Path.Combine(home, ".local", "share");
                await Task.Run(() => MoveToTrash(path, Path.Combine(data!, "Trash"), true), token).ConfigureAwait(false);
            }
        }
    }

    #region Windows
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public UInt32 wFunc;
        public String pFrom;
        public String pTo;
        public UInt16 fFlags;
        public Int32 fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public String lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern Int32 SHFileOperation(ref SHFILEOPSTRUCT lpFileOp);

    private static void RecycleWindows(String path)
    {
        var op = new SHFILEOPSTRUCT
        {
            wFunc = FO_DELETE,
            pFrom = path + '\0' + '\0',
            pTo = "",
            fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI,
        };

        var result = SHFileOperation(ref op);
        if (op.fAnyOperationsAborted != 0) throw new OperationCanceledException();
        if (result != 0) throw new IOException($"移入回收站失败（错误码 0x{result:X}）");
    }
    #endregion

    #region 跨平台回收站
    private static async Task<Boolean> TryFinderTrashAsync(String path, CancellationToken token)
    {
        try
        {
            var escaped = path.Replace("\\", "\\\\").Replace("\"", "\\\"");
            var script = $"tell application \"Finder\" to delete POSIX file \"{escaped}\"";
            var psi = new ProcessStartInfo("osascript")
            {
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("-e");
            psi.ArgumentList.Add(script);

            using var process = Process.Start(psi);
            if (process == null) return false;

            var errorTask = process.StandardError.ReadToEndAsync(token);
            await process.WaitForExitAsync(token).ConfigureAwait(false);
            _ = await errorTask.ConfigureAwait(false);
            return process.ExitCode == 0;
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException or OperationCanceledException)
        {
            if (ex is OperationCanceledException) throw;
            return false;
        }
    }

    private static async Task<Boolean> TryGioTrashAsync(String path, CancellationToken token)
    {
        try
        {
            var psi = new ProcessStartInfo("gio")
            {
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("trash");
            psi.ArgumentList.Add("--");
            psi.ArgumentList.Add(path);

            using var process = Process.Start(psi);
            if (process == null) return false;

            var errorTask = process.StandardError.ReadToEndAsync(token);
            await process.WaitForExitAsync(token).ConfigureAwait(false);
            _ = await errorTask.ConfigureAwait(false);
            return process.ExitCode == 0;
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException or OperationCanceledException)
        {
            if (ex is OperationCanceledException) throw;
            return false;
        }
    }

    private static void MoveToTrash(String path, String trashRoot, Boolean linux)
    {
        var files = Path.Combine(trashRoot, "files");
        var info = Path.Combine(trashRoot, "info");
        Directory.CreateDirectory(files);
        if (linux) Directory.CreateDirectory(info);

        var name = Path.GetFileName(TrimEnd(path));
        if (name.IsNullOrEmpty()) name = "item";

        var unique = name;
        for (var i = 2; File.Exists(Path.Combine(files, unique)) || Directory.Exists(Path.Combine(files, unique)); i++)
        {
            unique = $"{name}.{i}";
        }

        var target = Path.Combine(files, unique);
        MovePath(path, target);

        if (!linux) return;

        try
        {
            var content = "[Trash Info]\nPath=" + EscapeTrashPath(path) + "\nDeletionDate=" +
                DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss") + "\n";
            File.WriteAllText(Path.Combine(info, unique + ".trashinfo"), content, new UTF8Encoding(false));
        }
        catch
        {
            // 信息文件写入失败时回滚，避免条目无法还原
            try { MovePath(target, path); } catch { }
            throw;
        }
    }

    private static void MovePath(String source, String target)
    {
        if (Directory.Exists(source))
        {
            try
            {
                Directory.Move(source, target);
            }
            catch (IOException)
            {
                CopyDirectory(source, target);
                Directory.Delete(source, true);
            }
        }
        else
        {
            try
            {
                File.Move(source, target);
            }
            catch (IOException)
            {
                File.Copy(source, target, false);
                File.Delete(source);
            }
        }
    }

    private static void CopyDirectory(String source, String target)
    {
        Directory.CreateDirectory(target);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            var dest = Path.Combine(target, Path.GetFileName(file));
            File.Copy(file, dest, false);
            try { File.SetLastWriteTimeUtc(dest, File.GetLastWriteTimeUtc(file)); } catch { }
        }

        foreach (var dir in Directory.EnumerateDirectories(source))
        {
            CopyDirectory(dir, Path.Combine(target, Path.GetFileName(dir)));
        }
    }

    private static String EscapeTrashPath(String path)
        => Uri.EscapeDataString(path).Replace("%2F", "/").Replace("%2f", "/").Replace("%3A", ":");

    private static Boolean HasCommand(String name)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (path.IsNullOrEmpty()) return false;

        foreach (var dir in path!.Split(Path.PathSeparator))
        {
            if (dir.IsNullOrEmpty()) continue;
            if (File.Exists(Path.Combine(dir, name))) return true;
        }

        return false;
    }

    private static Boolean CanWriteDirectory(String path)
    {
        try
        {
            Directory.CreateDirectory(path);
            var probe = Path.Combine(path, "." + Guid.NewGuid().ToString("N") + ".tmp");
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

    #region 永久删除
    private static void PermanentDelete(String path, Boolean isDirectory)
    {
        if (!isDirectory)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (OperatingSystem.IsWindows() && ex is UnauthorizedAccessException or IOException)
            {
                var attributes = File.GetAttributes(path);
                File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
                File.Delete(path);
            }
            return;
        }

        var dirAttributes = File.GetAttributes(path);
        if ((dirAttributes & FileAttributes.ReparsePoint) != 0)
        {
            // 链接只删链接本身，不递归目标
            Directory.Delete(path, false);
            return;
        }

        try
        {
            Directory.Delete(path, true);
        }
        catch (Exception ex) when (OperatingSystem.IsWindows() && ex is UnauthorizedAccessException or IOException)
        {
            ClearReadOnly(path);
            Directory.Delete(path, true);
        }
    }

    private static void ClearReadOnly(String root)
    {
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            try
            {
                var attributes = File.GetAttributes(file);
                if ((attributes & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(file, attributes & ~FileAttributes.ReadOnly);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }

        try
        {
            var attributes = File.GetAttributes(root);
            if ((attributes & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(root, attributes & ~FileAttributes.ReadOnly);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
    #endregion

    #region 路径判断
    private static readonly StringComparison PathComparison = OperatingSystem.IsLinux()
        ? StringComparison.Ordinal
        : StringComparison.OrdinalIgnoreCase;

    private static String TrimEnd(String path) => path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    private static Boolean PathEquals(String left, String right)
        => String.Equals(TrimEnd(Path.GetFullPath(left)), TrimEnd(Path.GetFullPath(right)), PathComparison);

    private static Boolean IsSameOrChild(String path, String parent)
    {
        var fullPath = TrimEnd(Path.GetFullPath(path));
        var fullParent = TrimEnd(Path.GetFullPath(parent));
        if (String.Equals(fullPath, fullParent, PathComparison)) return true;

        var prefix = fullParent + Path.DirectorySeparatorChar;
        return fullPath.StartsWith(prefix, PathComparison);
    }

    private static Boolean IsProtectedPath(String path)
    {
        String[] protectedPaths;
        if (OperatingSystem.IsWindows())
        {
            protectedPaths =
            [
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.System),
                Environment.GetFolderPath(Environment.SpecialFolder.SystemX86),
            ];
        }
        else if (OperatingSystem.IsMacOS())
        {
            protectedPaths = ["/", "/System", "/Library", "/Applications", "/Users", "/private", "/Volumes"];
        }
        else
        {
            protectedPaths = ["/", "/bin", "/boot", "/dev", "/etc", "/home", "/lib", "/lib64", "/opt", "/proc", "/root", "/run", "/sbin", "/srv", "/sys", "/tmp", "/usr", "/var"];
        }

        var full = TrimEnd(Path.GetFullPath(path));
        foreach (var item in protectedPaths)
        {
            if (item.IsNullOrEmpty()) continue;
            if (String.Equals(full, TrimEnd(Path.GetFullPath(item)), PathComparison)) return true;
        }

        return false;
    }
    #endregion
}
