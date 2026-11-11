using System;
using System.ComponentModel;
using NewLife.XCoder.Tools.Platform;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>平台能力声明测试</summary>
public class PlatformCapabilitiesTests
{
    [Fact]
    [DisplayName("三个平台都声明串口/网络/Modbus 能力")]
    public void Build_CommonCapabilities()
    {
        foreach (var platform in new[] { (true, false, false), (false, true, false), (false, false, true) })
        {
            var list = PlatformCapabilities.Build(platform.Item1, platform.Item2, platform.Item3);

            Assert.Contains(list, e => e.Key == "serial" && e.Supported);
            Assert.Contains(list, e => e.Key == "network" && e.Supported);
            Assert.Contains(list, e => e.Key == "modbus" && e.Supported);
            Assert.Contains(list, e => e.Key == "tray" && e.Supported);
        }
    }

    [Fact]
    [DisplayName("Linux 串口能力提示 dialout 权限")]
    public void Build_LinuxSerial_Reason()
    {
        var list = PlatformCapabilities.Build(false, true, false);
        var serial = list.First(e => e.Key == "serial");

        Assert.True(serial.Supported);
        Assert.Contains("dialout", serial.Reason);
    }

    [Fact]
    [DisplayName("macOS 真实 CAN 通道声明为不可用并给出原因")]
    public void Build_MacCan_Unsupported()
    {
        var can = PlatformCapabilities.Build(false, false, true).First(e => e.Key == "can");

        Assert.False(can.Supported);
        Assert.Contains("驱动", can.Reason);
    }

    [Fact]
    [DisplayName("凭据保存在三平台均可用（本机绑定加密兜底）")]
    public void Build_Credential_PerPlatform()
    {
        Assert.True(PlatformCapabilities.Build(true, false, false).First(e => e.Key == "credential").Supported);
        Assert.True(PlatformCapabilities.Build(false, true, false).First(e => e.Key == "credential").Supported);
        Assert.True(PlatformCapabilities.Build(false, false, true).First(e => e.Key == "credential").Supported);

        // 不支持系统钥匙串的平台要说清楚当前用的是什么
        Assert.Contains("AES", PlatformCapabilities.Build(false, true, false).First(e => e.Key == "credential").Reason);
    }

    [Fact]
    [DisplayName("未知能力按不可用处理，空键返回 null")]
    public void Find_Unknown()
    {
        Assert.Null(PlatformCapabilities.Find("no-such"));
        Assert.Null(PlatformCapabilities.Find(""));
        Assert.Null(PlatformCapabilities.Find(null));
        Assert.False(PlatformCapabilities.IsSupported("no-such"));
        Assert.True(PlatformCapabilities.IsSupported("network"));
    }

    [Fact]
    [DisplayName("当前平台清单非空且平台名可识别")]
    public void Current_NotEmpty()
    {
        Assert.NotEmpty(PlatformCapabilities.Current);
        Assert.Contains(PlatformCapabilities.PlatformName, new[] { "Windows", "Linux", "macOS", "Unknown" });
    }
}
