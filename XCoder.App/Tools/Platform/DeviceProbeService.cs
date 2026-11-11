using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using NewLife;
using NewLife.Log;
using NewLife.XCoder.Services;

namespace NewLife.XCoder.Tools.Platform;

/// <summary>探测到的一条设备信息</summary>
/// <param name="Name">设备名称</param>
/// <param name="Detail">补充信息，如编号/状态/速率</param>
public sealed record ProbeItem(String Name, String Detail);

/// <summary>设备探测：按平台枚举 USB、声卡与网卡</summary>
/// <remarks>
/// 统一走「命令输出 → 纯函数解析」两段式：解析部分可单测，执行部分按平台选择命令。
/// Windows 用 CIM（Get-CimInstance）取 JSON；Linux 读 sysfs 并调用 arecord/ip；
/// macOS 调用 system_profiler/networksetup。命令缺失时返回空集合并在日志记原因，不抛给界面。
/// </remarks>
public static class DeviceProbeService
{
    /// <summary>枚举 USB 设备</summary>
    /// <returns>设备清单，失败时为空集合</returns>
    public static async Task<IReadOnlyList<ProbeItem>> ListUsbAsync()
    {
        if (PlatformCapabilities.IsWindows)
        {
            const String command = "Get-CimInstance Win32_PnPEntity | Where-Object { $_.PNPDeviceID -like 'USB*' } | Select-Object Name,PNPDeviceID | ConvertTo-Json -Compress";

            return ParseWindowsPnpJson(await RunPowerShellAsync(command).ConfigureAwait(false));
        }

        if (PlatformCapabilities.IsLinux)
        {
            return await Task.Run(() => ParseLinuxUsbSysfs("/sys/bus/usb/devices")).ConfigureAwait(false);
        }

        if (PlatformCapabilities.IsMacOS)
        {
            var text = await RunCaptureAsync("system_profiler", "SPUSBDataType", 20000).ConfigureAwait(false);

            return ConvertUsb(UsbProbe.ParseMac(text));
        }

        return [];
    }

    private static IReadOnlyList<ProbeItem> ConvertUsb(IReadOnlyList<UsbDevice> devices)
    {
        var list = new List<ProbeItem>(devices.Count);
        foreach (var item in devices)
        {
            list.Add(new ProbeItem(item.Name, string.Join(' ', new[] { item.VendorId, item.ProductId }.Where(e => !e.IsNullOrEmpty()))));
        }

        return list;
    }

    /// <summary>枚举声卡设备</summary>
    /// <returns>设备清单，失败时为空集合</returns>
    public static async Task<IReadOnlyList<ProbeItem>> ListAudioAsync()
    {
        if (PlatformCapabilities.IsWindows)
        {
            const String command = "Get-CimInstance Win32_SoundDevice | Select-Object Name,Status | ConvertTo-Json -Compress";

            return ParseWindowsSoundJson(await RunPowerShellAsync(command).ConfigureAwait(false));
        }

        if (PlatformCapabilities.IsLinux)
        {
            var text = await RunCaptureAsync("arecord", "-l", 5000).ConfigureAwait(false);

            return ParseLinuxAudio(text);
        }

        if (PlatformCapabilities.IsMacOS)
        {
            var text = await RunCaptureAsync("system_profiler", "SPAudioDataType", 20000).ConfigureAwait(false);

            return ParseMacAudio(text);
        }

        return [];
    }

    /// <summary>枚举网卡</summary>
    /// <returns>网卡清单，失败时为空集合</returns>
    public static async Task<IReadOnlyList<ProbeItem>> ListAdaptersAsync()
    {
        if (PlatformCapabilities.IsWindows)
        {
            const String command = "Get-CimInstance Win32_NetworkAdapter | Where-Object { $_.NetConnectionID -ne $null } | Select-Object Name,NetConnectionID,Speed,MACAddress | ConvertTo-Json -Compress";

            return ParseWindowsAdapterJson(await RunPowerShellAsync(command).ConfigureAwait(false));
        }

        if (PlatformCapabilities.IsLinux)
            return ParseLinuxIpAddr(await RunCaptureAsync("ip", "-o -4 addr show", 5000).ConfigureAwait(false));

        if (PlatformCapabilities.IsMacOS)
            return ParseMacHardwarePorts(await RunCaptureAsync("networksetup", "-listallhardwareports", 5000).ConfigureAwait(false));

        return [];
    }

    #region 解析
    /// <summary>解析 Windows Get-CimInstance PnP 设备的 JSON 输出</summary>
    /// <param name="json">命令输出</param>
    /// <returns>设备清单</returns>
    public static IReadOnlyList<ProbeItem> ParseWindowsPnpJson(String? json)
    {
        var list = new List<ProbeItem>();
        if (json.IsNullOrWhiteSpace()) return list;

        foreach (var item in EnumerateJson(json!))
        {
            var name = GetString(item, "Name") ?? "未知设备";
            var id = GetString(item, "PNPDeviceID") ?? "";

            list.Add(new ProbeItem(name, FormatUsbId(id)));
        }

        return list;
    }

    /// <summary>解析 Windows 声卡 JSON 输出</summary>
    /// <param name="json">命令输出</param>
    /// <returns>设备清单</returns>
    public static IReadOnlyList<ProbeItem> ParseWindowsSoundJson(String? json)
    {
        var list = new List<ProbeItem>();
        if (json.IsNullOrWhiteSpace()) return list;

        foreach (var item in EnumerateJson(json!))
        {
            list.Add(new ProbeItem(GetString(item, "Name") ?? "未知声卡", GetString(item, "Status") ?? ""));
        }

        return list;
    }

    /// <summary>解析 Windows 网卡 JSON 输出</summary>
    /// <param name="json">命令输出</param>
    /// <returns>网卡清单</returns>
    public static IReadOnlyList<ProbeItem> ParseWindowsAdapterJson(String? json)
    {
        var list = new List<ProbeItem>();
        if (json.IsNullOrWhiteSpace()) return list;

        foreach (var item in EnumerateJson(json!))
        {
            var name = GetString(item, "NetConnectionID");
            if (name.IsNullOrEmpty()) name = GetString(item, "Name") ?? "未知网卡";

            var speed = GetNumber(item, "Speed");
            var status = speed > 0 ? $"{speed / 1000 / 1000} Mbps" : "未连接";
            var mac = GetString(item, "MACAddress") ?? "";

            list.Add(new ProbeItem(name!, mac.IsNullOrEmpty() ? status : $"{status} · {mac}"));
        }

        return list;
    }

    /// <summary>解析 Linux sysfs 下的 USB 设备</summary>
    /// <param name="root">sysfs 设备根目录</param>
    /// <returns>设备清单</returns>
    public static IReadOnlyList<ProbeItem> ParseLinuxUsbSysfs(String root)
    {
        var list = new List<ProbeItem>();
        if (!Directory.Exists(root)) return list;

        try
        {
            foreach (var dir in Directory.GetDirectories(root))
            {
                var vendor = ReadFile(Path.Combine(dir, "idVendor"));
                var product = ReadFile(Path.Combine(dir, "idProduct"));
                if (vendor.IsNullOrEmpty() || product.IsNullOrEmpty()) continue;

                var title = ReadFile(Path.Combine(dir, "product"));
                var name = title.IsNullOrEmpty() ? Path.GetFileName(dir) : title!;

                list.Add(new ProbeItem(name, $"0x{vendor}:0x{product}"));
            }
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }

        return list;
    }

    /// <summary>解析 Linux arecord -l 输出</summary>
    /// <param name="text">命令输出</param>
    /// <returns>声卡清单</returns>
    public static IReadOnlyList<ProbeItem> ParseLinuxAudio(String? text)
    {
        var list = new List<ProbeItem>();
        if (text.IsNullOrWhiteSpace()) return list;

        foreach (var raw in text!.Split('\n'))
        {
            var line = raw.Trim();
            if (!line.StartsWith("card ", StringComparison.OrdinalIgnoreCase)) continue;

            var index = line.IndexOf(':');
            var name = index > 0 ? line[(index + 1)..].Trim() : line;
            if (name.Length == 0) name = line;

            var head = index > 0 ? line[..index].Trim() : "card";

            list.Add(new ProbeItem(name, head));
        }

        return list;
    }

    /// <summary>解析 macOS system_profiler 音频输出</summary>
    /// <param name="text">命令输出</param>
    /// <returns>声卡清单</returns>
    public static IReadOnlyList<ProbeItem> ParseMacAudio(String? text)
    {
        var list = new List<ProbeItem>();
        if (text.IsNullOrWhiteSpace()) return list;

        foreach (var name in UsbProbe.ParseMacAudio(text))
        {
            list.Add(new ProbeItem(name, "CoreAudio"));
        }

        return list;
    }

    /// <summary>解析 Linux ip -o -4 addr show 输出</summary>
    /// <param name="text">命令输出</param>
    /// <returns>网卡清单</returns>
    public static IReadOnlyList<ProbeItem> ParseLinuxIpAddr(String? text)
    {
        var list = new List<ProbeItem>();
        if (text.IsNullOrWhiteSpace()) return list;

        foreach (var raw in text!.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;

            // 形如：2: eth0    inet 192.168.1.10/24 brd 192.168.1.255 scope global eth0
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 4) continue;

            var name = parts[1].TrimEnd(':');
            var index = Array.IndexOf(parts, "inet");
            var address = index >= 0 && index + 1 < parts.Length ? parts[index + 1] : "";

            list.Add(new ProbeItem(name, address));
        }

        return list;
    }

    /// <summary>解析 macOS networksetup -listallhardwareports 输出</summary>
    /// <param name="text">命令输出</param>
    /// <returns>网卡清单</returns>
    public static IReadOnlyList<ProbeItem> ParseMacHardwarePorts(String? text)
    {
        var list = new List<ProbeItem>();
        if (text.IsNullOrWhiteSpace()) return list;

        String? port = null;
        var device = "";
        foreach (var raw in text!.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith("Hardware Port:", StringComparison.OrdinalIgnoreCase))
            {
                port = line["Hardware Port:".Length..].Trim();
                device = "";
                continue;
            }

            if (line.StartsWith("Device:", StringComparison.OrdinalIgnoreCase))
            {
                device = line["Device:".Length..].Trim();
                if (!port.IsNullOrEmpty()) list.Add(new ProbeItem(port!, device));
                port = null;
            }
        }

        return list;
    }
    #endregion

    #region 执行
    private static async Task<String?> RunPowerShellAsync(String command)
    {
        var args = "-NoProfile -NonInteractive -Command \"" + command.Replace("\"", "\\\"") + "\"";

        return await RunCaptureAsync(PlatformCapabilities.IsWindows ? "powershell" : "pwsh", args, 20000).ConfigureAwait(false);
    }

    private static Task<String?> RunCaptureAsync(String fileName, String arguments, Int32 timeout)
        => Task.Run(() =>
        {
            // 统一走 ProcessRunner：String.Run 在 Linux 上拿不到子进程输出（Linux 设备枚举会全空）
            try
            {
                var output = ProcessRunner.TryRun($"{fileName} {arguments}", timeout);
                return output.IsNullOrEmpty() ? null : output;
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
                return null;
            }
        });

    private static String? ReadFile(String path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
        }
        catch
        {
            return null;
        }
    }

    private static String FormatUsbId(String pnpDeviceId)
    {
        if (pnpDeviceId.IsNullOrEmpty()) return "";

        // 从 USB\VID_0483&PID_5740\... 中提取 VID/PID
        var parts = pnpDeviceId!.Split('\\');
        if (parts.Length < 2) return pnpDeviceId;

        var ids = parts[1].Split('&');
        var vid = "";
        var pid = "";
        foreach (var item in ids)
        {
            if (item.StartsWith("VID_", StringComparison.OrdinalIgnoreCase)) vid = item[4..];
            else if (item.StartsWith("PID_", StringComparison.OrdinalIgnoreCase)) pid = item[4..];
        }

        return vid.Length > 0 ? $"VID_{vid} PID_{pid}" : pnpDeviceId;
    }

    private static IEnumerable<JsonElement> EnumerateJson(String json)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            yield break;
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in root.EnumerateArray()) yield return item;
            }
            else if (root.ValueKind == JsonValueKind.Object)
            {
                yield return root;
            }
        }
    }

    private static String? GetString(JsonElement element, String name)
    {
        if (element.ValueKind != JsonValueKind.Object) return null;
        if (!element.TryGetProperty(name, out var value)) return null;

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };
    }

    private static Int64 GetNumber(JsonElement element, String name)
    {
        if (element.ValueKind != JsonValueKind.Object) return 0;
        if (!element.TryGetProperty(name, out var value)) return 0;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number)) return number;

        return 0;
    }
    #endregion
}
