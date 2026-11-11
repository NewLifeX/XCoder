using System;
using System.ComponentModel;
using NewLife.XCoder.Services;
using NewLife.XCoder.Tools.Backup;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>手机备份 adb 命令与输出解析</summary>
public class AdbServiceTests
{
    [Fact]
    [DisplayName("设备列表解析出序列号、状态与型号")]
    public void ParseDevices_Works()
    {
        var text = """
            List of devices attached
            R58M12345AB	device product:beyond1lte model:SM_G9730 device:beyond1 transport_id:1
            0123456789ABCDEF	offline
            emulator-5554	device model:sdk_gphone64
            * daemon started successfully

            """;

        var devices = AdbService.ParseDevices(text);

        Assert.Equal(3, devices.Count);
        Assert.Equal("R58M12345AB", devices[0].Serial);
        Assert.Equal("SM G9730", devices[0].Model);
        Assert.True(devices[0].IsReady);
        Assert.False(devices[1].IsReady);
        Assert.Equal("sdk gphone64", devices[2].Model);
    }

    [Fact]
    [DisplayName("未授权设备能被识别但标记为未就绪")]
    public void ParseDevices_Unauthorized()
    {
        var devices = AdbService.ParseDevices("List of devices attached\nABC123\tunauthorized\n");

        Assert.Single(devices);
        Assert.Equal("unauthorized", devices[0].State);
        Assert.False(devices[0].IsReady);
    }

    [Fact]
    [DisplayName("空输出或垃圾行返回空清单")]
    public void ParseDevices_InvalidInput()
    {
        Assert.Empty(AdbService.ParseDevices(null));
        Assert.Empty(AdbService.ParseDevices(""));
        Assert.Empty(AdbService.ParseDevices("some random text\nanother line"));
    }

    [Fact]
    [DisplayName("拉取命令带设备序列号与两端路径")]
    public void BuildPullCommand_Works()
    {
        var command = AdbService.BuildPullCommand("/sdcard/DCIM", @"D:\备份", "R58M");

        Assert.Equal(@"adb -s R58M pull /sdcard/DCIM D:\备份", command);
    }

    [Fact]
    [DisplayName("路径含空格时自动加引号，缺参数报错")]
    public void BuildPullCommand_QuotesAndValidates()
    {
        var command = AdbService.BuildPullCommand("/sdcard/My Photos", @"D:\my backup");

        Assert.Contains("pull \"/sdcard/My Photos\" \"D:\\my backup\"", command);

        Assert.Throws<ArgumentException>(() => AdbService.BuildPullCommand("", @"D:\a"));
        Assert.Throws<ArgumentException>(() => AdbService.BuildPullCommand("/sdcard/DCIM", "  "));
    }

    [Fact]
    [DisplayName("整机备份命令按开关拼装 apk/shared 参数")]
    public void BuildBackupCommand_Flags()
    {
        var basic = AdbService.BuildBackupCommand(@"D:\a.ab");
        var full = AdbService.BuildBackupCommand(@"D:\a.ab", "R58M", true, true);

        Assert.Contains("-noapk", basic);
        Assert.Contains("-noshared", basic);
        Assert.EndsWith("-all", basic);

        Assert.Contains(" -s R58M", full);
        Assert.Contains("-apk", full);
        Assert.Contains("-shared", full);

        Assert.Throws<ArgumentException>(() => AdbService.BuildBackupCommand(""));
    }

    [Fact]
    [DisplayName("设备说明文本按就绪状态区分提示")]
    public void Describe_Reports()
    {
        Assert.Contains("未发现设备", AdbService.Describe([]));

        var text = AdbService.Describe([new AdbDevice("A1", "device", "Pixel"), new AdbDevice("B2", "offline")]);

        Assert.Contains("发现 2 台设备", text);
        Assert.Contains("A1 [device] Pixel", text);
        Assert.Contains("B2 [offline]", text);
        Assert.Contains("（未就绪）", text);
    }

    [Fact]
    [DisplayName("缺 adb 时按平台给出安装提示")]
    public void InstallHint_PerPlatform()
    {
        Assert.Contains("Platform Tools", AdbService.InstallHint(true, false));
        Assert.Contains("brew", AdbService.InstallHint(false, true));
        Assert.Contains("apt install", AdbService.InstallHint(false, false));
    }

    [Fact]
    [DisplayName("命令行拆分支持带引号路径与无参数")]
    public void SplitCommand_Cases()
    {
        var (file1, args1) = ProcessRunner.SplitCommand("\"C:\\Program Files\\adb.exe\" devices -l");
        Assert.Equal(@"C:\Program Files\adb.exe", file1);
        Assert.Equal("devices -l", args1);

        var (file2, args2) = ProcessRunner.SplitCommand("adb");
        Assert.Equal("adb", file2);
        Assert.Equal("", args2);

        Assert.Throws<ArgumentException>(() => ProcessRunner.SplitCommand("  "));
    }

    [Fact]
    [DisplayName("命令不存在时返回 null 而不抛异常")]
    public void TryRun_MissingCommand_ReturnsNull()
    {
        var output = ProcessRunner.TryRun("definitely-not-a-real-command-xyz --version", 5000);

        Assert.Null(output);
    }

    [Fact]
    [DisplayName("执行成功返回标准输出，退出码非零抛异常")]
    public void Run_ReturnsOutput()
    {
        if (!OperatingSystem.IsWindows()) return;

        var output = ProcessRunner.Run("cmd /c echo xcoder-test", 10000);
        Assert.Contains("xcoder-test", output);

        Assert.Throws<InvalidOperationException>(() => ProcessRunner.Run("cmd /c exit 3", 10000));
    }
}
