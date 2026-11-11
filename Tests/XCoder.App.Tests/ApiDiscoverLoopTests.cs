using System.ComponentModel;
using NewLife.Log;
using NewLife.Net;
using NewLife.Remoting;
using NewLife.XCoder.ViewModels;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>测试用发现服务控制器，动作名 Api/Info</summary>
public class LoopInfoApi
{
    /// <summary>服务信息</summary>
    /// <returns>名称与版本</returns>
    public Object Info() => new { Name = "码神测试服务", Version = "1.0.0" };
}

/// <summary>API 发现（DEV-5）本机回环测试</summary>
/// <remarks>
/// 在本进程内起一个 UDP ApiServer，按「Api/Info」应答，再用 ViewModel 点对点探测，
/// 验证「组帧 → 发包 → 收应答 → 解析服务」整条链路，不依赖外部设备。
/// </remarks>
public class ApiDiscoverLoopTests
{
    private static (ApiServer server, Int32 port) StartUdpServer()
    {
        var server = new ApiServer(new NetUri("udp://127.0.0.1:0")) { Log = Logger.Null };
        server.Register<LoopInfoApi>();
        server.Start();

        return (server, server.Port);
    }

    [Fact]
    [DisplayName("指定目标 IP 时能发现本机 API 服务")]
    public async Task Scan_TargetIp_DiscoversService()
    {
        var (server, port) = StartUdpServer();

        try
        {
            Assert.True(port > 0, $"服务端未分配端口：{port}");

            var vm = new ApiDiscoverViewModel { Port = port, TargetIp = "127.0.0.1" };

            await vm.ScanCommand.ExecuteAsync(null);

            Assert.NotEmpty(vm.Services);
            Assert.Contains("127.0.0.1", vm.Services[0].RemoteIP);
            Assert.Equal(port, vm.Services[0].Port);
            Assert.Contains("发现服务", vm.Log);
            Assert.False(vm.IsScanning);
        }
        finally
        {
            server.Dispose();
        }
    }

    [Fact]
    [DisplayName("目标 IP 非法时不发包并给出提示")]
    public async Task Scan_InvalidIp_ReportsTip()
    {
        var vm = new ApiDiscoverViewModel { Port = 5500, TargetIp = "not-an-ip" };

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Contains("目标 IP 无效", vm.Log);
        Assert.Empty(vm.Services);
        Assert.False(vm.IsScanning);
    }

    [Fact]
    [DisplayName("端口非法时不发包并给出提示")]
    public async Task Scan_InvalidPort_ReportsTip()
    {
        var vm = new ApiDiscoverViewModel { Port = 70000 };

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Contains("端口无效", vm.Log);
        Assert.Empty(vm.Services);
    }

    [Fact]
    [DisplayName("清空命令清掉服务与日志")]
    public async Task Clear_RemovesServicesAndLog()
    {
        var (server, port) = StartUdpServer();

        try
        {
            var vm = new ApiDiscoverViewModel { Port = port, TargetIp = "127.0.0.1" };
            await vm.ScanCommand.ExecuteAsync(null);

            vm.ClearServicesCommand.Execute(null);
            vm.ClearLogCommand.Execute(null);

            Assert.Empty(vm.Services);
            Assert.Equal("", vm.Log);
        }
        finally
        {
            server.Dispose();
        }
    }
}
