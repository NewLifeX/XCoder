using System;
using System.Collections.Generic;
using System.IO;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>本机驱动器信息</summary>
/// <param name="Root">根路径，如 C:\ 或 /</param>
/// <param name="Label">卷标，未就绪时为空</param>
/// <param name="TotalSize">总容量（字节），未就绪时为 0</param>
/// <param name="FreeSpace">可用空间（字节），未就绪时为 0</param>
/// <param name="IsReady">是否已就绪</param>
public sealed record FolderDrive(String Root, String Label, Int64 TotalSize, Int64 FreeSpace, Boolean IsReady)
{
    /// <summary>枚举本机磁盘驱动器，过滤光驱与虚拟目录</summary>
    /// <returns>驱动器列表；无可用驱动器时返回空列表</returns>
    public static IReadOnlyList<FolderDrive> GetDrives()
    {
        var list = new List<FolderDrive>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            if (drive.DriveType is not (DriveType.Fixed or DriveType.Removable or DriveType.Network)) continue;

            // Unix 下 DriveInfo 会把 /proc、/sys 等伪文件系统也当作 Fixed，需排除
            if (!OperatingSystem.IsWindows())
            {
                var root = drive.RootDirectory.FullName.TrimEnd('/');
                if (root.StartsWith("/proc") || root.StartsWith("/sys") || root.StartsWith("/dev") ||
                    root.StartsWith("/run") && !root.StartsWith("/run/media")) continue;
            }

            var ready = false;
            try { ready = drive.IsReady; } catch { }

            String label = "";
            Int64 total = 0;
            Int64 free = 0;
            if (ready)
            {
                try { label = drive.VolumeLabel; } catch { }
                try { total = drive.TotalSize; } catch { }
                try { free = drive.AvailableFreeSpace; } catch { }
            }

            list.Add(new FolderDrive(drive.RootDirectory.FullName, label, total, free, ready));
        }

        list.Sort((a, b) => String.Compare(a.Root, b.Root, StringComparison.OrdinalIgnoreCase));
        return list;
    }
}
