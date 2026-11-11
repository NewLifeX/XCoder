using System;
using System.ComponentModel;
using NewLife.XCoder.Tools.Symmetric;

namespace XCoder.App.Tests;

/// <summary>对称加解密测试</summary>
public class SymmetricCryptoTests
{
    private const String Key = "NewLife.XCoder.Key.0123456789";
    private const String Iv = "Xcoder.Init.Vect";

    [Fact]
    [DisplayName("AES 加密后可用同一密钥解密")]
    public void Aes_RoundTrip()
    {
        const String text = "码神工具 - NewLife.XCoder";

        var cipher = SymmetricCrypto.Encrypt(text, CryptoKind.Aes, Key, Iv);
        var result = SymmetricCrypto.Decrypt(cipher, CryptoKind.Aes, Key, Iv);

        Assert.Equal(text, result);
        Assert.NotEqual(text, cipher);
    }

    [Fact]
    [DisplayName("DES 十六进制输出可往返")]
    public void Des_RoundTrip_Hex()
    {
        const String text = "0123456789";

        var cipher = SymmetricCrypto.Encrypt(text, CryptoKind.Des, "12345678", "87654321", true);
        var result = SymmetricCrypto.Decrypt(cipher, CryptoKind.Des, "12345678", "87654321", true);

        Assert.Equal(text, result);
        Assert.Matches("^[0-9A-F]+$", cipher);
    }

    [Fact]
    [DisplayName("空密钥自动补零仍可往返")]
    public void EmptyKey_IsPadded()
    {
        var cipher = SymmetricCrypto.Encrypt("abc", CryptoKind.Aes, "", "");
        var result = SymmetricCrypto.Decrypt(cipher, CryptoKind.Aes, "", "");

        Assert.Equal("abc", result);
    }

    [Fact]
    [DisplayName("密文损坏时解密抛出异常而不产生脏数据")]
    public void InvalidCipher_Throws()
    {
        Assert.ThrowsAny<Exception>(() => SymmetricCrypto.Decrypt("not-base64!", CryptoKind.Aes, Key, Iv));
    }

    [Fact]
    [DisplayName("十六进制长度必须为偶数")]
    public void InvalidHex_Throws()
    {
        Assert.Throws<FormatException>(() => SymmetricCrypto.Decrypt("ABC", CryptoKind.Aes, Key, Iv, true));
    }
}
