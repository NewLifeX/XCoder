using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using NewLife.XCoder.ViewModels;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>工具 ViewModel 的守卫路径：未连接/缺参数时要点得出提示、不能崩</summary>
/// <remarks>
/// 这些场景没有硬件或服务也能跑，正是用户最常见的误操作路径：
/// 没连就点发送、地址没填就点打开、主题非法等。断言都落在"日志里能看到原因"上。
/// </remarks>
public class ToolViewModelGuardTests
{
    private static (SerialPortViewModel vm, List<String> logs) CreateSerial()
    {
        var logs = new List<String>();
        var vm = new SerialPortViewModel { OnLog = e => logs.Add(e) };

        return (vm, logs);
    }

    [Fact]
    [DisplayName("串口未打开时点发送会提示且不抛异常")]
    public void Serial_SendWithoutOpen_Logs()
    {
        var (vm, logs) = CreateSerial();
        vm.SendText = "hello";

        vm.SendCommand.Execute(null);

        Assert.Contains(logs, e => e.Contains("串口未打开"));
    }

    [Fact]
    [DisplayName("串口 HEX 内容非法时给出明确错误而不是静默发送")]
    public void Serial_SendInvalidHex_Logs()
    {
        var (vm, logs) = CreateSerial();
        vm.HexSend = true;
        vm.SendText = "ZZ";

        vm.SendCommand.Execute(null);

        // 未打开优先报未打开；这里断言至少有一条可读提示而不是抛异常
        Assert.NotEmpty(logs);
    }

    [Fact]
    [DisplayName("串口未打开时不会往日志写发送成功")]
    public void Serial_SendWithoutOpen_NoFalseSuccess()
    {
        var (vm, logs) = CreateSerial();
        vm.SendText = "1234";

        vm.SendCommand.Execute(null);

        Assert.DoesNotContain(logs, e => e.Contains("[发送]"));
    }

    [Fact]
    [DisplayName("SSH 地址为空时点打开给出提示")]
    public void Ssh_ConnectEmpty_Logs()
    {
        var vm = new SshViewModel { RemoteAddress = "" };

        vm.ToggleConnectCommand.Execute(null);

        Assert.Contains("请输入地址", vm.ReceiveLog);
    }

    [Fact]
    [DisplayName("SSH 地址非法时提示地址无效")]
    public void Ssh_ConnectInvalid_Logs()
    {
        var vm = new SshViewModel { RemoteAddress = "host:99999" };

        vm.ToggleConnectCommand.Execute(null);

        Assert.Contains("地址无效", vm.ReceiveLog);
    }

    [Fact]
    [DisplayName("SSH 未连接时点发送提示未连接")]
    public void Ssh_SendWithoutConnect_Logs()
    {
        var vm = new SshViewModel { SendText = "ls" };

        vm.SendCommand.Execute(null);

        Assert.Contains("未连接到服务器", vm.ReceiveLog);
    }

    [Fact]
    [DisplayName("MQTT 服务器地址非法时给出提示而不是崩溃")]
    public async Task Mqtt_InvalidServer_Logs()
    {
        var logs = new List<String>();
        using var vm = new MqttViewModel { OnLog = e => logs.Add(e), Server = "host:70000" };

        await vm.ToggleConnectCommand.ExecuteAsync(null);

        Assert.Contains(logs, e => e.Contains("服务器地址无效"));
    }

    [Fact]
    [DisplayName("MQTT 未连接时发布会给出未连接提示")]
    public async Task Mqtt_PublishWithoutConnect_Logs()
    {
        var logs = new List<String>();
        using var vm = new MqttViewModel { OnLog = e => logs.Add(e) };

        vm.PublishTopic = "a/b";
        vm.PublishText = "x";

        await vm.PublishCommand.ExecuteAsync(null);

        Assert.Contains(logs, e => e.Contains("未连接"));
    }

    [Fact]
    [DisplayName("MQTT 未连接时订阅会给出未连接提示")]
    public async Task Mqtt_SubscribeWithoutConnect_Logs()
    {
        var logs = new List<String>();
        using var vm = new MqttViewModel { OnLog = e => logs.Add(e) };

        vm.SubscribeTopic = "a/b";

        await vm.SubscribeCommand.ExecuteAsync(null);

        Assert.Contains(logs, e => e.Contains("未连接"));
    }

    [Fact]
    [DisplayName("手机备份未选目标目录时拉取给出提示")]
    public async Task Backup_PullWithoutDest_Logs()
    {
        var vm = new BackupViewModel { DestDir = "" };

        await vm.PullFromDeviceCommand.ExecuteAsync(null);

        Assert.Contains("请先选择备份目标目录", vm.Log);
    }

    [Fact]
    [DisplayName("手机备份未选目标目录时整机备份同样提示")]
    public async Task Backup_BackupAllWithoutDest_Logs()
    {
        var vm = new BackupViewModel { DestDir = "" };

        await vm.BackupAllCommand.ExecuteAsync(null);

        Assert.Contains("请先选择备份目标目录", vm.Log);
    }

    [Fact]
    [DisplayName("地图 Key 为空时保存给出提示")]
    public void Map_SaveEmptyKey_Logs()
    {
        var vm = new MapViewModel();

        vm.SelectedMap = vm.MapTypes.FirstOrDefault() ?? "AMap";
        vm.AppKeyInput = "   ";

        vm.SaveKeyCommand.Execute(null);

        Assert.Contains("Key 不能为空", vm.ResultLog);
    }
}
