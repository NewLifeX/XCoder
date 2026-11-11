using System;
using System.ComponentModel;
using System.Linq;
using NewLife.XCoder.Tools.Dbc;

namespace XCoder.App.Tests;

/// <summary>DBC 解析与解码测试</summary>
public class DbcParserTests
{
    private const String Sample = """
BO_ 256 EngineData: 8 ECU
 SG_ EngineSpeed : 0|16@1+ (0.25,0) [0|16383.75] "rpm" Cluster
 SG_ CoolantTemp : 16|8@1- (1,-40) [-40|215] "degC" Cluster
 SG_ Gear : 39|2@0+ (1,0) [0|3] "" Cluster

BO_ 257 VehicleSpeed: 8 ABS
 SG_ Speed : 0|16@1+ (0.01,0) [0|655.35] "km/h" ECU
""";

    [Fact]
    [DisplayName("解析报文与信号数量")]
    public void Parse_Counts()
    {
        var list = DbcParser.Parse(Sample);

        Assert.Equal(2, list.Count);
        Assert.Equal(256u, list[0].Id);
        Assert.Equal("EngineData", list[0].Name);
        Assert.Equal(8, list[0].Dlc);
        Assert.Equal("ECU", list[0].Sender);
        Assert.Equal(3, list[0].Signals.Count);
        Assert.Single(list[1].Signals);
    }

    [Fact]
    [DisplayName("信号属性解析正确")]
    public void Parse_SignalFields()
    {
        var signal = DbcParser.Parse(Sample)[0].Signals[0];

        Assert.Equal("EngineSpeed", signal.Name);
        Assert.Equal(0, signal.Start);
        Assert.Equal(16, signal.Length);
        Assert.True(signal.LittleEndian);
        Assert.False(signal.Signed);
        Assert.Equal(0.25, signal.Factor);
        Assert.Equal("rpm", signal.Unit);
        Assert.Equal(["Cluster"], signal.Receivers);
    }

    [Fact]
    [DisplayName("Intel 无符号信号解码与物理值换算")]
    public void Decode_Intel_Unsigned()
    {
        var signal = DbcParser.Parse(Sample)[0].Signals[0];
        var data = new Byte[] { 0x00, 0x40, 0, 0, 0, 0, 0, 0 };

        Assert.Equal(16384, DbcParser.DecodeRaw(signal, data));
        Assert.Equal(4096, DbcParser.DecodePhysical(signal, data), 3);
    }

    [Fact]
    [DisplayName("有符号信号按补码解码并叠加偏移")]
    public void Decode_Signed_Offset()
    {
        var signal = DbcParser.Parse(Sample)[0].Signals[1];
        var data = new Byte[] { 0x00, 0x00, 0xF6, 0, 0, 0, 0, 0 };

        Assert.Equal(-10, DbcParser.DecodeRaw(signal, data));
        Assert.Equal(-50, DbcParser.DecodePhysical(signal, data), 3);
    }

    [Fact]
    [DisplayName("Motorola 信号按大端位序解码")]
    public void Decode_Motorola()
    {
        var signal = new DbcSignal("Gear", 7, 8, false, false, 1, 0, 0, 255, "", []);
        var data = new Byte[] { 0x12 };

        Assert.Equal(0x12, DbcParser.DecodeRaw(signal, data));
    }

    [Fact]
    [DisplayName("十六进制解析支持空格与 0x 前缀")]
    public void ParseHex_Works()
    {
        Assert.Equal(new Byte[] { 0x01, 0xA2 }, DbcParser.ParseHex("0x01 A2"));
    }

    [Fact]
    [DisplayName("奇数长度十六进制抛异常")]
    public void ParseHex_Odd_Throws()
        => Assert.Throws<FormatException>(() => DbcParser.ParseHex("ABC"));

    [Fact]
    [DisplayName("空文本返回空列表")]
    public void Parse_Empty_ReturnsEmpty()
        => Assert.Empty(DbcParser.Parse(""));
}
