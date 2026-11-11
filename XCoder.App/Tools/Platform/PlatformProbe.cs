using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace NewLife.XCoder.Tools.Platform;

/// <summary>USB 设备信息</summary>
/// <param name="Name">设备名</param>
/// <param name="VendorId">厂商编号，如 0x0483</param>
/// <param name="ProductId">产品编号，如 0x5740</param>
/// <param name="Bus">总线/位置信息，可为空</param>
public sealed record UsbDevice(String Name, String VendorId, String ProductId, String Bus = "");

/// <summary>USB 枚举：解析各平台命令输出</summary>
public static class UsbProbe
{
    /// <summary>解析 Linux sysfs 设备</summary>
    /// <param name="names">设备目录名，如 1-1</param>
    /// <param name="read">读取文件内容的委托，返回 null 表示不存在</param>
    /// <returns>设备清单</returns>
    public static IReadOnlyList<UsbDevice> ParseLinuxSysfs(IEnumerable<String> names, Func<String, String?> read)
    {
        var list = new List<UsbDevice>();
        if (names == null || read == null) return list;

        foreach (var name in names)
        {
            var vendor = read($"/sys/bus/usb/devices/{name}/idVendor")?.Trim();
            var product = read($"/sys/bus/usb/devices/{name}/idProduct")?.Trim();
            if (String.IsNullOrEmpty(vendor) || String.IsNullOrEmpty(product)) continue;

            var title = read($"/sys/bus/usb/devices/{name}/product")?.Trim();

            list.Add(new UsbDevice(String.IsNullOrEmpty(title) ? name : title!, "0x" + vendor, "0x" + product, name));
        }

        return list;
    }

    /// <summary>解析 macOS system_profiler SPUSBDataType 文本</summary>
    /// <param name="text">命令输出</param>
    /// <returns>设备清单</returns>
    public static IReadOnlyList<UsbDevice> ParseMac(String? text)
    {
        var list = new List<UsbDevice>();
        if (String.IsNullOrWhiteSpace(text)) return list;

        String? name = null;
        foreach (var raw in text!.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;

            if (line.EndsWith(":", StringComparison.Ordinal) && !line.Contains("ID:", StringComparison.Ordinal) && !line.Contains("Speed", StringComparison.Ordinal) && !line.Contains("Current", StringComparison.Ordinal))
            {
                name = line[..^1].Trim();
                continue;
            }

            if (!line.StartsWith("Vendor ID:", StringComparison.OrdinalIgnoreCase)) continue;

            // 形如：Vendor ID: 0x0483  (STMicroelectronics)
            var match = System.Text.RegularExpressions.Regex.Match(line, @"Vendor ID:\s*(0x[0-9a-fA-F]+)", RegexOptions.IgnoreCase);
            if (!match.Success || name == null) continue;

            var vendor = match.Groups[1].Value;
            list.Add(new UsbDevice(name, vendor, "", ""));
        }

        return list;
    }

    /// <summary>解析 Linux arecord -l / aplay -l 输出中的设备行</summary>
    /// <param name="text">命令输出</param>
    /// <returns>设备描述清单（以 card 开头的行）</returns>
    public static IReadOnlyList<String> ParseAlsa(String? text)
    {
        var list = new List<String>();
        if (String.IsNullOrWhiteSpace(text)) return list;

        foreach (var raw in text!.Split('\n'))
        {
            var line = raw.Trim();
            if (!line.StartsWith("card ", StringComparison.OrdinalIgnoreCase)) continue;

            list.Add(line);
        }

        return list;
    }

    /// <summary>解析 macOS system_profiler SPAudioDataType 输出中的设备名</summary>
    /// <param name="text">命令输出</param>
    /// <returns>设备名清单</returns>
    public static IReadOnlyList<String> ParseMacAudio(String? text)
    {
        var list = new List<String>();
        if (String.IsNullOrWhiteSpace(text)) return list;

        foreach (var raw in text!.Split('\n'))
        {
            var line = raw.TrimEnd();
            if (!line.EndsWith(":", StringComparison.Ordinal)) continue;
            if (raw.Length - line.TrimStart().Length < 8) continue;

            var name = line.Trim();
            if (name.StartsWith("Devices", StringComparison.OrdinalIgnoreCase)) continue;
            if (name.StartsWith("Audio", StringComparison.OrdinalIgnoreCase)) continue;

            list.Add(name[..^1].Trim());
        }

        return list;
    }
}

/// <summary>IP 配置命令构建与校验</summary>
public static class IpCommandBuilder
{
    /// <summary>校验 IPv4 地址</summary>
    /// <param name="ip">地址文本</param>
    /// <returns>合法返回 true</returns>
    public static Boolean IsValidIPv4(String? ip)
    {
        if (String.IsNullOrWhiteSpace(ip)) return false;

        var parts = ip!.Split('.');
        if (parts.Length != 4) return false;

        foreach (var part in parts)
        {
            if (part.Length == 0 || part.Length > 3) return false;
            if (!Int32.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var value)) return false;
            if (value > 255) return false;
        }

        return true;
    }

    /// <summary>子网掩码转换为前缀长度</summary>
    /// <param name="mask">如 255.255.255.0</param>
    /// <returns>前缀位数；非法返回 -1</returns>
    public static Int32 MaskToPrefix(String? mask)
    {
        if (!IsValidIPv4(mask)) return -1;

        var value = 0L;
        foreach (var part in mask!.Split('.'))
        {
            value = (value << 8) | (Byte)Int32.Parse(part, CultureInfo.InvariantCulture);
        }

        var prefix = 0;
        var seenZero = false;
        for (var i = 31; i >= 0; i--)
        {
            var bit = (value >> i) & 1;
            if (bit == 1)
            {
                if (seenZero) return -1;
                prefix++;
            }
            else
            {
                seenZero = true;
            }
        }

        return prefix;
    }

    /// <summary>构建静态地址设置命令</summary>
    /// <param name="isWindows">是否 Windows</param>
    /// <param name="isMacOS">是否 macOS</param>
    /// <param name="adapter">网卡名</param>
    /// <param name="ip">IPv4 地址</param>
    /// <param name="mask">子网掩码</param>
    /// <param name="gateway">网关，可为空</param>
    /// <returns>命令行文本，Linux 使用 nmcli</returns>
    public static String BuildSetStatic(Boolean isWindows, Boolean isMacOS, String adapter, String ip, String mask, String? gateway)
    {
        if (String.IsNullOrWhiteSpace(adapter)) throw new ArgumentException("网卡名不能为空", nameof(adapter));
        if (!IsValidIPv4(ip)) throw new ArgumentException("IP 地址不合法", nameof(ip));
        if (MaskToPrefix(mask) < 0) throw new ArgumentException("子网掩码不合法", nameof(mask));

        if (isWindows)
        {
            var gw = String.IsNullOrWhiteSpace(gateway) ? "" : $" gateway={gateway}";
            return String.IsNullOrWhiteSpace(gateway)
                ? $"netsh interface ip set address name=\"{adapter}\" static {ip} {mask}"
                : $"netsh interface ip set address name=\"{adapter}\" static {ip} {mask} {gateway}";
        }

        if (isMacOS) return $"networksetup -setmanual \"{adapter}\" {ip} {mask} {(String.IsNullOrWhiteSpace(gateway) ? "" : gateway)}".TrimEnd();

        var prefix = MaskToPrefix(mask);
        var gwPart = String.IsNullOrWhiteSpace(gateway) ? "" : $" ipv4.gateway \"{gateway}\"";
        return $"nmcli connection modify \"{adapter}\" ipv4.addresses {ip}/{prefix}{gwPart} ipv4.method manual";
    }

    /// <summary>构建 DHCP 设置命令</summary>
    /// <param name="isWindows">是否 Windows</param>
    /// <param name="isMacOS">是否 macOS</param>
    /// <param name="adapter">网卡名</param>
    /// <returns>命令行文本</returns>
    public static String BuildSetDhcp(Boolean isWindows, Boolean isMacOS, String adapter)
    {
        if (String.IsNullOrWhiteSpace(adapter)) throw new ArgumentException("网卡名不能为空", nameof(adapter));

        if (isWindows) return $"netsh interface ip set address name=\"{adapter}\" dhcp";
        if (isMacOS) return $"networksetup -setdhcp \"{adapter}\"";

        return $"nmcli connection modify \"{adapter}\" ipv4.method auto";
    }
}
