using System;
using System.ComponentModel;
using NewLife.XCoder.Tools.Crypto;

namespace XCoder.App.Tests;

/// <summary>摘要与编解码测试</summary>
public class CryptoServiceTests
{
    [Fact]
    [DisplayName("MD5 摘要结果正确")]
    public void Md5_Matches_KnownValue()
        => Assert.Equal("900150983cd24fb0d6963f7d28e17f72", CryptoService.Run("abc", CryptoOperation.Md5));

    [Fact]
    [DisplayName("SHA256 摘要结果正确")]
    public void Sha256_Matches_KnownValue()
        => Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", CryptoService.Run("abc", CryptoOperation.Sha256));

    [Fact]
    [DisplayName("Base64 编解码往返")]
    public void Base64_RoundTrip()
    {
        const String text = "码神工具 NewLife.XCoder";
        var encoded = CryptoService.Run(text, CryptoOperation.Base64Encode);

        Assert.Equal(text, CryptoService.Run(encoded, CryptoOperation.Base64Decode));
    }

    [Fact]
    [DisplayName("十六进制编解码往返")]
    public void Hex_RoundTrip()
    {
        const String text = "Hello 码神";
        var encoded = CryptoService.Run(text, CryptoOperation.HexEncode);

        Assert.Equal(text, CryptoService.Run(encoded, CryptoOperation.HexDecode));
        Assert.Matches("^[0-9A-F]+$", encoded);
    }

    [Fact]
    [DisplayName("URL 编解码往返")]
    public void Url_RoundTrip()
    {
        const String text = "a=1&b=中文 空格/路径";
        var encoded = CryptoService.Run(text, CryptoOperation.UrlEncode);

        Assert.NotEqual(text, encoded);
        Assert.Equal(text, CryptoService.Run(encoded, CryptoOperation.UrlDecode));
    }

    [Fact]
    [DisplayName("非法 Base64 输入抛异常")]
    public void Invalid_Base64_Throws()
        => Assert.ThrowsAny<Exception>(() => CryptoService.Run("***", CryptoOperation.Base64Decode));

    [Fact]
    [DisplayName("奇数长度十六进制抛 FormatException")]
    public void Odd_Hex_Throws()
        => Assert.Throws<FormatException>(() => CryptoService.Run("ABC", CryptoOperation.HexDecode));
}
