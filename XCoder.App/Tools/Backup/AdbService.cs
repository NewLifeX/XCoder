using System;
using System.Collections.Generic;
using System.Text;
using NewLife;

namespace NewLife.XCoder.Tools.Backup;

/// <summary>一台通过 adb 连接的设备</summary>
/// <param name="Serial">设备序列号（-s 参数用）</param>
/// <param name="State">状态，device / offline / unauthorized</param>
/// <param name="Model">型号描述，可能为空</param>
public sealed record AdbDevice(String Serial, String State, String Model = "")
{
    /// <summary>是否可以直接操作（已授权且在线）</summary>
    public Boolean IsReady => String.Equals(State, "device", StringComparison.OrdinalIgnoreCase);
}

/// <summary>adb 命令构建与输出解析</summary>
/// <remarks>
/// 手机备份依赖手机上打开的「USB 调试」以及电脑上的 adb。
/// 这里只做纯字符串构建与文本解析，便于在没有真机时也能测试；
/// 真正执行由 <see cref="Services.ProcessRunner"/> 负责。
/// </remarks>
public static class AdbService
{
    /// <summary>构建「列出设备」命令</summary>
    /// <returns>命令文本</returns>
    public static String BuildDevicesCommand() => "adb devices -l";

    /// <summary>构建「从手机拉取目录」命令</summary>
    /// <param name="remotePath">手机上的路径，如 /sdcard/DCIM</param>
    /// <param name="localDir">本地目标目录</param>
    /// <param name="serial">设备序列号，多设备时必填</param>
    /// <returns>命令文本</returns>
    public static String BuildPullCommand(String remotePath, String localDir, String? serial = null)
    {
        if (remotePath.IsNullOrWhiteSpace()) throw new ArgumentException("手机路径不能为空", nameof(remotePath));
        if (localDir.IsNullOrWhiteSpace()) throw new ArgumentException("本地目录不能为空", nameof(localDir));

        var sb = new StringBuilder("adb");
        if (!serial.IsNullOrWhiteSpace()) sb.Append(" -s ").Append(Quote(serial!.Trim()));
        sb.Append(" pull ").Append(Quote(remotePath.Trim())).Append(' ').Append(Quote(localDir.Trim()));

        return sb.ToString();
    }

    /// <summary>构建「整机备份」命令（adb backup，需在手机上确认）</summary>
    /// <param name="outputFile">输出的 .ab 文件路径</param>
    /// <param name="serial">设备序列号</param>
    /// <param name="withApk">是否包含安装包</param>
    /// <param name="withShared">是否包含外部存储</param>
    /// <returns>命令文本</returns>
    public static String BuildBackupCommand(String outputFile, String? serial = null, Boolean withApk = false, Boolean withShared = false)
    {
        if (outputFile.IsNullOrWhiteSpace()) throw new ArgumentException("输出文件不能为空", nameof(outputFile));

        var sb = new StringBuilder("adb");
        if (!serial.IsNullOrWhiteSpace()) sb.Append(" -s ").Append(Quote(serial!.Trim()));
        sb.Append(" backup -f ").Append(Quote(outputFile.Trim()));
        sb.Append(withApk ? " -apk" : " -noapk");
        sb.Append(withShared ? " -shared" : " -noshared");
        sb.Append(" -all");

        return sb.ToString();
    }

    /// <summary>解析 <c>adb devices -l</c> 的输出</summary>
    /// <param name="text">命令输出</param>
    /// <returns>设备清单，保持原顺序</returns>
    public static IReadOnlyList<AdbDevice> ParseDevices(String? text)
    {
        var list = new List<AdbDevice>();
        if (text.IsNullOrWhiteSpace()) return list;

        foreach (var raw in text!.Split('\n'))
        {
            var line = raw.Trim().TrimEnd('\r');
            if (line.Length == 0) continue;
            if (line.StartsWith("List of devices", StringComparison.OrdinalIgnoreCase)) continue;
            if (line.StartsWith("*", StringComparison.Ordinal)) continue;      // * daemon started successfully

            var parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;

            var serial = parts[0];
            var state = parts[1];

            // 允许 device / offline / unauthorized 等状态；其它视为无效行
            var known = state is "device" or "offline" or "unauthorized" or "recovery" or "sideload" or "bootloader";
            if (!known) continue;

            var model = "";
            for (var i = 2; i < parts.Length; i++)
            {
                if (parts[i].StartsWith("model:", StringComparison.Ordinal))
                {
                    model = parts[i][6..].Replace('_', ' ');
                    break;
                }
            }

            list.Add(new AdbDevice(serial, state, model));
        }

        return list;
    }

    /// <summary>把设备清单转成一行说明，便于直接写日志</summary>
    /// <param name="devices">设备清单</param>
    /// <returns>说明文本</returns>
    public static String Describe(IReadOnlyList<AdbDevice>? devices)
    {
        if (devices == null || devices.Count == 0) return "未发现设备（请确认已开启 USB 调试并授权）";

        var sb = new StringBuilder();
        sb.Append("发现 ").Append(devices.Count).Append(" 台设备：");
        foreach (var device in devices)
        {
            sb.Append("\r\n  ").Append(device.Serial).Append(" [").Append(device.State).Append(']');
            if (!device.Model.IsNullOrEmpty()) sb.Append(' ').Append(device.Model);
            if (!device.IsReady) sb.Append("（未就绪）");
        }

        return sb.ToString();
    }

    /// <summary>按平台给出 adb 缺失时的安装提示</summary>
    /// <param name="isWindows">是否 Windows</param>
    /// <param name="isMacOS">是否 macOS</param>
    /// <returns>提示文本</returns>
    public static String InstallHint(Boolean isWindows, Boolean isMacOS)
    {
        if (isWindows) return "未找到 adb，可安装 Android Platform Tools 并加入 PATH（或把 platform-tools 目录放进 PATH）";
        if (isMacOS) return "未找到 adb，可执行：brew install android-platform-tools";

        return "未找到 adb，可执行：sudo apt install android-tools-adb（或 dnf install android-tools）";
    }

    private static String Quote(String value) => value.Contains(' ') ? $"\"{value}\"" : value;
}
