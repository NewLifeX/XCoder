using System.ComponentModel;
using System.Runtime.InteropServices;
using NewLife;
using NewLife.XCoder.Tools.Platform;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>Linux 平台设备枚举真机/容器实测（OPS-3）</summary>
/// <remarks>
/// 走工具实际使用的 Linux 路径：USB 读 /sys/bus/usb/devices、声卡调 arecord -l、网卡调 ip -o -4 addr show。
/// 非 Linux 或缺少对应命令时自动跳过；不 mock 命令输出，验证的是"真实环境能跑通"。
/// </remarks>
public class LinuxProbeTests
{
    private static Boolean IsLinux => RuntimeInformation.IsOSPlatform(OSPlatform.Linux);

    [Fact]
    [DisplayName("Linux 网卡枚举能读到真实网卡与地址")]
    public async Task ListAdapters_ReturnsRealInterfaces()
    {
        if (!IsLinux) return;

        var list = await DeviceProbeService.ListAdaptersAsync();
        var raw = NewLife.XCoder.Services.ProcessRunner.TryRun("ip -o -4 addr show", 5000);

        Assert.NotNull(list);
        Assert.True(list.Count > 0, $"枚举为空；ip 原始输出：{raw}");

        // 至少有回环或首个网卡上的一行地址
        Assert.Contains(list, e => !e.Name.IsNullOrEmpty());
    }

    [Fact]
    [DisplayName("Linux USB 枚举读取 sysfs 不抛异常")]
    public async Task ListUsb_DoesNotThrow()
    {
        if (!IsLinux) return;

        var list = await DeviceProbeService.ListUsbAsync();

        Assert.NotNull(list);
        // 目录存在时，数量应与直接读 sysfs 的结果一致（容器里通常为 0，属于正常）
        if (Directory.Exists("/sys/bus/usb/devices"))
        {
            var direct = DeviceProbeService.ParseLinuxUsbSysfs("/sys/bus/usb/devices");
            Assert.Equal(direct.Count, list.Count);
        }
    }

    [Fact]
    [DisplayName("Linux 声卡枚举在无 arecord 或无设备时安全降级")]
    public async Task ListAudio_DegradesSafely()
    {
        if (!IsLinux) return;

        var list = await DeviceProbeService.ListAudioAsync();

        Assert.NotNull(list);
    }

    [Fact]
    [DisplayName("Linux 网卡命令行能直接执行成功")]
    public void IpCommand_Works()
    {
        if (!IsLinux) return;

        var output = NewLife.XCoder.Services.ProcessRunner.TryRun("ip -o -4 addr show", 5000);

        Assert.False(output.IsNullOrEmpty());
        Assert.Contains("inet ", output);
    }

    [Fact]
    [DisplayName("平台能力声明在 Linux 上把 Serial/CAN/Modbus 标为可用")]
    public void Capabilities_OnLinux()
    {
        if (!IsLinux) return;

        var list = PlatformCapabilities.Current;

        Assert.Contains(list, e => e.Key == "serial" && e.Supported);
        Assert.Contains(list, e => e.Key == "can" && e.Supported);
        Assert.Contains(list, e => e.Key == "modbus" && e.Supported);
    }
}
