using System;
using System.Security.Cryptography;
using System.Text;

namespace NewLife.XCoder.Tools.Crypto;

/// <summary>加解密工具支持的操作</summary>
public enum CryptoOperation
{
    /// <summary>MD5 摘要</summary>
    Md5,

    /// <summary>SHA1 摘要</summary>
    Sha1,

    /// <summary>SHA256 摘要</summary>
    Sha256,

    /// <summary>SHA512 摘要</summary>
    Sha512,

    /// <summary>Base64 编码</summary>
    Base64Encode,

    /// <summary>Base64 解码</summary>
    Base64Decode,

    /// <summary>十六进制编码</summary>
    HexEncode,

    /// <summary>十六进制解码</summary>
    HexDecode,

    /// <summary>URL 编码</summary>
    UrlEncode,

    /// <summary>URL 解码</summary>
    UrlDecode,
}

/// <summary>摘要、编码与转义：纯托管实现，所有操作对异常输入抛明确异常</summary>
public static class CryptoService
{
    /// <summary>执行操作</summary>
    /// <param name="input">输入文本</param>
    /// <param name="operation">操作</param>
    public static String Run(String input, CryptoOperation operation)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));

        var bytes = Encoding.UTF8.GetBytes(input);
        return operation switch
        {
            CryptoOperation.Md5 => ToHex(MD5.HashData(bytes)),
            CryptoOperation.Sha1 => ToHex(SHA1.HashData(bytes)),
            CryptoOperation.Sha256 => ToHex(SHA256.HashData(bytes)),
            CryptoOperation.Sha512 => ToHex(SHA512.HashData(bytes)),
            CryptoOperation.Base64Encode => Convert.ToBase64String(bytes),
            CryptoOperation.Base64Decode => Encoding.UTF8.GetString(Convert.FromBase64String(input.Trim())),
            CryptoOperation.HexEncode => Convert.ToHexString(bytes),
            CryptoOperation.HexDecode => Encoding.UTF8.GetString(FromHex(input)),
            CryptoOperation.UrlEncode => Uri.EscapeDataString(input),
            CryptoOperation.UrlDecode => Uri.UnescapeDataString(input),
            _ => throw new ArgumentOutOfRangeException(nameof(operation)),
        };
    }

    /// <summary>字节转小写十六进制</summary>
    /// <param name="data">字节</param>
    public static String ToHex(Byte[] data) => Convert.ToHexString(data).ToLowerInvariant();

    private static Byte[] FromHex(String text)
    {
        var value = text.Trim().Replace(" ", "").Replace("-", "");
        if (value.Length % 2 != 0) throw new FormatException("十六进制长度必须为偶数");

        return Convert.FromHexString(value);
    }
}
