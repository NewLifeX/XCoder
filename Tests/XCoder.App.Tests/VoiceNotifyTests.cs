using System;
using System.ComponentModel;
using System.Text;
using System.Threading;
using NewLife.XCoder.Tools.Voice;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>网络语音播报测试</summary>
public class VoiceNotifyTests
{
    [Fact]
    [DisplayName("纯文本报文直接作为播报文本")]
    public void Parse_PlainText()
    {
        var msg = VoiceNotifyMessage.Parse("  测试播报  ");

        Assert.NotNull(msg);
        Assert.Equal("测试播报", msg!.Text);
        Assert.Equal("", msg.Device);
    }

    [Fact]
    [DisplayName("JSON 文本报文解析出文本/设备/类型")]
    public void Parse_Json()
    {
        var msg = VoiceNotifyMessage.Parse("""{"text":"请开始测试","device":"A2-1","type":"note"}""");

        Assert.NotNull(msg);
        Assert.Equal("请开始测试", msg!.Text);
        Assert.Equal("A2-1", msg.Device);
        Assert.Equal("note", msg.Type);
    }

    [Fact]
    [DisplayName("devnotify 兼容格式转换为通过/未通过播报")]
    public void Parse_DevNotify()
    {
        var pass = VoiceNotifyMessage.Parse("""{"name":"A2-4B003A","ok":true,"fail":0}""");
        Assert.NotNull(pass);
        Assert.Equal("pass", pass!.Type);
        Assert.Contains("A2-4B003A", pass.Text);

        var fail = VoiceNotifyMessage.Parse("""{"name":"A2-4B003A","ok":false,"fail":3}""");
        Assert.NotNull(fail);
        Assert.Equal("fail", fail!.Type);
        Assert.Contains("3", fail.Text);
    }

    [Theory]
    [DisplayName("空报文与无效 JSON 返回空")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{not json}")]
    [InlineData("""{"foo":1}""")]
    public void Parse_Invalid(String payload)
    {
        Assert.Null(VoiceNotifyMessage.Parse(payload));
    }

    [Fact]
    [DisplayName("监听器可收到本机 UDP 播报报文")]
    public void Listener_ReceivesDatagram()
    {
        using var listener = new VoiceNotifyListener();
        listener.Start(0);

        using var received = new ManualResetEventSlim(false);
        VoiceNotifyMessage? actual = null;
        listener.Received += (_, e) =>
        {
            actual = e.Message;
            received.Set();
        };

        VoiceNotifyListener.Send("127.0.0.1", listener.Port, """{"text":"收到","type":"note"}""");

        Assert.True(received.Wait(3000), "3 秒内未收到报文");
        Assert.NotNull(actual);
        Assert.Equal("收到", actual!.Text);
        listener.Stop();
    }

    [Fact]
    [DisplayName("重复启动监听器抛出异常")]
    public void Listener_StartTwice_Throws()
    {
        using var listener = new VoiceNotifyListener();
        listener.Start(0);

        Assert.Throws<InvalidOperationException>(() => listener.Start(0));
        listener.Stop();
    }
}
