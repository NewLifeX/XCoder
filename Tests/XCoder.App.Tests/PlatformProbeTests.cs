using System;
using System.Collections.Generic;
using System.ComponentModel;
using NewLife.XCoder.Tools.Platform;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>平台探测与 IP 命令构建测试</summary>
public class PlatformProbeTests
{
    [Fact]
    [DisplayName("sysfs 解析出厂商/产品编号，缺失产品的设备用目录名")]
    public void ParseLinuxSysfs_Works()
    {
        var files = new Dictionary<String, String?>
        {
            ["/sys/bus/usb/devices/1-1/idVendor"] = "0483\n",
            ["/sys/bus/usb/devices/1-1/idProduct"] = "5740\n",
            ["/sys/bus/usb/devices/1-1/product"] = "STM32 Virtual COM\n",
            ["/sys/bus/usb/devices/1-2/idVendor"] = "8087",
            ["/sys/bus/usb/devices/1-2/idProduct"] = "0024",
            ["/sys/bus/usb/devices/1-3/idVendor"] = "0000",
        };

        var list = UsbProbe.ParseLinuxSysfs(["1-1", "1-2", "1-3"], path => files.TryGetValue(path, out var value) ? value : null);

        Assert.Equal(2, list.Count);
        Assert.Equal("STM32 Virtual COM", list[0].Name);
        Assert.Equal("0x0483", list[0].VendorId);
        Assert.Equal("1-2", list[1].Name);
    }

    [Fact]
    [DisplayName("macOS USB 文本解析出设备名与厂商编号")]
    public void ParseMac_Usb()
    {
        const String text = """
            USB:

                USB 3.1 Bus:

                  Vendor ID: 0x8087
                  STM32 Virtual COM Port:

                  Product ID: 0x5740
                  Vendor ID: 0x0483
            """;

        var list = UsbProbe.ParseMac(text);

        Assert.NotEmpty(list);
        Assert.Contains(list, e => e.VendorId == "0x0483");
    }

    [Fact]
    [DisplayName("空文本解析返回空集合")]
    public void Parse_Empty_ReturnsEmpty()
    {
        Assert.Empty(UsbProbe.ParseMac(null));
        Assert.Empty(UsbProbe.ParseMac(""));
        Assert.Empty(UsbProbe.ParseLinuxSysfs([], _ => null));
        Assert.Empty(UsbProbe.ParseAlsa(null));
        Assert.Empty(UsbProbe.ParseMacAudio(null));
    }

    [Fact]
    [DisplayName("ALSA 输出解析出 card 设备行")]
    public void ParseAlsa_Works()
    {
        const String text = """
            **** List of CAPTURE Hardware Devices ****
            card 0: PCH [HDA Intel PCH], device 0: ALC892 Analog [ALC892 Analog]
              Subdevices: 1/1
            card 1: HDMI [HDA Intel HDMI], device 3: HDMI 0 [HDMI 0]
            """;

        var all = UsbProbe.ParseAlsa(text);

        Assert.Equal(2, all.Count);
        Assert.Contains("card 0", all[0]);
    }

    [Theory]
    [DisplayName("IPv4 合法性校验")]
    [InlineData("192.168.1.1", true)]
    [InlineData("255.255.255.255", true)]
    [InlineData("256.1.1.1", false)]
    [InlineData("1.2.3", false)]
    [InlineData("", false)]
    [InlineData("a.b.c.d", false)]
    public void IsValidIPv4_Works(String ip, Boolean expected)
    {
        Assert.Equal(expected, IpCommandBuilder.IsValidIPv4(ip));
    }

    [Theory]
    [DisplayName("子网掩码转前缀长度")]
    [InlineData("255.255.255.0", 24)]
    [InlineData("255.255.0.0", 16)]
    [InlineData("255.255.255.255", 32)]
    [InlineData("255.0.255.0", -1)]
    [InlineData("bad", -1)]
    public void MaskToPrefix_Works(String mask, Int32 expected)
    {
        Assert.Equal(expected, IpCommandBuilder.MaskToPrefix(mask));
    }

    [Fact]
    [DisplayName("三平台静态地址命令包含网卡/地址/网关")]
    public void BuildSetStatic_PerPlatform()
    {
        var win = IpCommandBuilder.BuildSetStatic(true, false, "以太网", "192.168.1.10", "255.255.255.0", "192.168.1.1");
        var linux = IpCommandBuilder.BuildSetStatic(false, false, "eth0", "192.168.1.10", "255.255.255.0", "192.168.1.1");
        var mac = IpCommandBuilder.BuildSetStatic(false, true, "Wi-Fi", "192.168.1.10", "255.255.255.0", "192.168.1.1");

        Assert.Contains("netsh interface ip set address", win);
        Assert.Contains("192.168.1.1", win);
        Assert.Contains("nmcli connection modify", linux);
        Assert.Contains("192.168.1.10/24", linux);
        Assert.Contains("networksetup -setmanual", mac);
    }

    [Fact]
    [DisplayName("非法参数抛出异常")]
    public void BuildSetStatic_Invalid_Throws()
    {
        Assert.Throws<ArgumentException>(() => IpCommandBuilder.BuildSetStatic(true, false, "", "192.168.1.10", "255.255.255.0", null));
        Assert.Throws<ArgumentException>(() => IpCommandBuilder.BuildSetStatic(true, false, "eth0", "999.1.1.1", "255.255.255.0", null));
        Assert.Throws<ArgumentException>(() => IpCommandBuilder.BuildSetStatic(true, false, "eth0", "192.168.1.10", "255.0.255.0", null));
        Assert.Throws<ArgumentException>(() => IpCommandBuilder.BuildSetDhcp(true, false, ""));
    }

    [Fact]
    [DisplayName("DHCP 命令按平台不同")]
    public void BuildSetDhcp_PerPlatform()
    {
        Assert.Equal("netsh interface ip set address name=\"eth0\" dhcp", IpCommandBuilder.BuildSetDhcp(true, false, "eth0"));
        Assert.Equal("networksetup -setdhcp \"Wi-Fi\"", IpCommandBuilder.BuildSetDhcp(false, true, "Wi-Fi"));
        Assert.Contains("ipv4.method auto", IpCommandBuilder.BuildSetDhcp(false, false, "eth0"));
    }
}
