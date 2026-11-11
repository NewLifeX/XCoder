using System;
using System.ComponentModel;
using System.Threading.Tasks;
using NewLife.Data;
using NewLife.Log;
using NewLife.MQTT;
using NewLife.MQTT.Messaging;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>MQTT 客户端链路：本机起 Broker，真实连接/订阅/发布</summary>
/// <remarks>
/// 用 NewLife.MQTT 自带的 MqttServer 在随机端口开 Broker，
/// 验证 NET-3 用到的连接、订阅、发布三个动作在真实协议栈上可用。
/// </remarks>
public class MqttLoopTests
{
    [Fact]
    [DisplayName("本机 Broker 上可完成连接、订阅与发布收发")]
    public async Task Loop_ConnectSubscribePublish()
    {
        var server = new MqttServer
        {
            Port = 0,
            Log = Logger.Null,
        };
        server.Local.Host = "127.0.0.1";
        server.Start();

        var port = server.Port;
        Assert.True(port > 0, $"Broker 未分配端口：{port}");

        var received = new TaskCompletionSource<String>(TaskCreationOptions.RunContinuationsAsynchronously);

        using var client = new MqttClient
        {
            Server = $"tcp://127.0.0.1:{port}",
            ClientId = "xcoder-test-" + Guid.NewGuid().ToString("N")[..6],
            Log = Logger.Null,
        };

        try
        {
            await client.ConnectAsync();
            Assert.True(client.IsConnected);

            client.Received += (_, e) =>
            {
                var msg = e.Arg;
                received.TrySetResult($"{msg.Topic}|{msg.Payload?.ToStr()}");
            };

            var sub = await client.SubscribeAsync(["xcoder/test"], QualityOfService.AtLeastOnce);
            Assert.NotNull(sub);

            // 给订阅生效留一点时间，避免发布早于 Broker 完成订阅登记
            await Task.Delay(300);

            await client.PublishAsync("xcoder/test", "hello-mqtt", QualityOfService.AtLeastOnce);

            var got = await received.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal("xcoder/test|hello-mqtt", got);

            await client.DisconnectAsync();
        }
        finally
        {
            client.Dispose();
            server.Dispose();
        }
    }

    [Fact]
    [DisplayName("连不上 Broker 时抛异常而不是静默失败")]
    public async Task Connect_NoBroker_Throws()
    {
        using var client = new MqttClient
        {
            Server = "tcp://127.0.0.1:1",
            ClientId = "xcoder-fail",
            Log = Logger.Null,
            Timeout = 2,
            Reconnect = false,
        };

        await Assert.ThrowsAnyAsync<Exception>(() => client.ConnectAsync());
    }
}
