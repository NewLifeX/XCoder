using System;
using System.Collections.Generic;
using System.Linq;
using NewLife.XCoder.Services;

namespace NewLife.XCoder.Tools.Crypto;

/// <summary>输入内容格式</summary>
public enum CryptoInputFormat
{
    /// <summary>普通字符串（UTF-8）</summary>
    Text,

    /// <summary>十六进制</summary>
    Hex,

    /// <summary>Base64</summary>
    Base64,
}

/// <summary>加密解密命令</summary>
public enum CryptoCommand
{
    /// <summary>MD5 32 位</summary>
    Md5_32,

    /// <summary>MD5 16 位</summary>
    Md5_16,

    /// <summary>SHA-1 摘要</summary>
    Sha1,

    /// <summary>SHA-256 摘要</summary>
    Sha256,

    /// <summary>SHA-384 摘要</summary>
    Sha384,

    /// <summary>SHA-512 摘要</summary>
    Sha512,

    /// <summary>CRC-32 校验</summary>
    Crc32,

    /// <summary>CRC-16 校验</summary>
    Crc16,

    /// <summary>HMAC-SHA1</summary>
    HmacSha1,

    /// <summary>HMAC-SHA256</summary>
    HmacSha256,

    /// <summary>HMAC-SHA384</summary>
    HmacSha384,

    /// <summary>HMAC-SHA512</summary>
    HmacSha512,

    /// <summary>HEX 编码</summary>
    HexEncode,

    /// <summary>HEX 解码</summary>
    HexDecode,

    /// <summary>Base64 编码</summary>
    Base64Encode,

    /// <summary>Base64 解码</summary>
    Base64Decode,

    /// <summary>Base64URL 编码</summary>
    Base64UrlEncode,

    /// <summary>Base64URL 解码</summary>
    Base64UrlDecode,

    /// <summary>URL 编码</summary>
    UrlEncode,

    /// <summary>URL 解码</summary>
    UrlDecode,

    /// <summary>HTML 编码</summary>
    HtmlEncode,

    /// <summary>HTML 解码</summary>
    HtmlDecode,

    /// <summary>Unicode 转义</summary>
    UnicodeEncode,

    /// <summary>Unicode 还原</summary>
    UnicodeDecode,

    /// <summary>RSA 加密</summary>
    RsaEncrypt,

    /// <summary>RSA 解密</summary>
    RsaDecrypt,

    /// <summary>RSA 签名</summary>
    RsaSign,

    /// <summary>RSA 验签</summary>
    RsaVerify,

    /// <summary>时间戳转换</summary>
    Timestamp,

    /// <summary>雪花 Id 解析</summary>
    Snowflake,

    /// <summary>JWT 解码</summary>
    JwtDecode,

    /// <summary>生成 GUID</summary>
    NewGuid,

    /// <summary>随机密码</summary>
    RandomPassword,

    /// <summary>机器信息</summary>
    MachineInfo,
}

/// <summary>命令分组名称</summary>
public static class CryptoGroups
{
    /// <summary>摘要</summary>
    public const String Digest = "摘要";

    /// <summary>带密钥摘要</summary>
    public const String KeyedDigest = "带密钥摘要";

    /// <summary>编码与转义</summary>
    public const String Encoding = "编码与转义";

    /// <summary>非对称加密</summary>
    public const String Asymmetric = "非对称加密";

    /// <summary>实用工具</summary>
    public const String Utility = "实用工具";
}

/// <summary>命令元数据。驱动左侧命令栏、参数面板与输入输出选项的显示</summary>
public sealed class CryptoCommandInfo
{
    /// <summary>命令</summary>
    public CryptoCommand Command { get; init; }

    /// <summary>分组</summary>
    public String Group { get; init; } = "";

    /// <summary>显示名称</summary>
    public String Title { get; init; } = "";

    /// <summary>说明</summary>
    public String Description { get; init; } = "";

    /// <summary>输入框占位提示</summary>
    public String InputPlaceholder { get; init; } = "输入待处理文本";

    /// <summary>是否使用输入区</summary>
    public Boolean UsesInput { get; init; } = true;

    /// <summary>是否必须有输入</summary>
    public Boolean RequiresInput { get; init; } = true;

    /// <summary>是否显示输入格式（字符串 / HEX / Base64）</summary>
    public Boolean UsesInputFormat { get; init; }

    /// <summary>是否显示输出格式（字符串 / HEX / Base64）</summary>
    public Boolean UsesOutputFormats { get; init; }

    /// <summary>是否显示 RSA 密钥区</summary>
    public Boolean UsesRsaKey { get; init; }

    /// <summary>是否显示签名输入框</summary>
    public Boolean UsesSignature { get; init; }

    /// <summary>是否显示单行参数输入框</summary>
    public Boolean UsesParameter { get; init; }

    /// <summary>参数是否按字符串 / HEX / Base64 解释</summary>
    public Boolean UsesParameterFormat { get; init; }

    /// <summary>参数用途标识。切换命令时只有用途变化才清空参数</summary>
    public String ParameterScope { get; init; } = "";

    /// <summary>参数标题</summary>
    public String ParameterTitle { get; init; } = "";

    /// <summary>参数占位提示</summary>
    public String ParameterPlaceholder { get; init; } = "";

    /// <summary>搜索关键字（额外英文别名）</summary>
    public String SearchKeys { get; init; } = "";

    /// <summary>当前语言下的分组名称</summary>
    public String DisplayGroup => LocalizationService.T(Group);

    /// <summary>当前语言下的显示名称</summary>
    public String DisplayTitle => LocalizationService.T(Title);

    /// <summary>当前语言下的说明</summary>
    public String DisplayDescription => LocalizationService.T(Description);

    /// <summary>当前语言下的输入占位提示</summary>
    public String DisplayInputPlaceholder => LocalizationService.T(InputPlaceholder);

    /// <summary>当前语言下的参数标题</summary>
    public String DisplayParameterTitle => LocalizationService.T(ParameterTitle);

    /// <summary>当前语言下的参数占位提示</summary>
    public String DisplayParameterPlaceholder => LocalizationService.T(ParameterPlaceholder);
}

/// <summary>命令目录</summary>
public static class CryptoCommands
{
    /// <summary>全部命令（按分组顺序）</summary>
    public static IReadOnlyList<CryptoCommandInfo> All { get; } =
    [
        // 摘要
        new() { Command = CryptoCommand.Md5_32, Group = CryptoGroups.Digest, Title = "MD5-32", Description = "MD5 摘要，输出 32 位十六进制；支持字符串、HEX、Base64 三种输入。", InputPlaceholder = "输入待计算摘要的内容", UsesInputFormat = true, UsesOutputFormats = true, SearchKeys = "md5 hash 摘要 散列" },
        new() { Command = CryptoCommand.Md5_16, Group = CryptoGroups.Digest, Title = "MD5-16", Description = "取 MD5 前 8 字节，输出 16 位十六进制；常见于旧系统密码字段。", InputPlaceholder = "输入待计算摘要的内容", UsesInputFormat = true, UsesOutputFormats = true, SearchKeys = "md5 16 摘要" },
        new() { Command = CryptoCommand.Sha1, Group = CryptoGroups.Digest, Title = "SHA-1", Description = "SHA-1 摘要，输出 160 位（40 个十六进制字符）。", InputPlaceholder = "输入待计算摘要的内容", UsesInputFormat = true, UsesOutputFormats = true, SearchKeys = "sha1 sha 摘要 散列" },
        new() { Command = CryptoCommand.Sha256, Group = CryptoGroups.Digest, Title = "SHA-256", Description = "SHA-256 摘要，输出 256 位（64 个十六进制字符）。", InputPlaceholder = "输入待计算摘要的内容", UsesInputFormat = true, UsesOutputFormats = true, SearchKeys = "sha256 sha 摘要 散列" },
        new() { Command = CryptoCommand.Sha384, Group = CryptoGroups.Digest, Title = "SHA-384", Description = "SHA-384 摘要，输出 384 位（96 个十六进制字符）。", InputPlaceholder = "输入待计算摘要的内容", UsesInputFormat = true, UsesOutputFormats = true, SearchKeys = "sha384 sha 摘要 散列" },
        new() { Command = CryptoCommand.Sha512, Group = CryptoGroups.Digest, Title = "SHA-512", Description = "SHA-512 摘要，输出 512 位（128 个十六进制字符）。", InputPlaceholder = "输入待计算摘要的内容", UsesInputFormat = true, UsesOutputFormats = true, SearchKeys = "sha512 sha 摘要 散列" },
        new() { Command = CryptoCommand.Crc32, Group = CryptoGroups.Digest, Title = "CRC-32", Description = "CRC-32（IEEE 802.3），输出十进制、十六进制、字节序与 Base64，常用于文件校验。", InputPlaceholder = "输入待校验的内容", UsesInputFormat = true, SearchKeys = "crc32 校验 checksum" },
        new() { Command = CryptoCommand.Crc16, Group = CryptoGroups.Digest, Title = "CRC-16", Description = "CRC-16/CCITT 与 CRC-16/Modbus，后者用于 Modbus RTU 报文。", InputPlaceholder = "输入待校验的内容", UsesInputFormat = true, SearchKeys = "crc16 校验 modbus checksum" },

        // 带密钥摘要
        new() { Command = CryptoCommand.HmacSha1, Group = CryptoGroups.KeyedDigest, Title = "HMAC-SHA1", Description = "以密码为密钥计算 HMAC-SHA1；密码支持字符串、HEX 与 Base64 三种格式。", InputPlaceholder = "输入待计算摘要的内容", UsesInputFormat = true, UsesOutputFormats = true, UsesParameter = true, UsesParameterFormat = true, ParameterScope = "hmac", ParameterTitle = "密码 / 密钥", ParameterPlaceholder = "留空使用空密钥", SearchKeys = "hmac sha1 密钥 签名" },
        new() { Command = CryptoCommand.HmacSha256, Group = CryptoGroups.KeyedDigest, Title = "HMAC-SHA256", Description = "以密码为密钥计算 HMAC-SHA256；密码支持字符串、HEX 与 Base64 三种格式。", InputPlaceholder = "输入待计算摘要的内容", UsesInputFormat = true, UsesOutputFormats = true, UsesParameter = true, UsesParameterFormat = true, ParameterScope = "hmac", ParameterTitle = "密码 / 密钥", ParameterPlaceholder = "留空使用空密钥", SearchKeys = "hmac sha256 密钥 签名" },
        new() { Command = CryptoCommand.HmacSha384, Group = CryptoGroups.KeyedDigest, Title = "HMAC-SHA384", Description = "以密码为密钥计算 HMAC-SHA384；密码支持字符串、HEX 与 Base64 三种格式。", InputPlaceholder = "输入待计算摘要的内容", UsesInputFormat = true, UsesOutputFormats = true, UsesParameter = true, UsesParameterFormat = true, ParameterScope = "hmac", ParameterTitle = "密码 / 密钥", ParameterPlaceholder = "留空使用空密钥", SearchKeys = "hmac sha384 密钥 签名" },
        new() { Command = CryptoCommand.HmacSha512, Group = CryptoGroups.KeyedDigest, Title = "HMAC-SHA512", Description = "以密码为密钥计算 HMAC-SHA512；密码支持字符串、HEX 与 Base64 三种格式。", InputPlaceholder = "输入待计算摘要的内容", UsesInputFormat = true, UsesOutputFormats = true, UsesParameter = true, UsesParameterFormat = true, ParameterScope = "hmac", ParameterTitle = "密码 / 密钥", ParameterPlaceholder = "留空使用空密钥", SearchKeys = "hmac sha512 密钥 签名" },

        // 编码与转义
        new() { Command = CryptoCommand.HexEncode, Group = CryptoGroups.Encoding, Title = "HEX 编码", Description = "字节转十六进制，同时给出大写、小写、短横线与空格分隔四种形式。", InputPlaceholder = "输入待编码的文本", UsesInputFormat = true, SearchKeys = "hex 十六进制 编码" },
        new() { Command = CryptoCommand.HexDecode, Group = CryptoGroups.Encoding, Title = "HEX 解码", Description = "十六进制转文本，自动忽略空格、短横线与 0x 前缀。", InputPlaceholder = "输入十六进制，如 90-01-50 或 0x9001", SearchKeys = "hex 十六进制 解码" },
        new() { Command = CryptoCommand.Base64Encode, Group = CryptoGroups.Encoding, Title = "Base64 编码", Description = "输出标准 Base64 与 URL 安全 Base64（无填充，+ / 替换为 - _）。", InputPlaceholder = "输入待编码的文本", UsesInputFormat = true, SearchKeys = "base64 编码" },
        new() { Command = CryptoCommand.Base64Decode, Group = CryptoGroups.Encoding, Title = "Base64 解码", Description = "解码标准或 URL 安全 Base64，支持点分隔的多段内容（如 JWT）。", InputPlaceholder = "输入 Base64 文本", SearchKeys = "base64 解码" },
        new() { Command = CryptoCommand.Base64UrlEncode, Group = CryptoGroups.Encoding, Title = "Base64URL 编码", Description = "RFC 4648 URL 安全 Base64：无填充，+ / 替换为 - _。", InputPlaceholder = "输入待编码的文本", UsesInputFormat = true, SearchKeys = "base64url base64 编码 url" },
        new() { Command = CryptoCommand.Base64UrlDecode, Group = CryptoGroups.Encoding, Title = "Base64URL 解码", Description = "还原 URL 安全 Base64，自动补齐填充。", InputPlaceholder = "输入 Base64URL 文本", SearchKeys = "base64url base64 解码 url" },
        new() { Command = CryptoCommand.UrlEncode, Group = CryptoGroups.Encoding, Title = "URL 编码", Description = "同时给出 RFC 3986（空格 %20）与表单（空格 +）两种编码。", InputPlaceholder = "输入待编码的文本或 URL", SearchKeys = "url encode 转义 uri 百分号" },
        new() { Command = CryptoCommand.UrlDecode, Group = CryptoGroups.Encoding, Title = "URL 解码", Description = "还原 URL 百分号编码，兼容 + 表示空格。", InputPlaceholder = "输入含 %XX 的 URL 或文本", SearchKeys = "url decode 反转义 uri 百分号" },
        new() { Command = CryptoCommand.HtmlEncode, Group = CryptoGroups.Encoding, Title = "HTML 编码", Description = "把 < > & 等字符转成 HTML 实体。", InputPlaceholder = "输入待编码的 HTML 或文本", SearchKeys = "html encode 实体 编码" },
        new() { Command = CryptoCommand.HtmlDecode, Group = CryptoGroups.Encoding, Title = "HTML 解码", Description = "把 HTML 实体还原为字符。", InputPlaceholder = "输入含 &lt; &amp; 等实体的文本", SearchKeys = "html decode 实体 解码" },
        new() { Command = CryptoCommand.UnicodeEncode, Group = CryptoGroups.Encoding, Title = "Unicode 转义", Description = "非 ASCII 与控制字符转为 uXXXX，便于放进源码字符串。", InputPlaceholder = "输入待转义的文本", SearchKeys = "unicode 转义 escape u4e00 中文" },
        new() { Command = CryptoCommand.UnicodeDecode, Group = CryptoGroups.Encoding, Title = "Unicode 还原", Description = "把 uXXXX / UXXXXXXXX 还原为字符。", InputPlaceholder = "输入含 u4E2D 的文本", SearchKeys = "unicode 还原 unescape u4e00 中文" },

        // 非对称加密
        new() { Command = CryptoCommand.RsaEncrypt, Group = CryptoGroups.Asymmetric, Title = "RSA 加密", Description = "RSA 公钥加密（PKCS#1 填充）；密钥留空时自动生成 2048 位密钥对。", InputPlaceholder = "输入待加密的明文", UsesInputFormat = true, UsesOutputFormats = true, UsesRsaKey = true, SearchKeys = "rsa 加密 公钥 非对称" },
        new() { Command = CryptoCommand.RsaDecrypt, Group = CryptoGroups.Asymmetric, Title = "RSA 解密", Description = "RSA 私钥解密，自动尝试 OAEP 与 PKCS#1 填充。", InputPlaceholder = "输入 Base64 或 HEX 密文", UsesInputFormat = true, UsesOutputFormats = true, UsesRsaKey = true, SearchKeys = "rsa 解密 私钥 非对称" },
        new() { Command = CryptoCommand.RsaSign, Group = CryptoGroups.Asymmetric, Title = "RSA 签名", Description = "RSA-SHA256 签名，输出签名值；私钥留空时自动生成。", InputPlaceholder = "输入待签名的原文", UsesInputFormat = true, UsesOutputFormats = true, UsesRsaKey = true, SearchKeys = "rsa 签名 sign sha256 私钥" },
        new() { Command = CryptoCommand.RsaVerify, Group = CryptoGroups.Asymmetric, Title = "RSA 验签", Description = "RSA-SHA256 验签：输入区放原文，参数区填公钥与签名。", InputPlaceholder = "输入待验签的原文", UsesInputFormat = true, UsesRsaKey = true, UsesSignature = true, SearchKeys = "rsa 验签 verify 公钥 签名" },

        // 实用工具
        new() { Command = CryptoCommand.Timestamp, Group = CryptoGroups.Utility, Title = "时间戳", Description = "时间与 Unix 时间戳互转，同时给出本地时间、UTC 与 ISO 8601；留空取当前时间。", InputPlaceholder = "输入 2026-11-11 22:47 或 1762872431；留空取当前时间", RequiresInput = false, SearchKeys = "时间戳 unix timestamp 时间 日期" },
        new() { Command = CryptoCommand.Snowflake, Group = CryptoGroups.Utility, Title = "雪花 Id", Description = "解析雪花 Id 的时间、节点与序号；可在参数区指定基准时间。", InputPlaceholder = "输入雪花 Id，如 18446744073709551615", UsesParameter = true, ParameterScope = "snowflake-base", ParameterTitle = "时间基准（可空，默认 1970-01-01）", ParameterPlaceholder = "如 2010-01-01 或留空", SearchKeys = "雪花 snowflake id 分布式" },
        new() { Command = CryptoCommand.JwtDecode, Group = CryptoGroups.Utility, Title = "JWT 解码", Description = "解析 JWT 的 Header 与 Payload，显示签发/过期时间；不校验签名。", InputPlaceholder = "粘贴 JWT 或 Bearer 令牌", SearchKeys = "jwt token 令牌 解码" },
        new() { Command = CryptoCommand.NewGuid, Group = CryptoGroups.Utility, Title = "GUID", Description = "生成新 GUID，输出 N / D / B / P / X 五种格式。", UsesInput = false, RequiresInput = false, SearchKeys = "guid uuid 生成" },
        new() { Command = CryptoCommand.RandomPassword, Group = CryptoGroups.Utility, Title = "随机密码", Description = "生成 5 个随机密码，字符集排除易混淆字符；参数区可改长度。", UsesInput = false, RequiresInput = false, UsesParameter = true, ParameterScope = "password-length", ParameterTitle = "密码长度（4~128）", ParameterPlaceholder = "默认 16", SearchKeys = "密码 password random 随机 生成" },
        new() { Command = CryptoCommand.MachineInfo, Group = CryptoGroups.Utility, Title = "机器信息", Description = "系统、处理器、内存与 .NET 运行环境信息。", UsesInput = false, RequiresInput = false, SearchKeys = "机器 系统 环境 machine info 内存 cpu" },
    ];

    /// <summary>按命令查找元数据</summary>
    /// <param name="command">命令</param>
    /// <returns>命令元数据</returns>
    public static CryptoCommandInfo Find(CryptoCommand command) => All.FirstOrDefault(e => e.Command == command) ?? All[0];
}
