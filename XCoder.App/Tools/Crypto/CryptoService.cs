using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using NewLife;
using NewLife.Data;
using NewLife.Security;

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

/// <summary>命令参数</summary>
public sealed class CryptoOptions
{
    /// <summary>输入格式</summary>
    public CryptoInputFormat InputFormat { get; set; } = CryptoInputFormat.Text;

    /// <summary>参数格式。密码类参数可分别按字符串、HEX 或 Base64 解释</summary>
    public CryptoInputFormat ParameterFormat { get; set; } = CryptoInputFormat.Text;

    /// <summary>输出字符串形式</summary>
    public Boolean TextOutput { get; set; }

    /// <summary>输出 HEX 形式</summary>
    public Boolean HexOutput { get; set; } = true;

    /// <summary>输出 Base64 形式</summary>
    public Boolean Base64Output { get; set; } = true;

    /// <summary>RSA 密钥（XML / PEM / Base64）</summary>
    public String Key { get; set; } = "";

    /// <summary>签名（Base64 或 HEX）</summary>
    public String Signature { get; set; } = "";

    /// <summary>附加参数：雪花基准时间、密码长度等</summary>
    public String Parameter { get; set; } = "";
}

/// <summary>命令执行结果</summary>
public sealed class CryptoResult
{
    /// <summary>输出文本</summary>
    public String Text { get; init; } = "";

    /// <summary>按字符串 / HEX / Base64 分组的结果条目。为空时界面直接展示 <see cref="Text"/></summary>
    public IReadOnlyList<CryptoOutput> Outputs { get; init; } = [];

    /// <summary>是否为业务失败（如验签不通过），区别于抛出异常</summary>
    public Boolean IsError { get; init; }

    /// <summary>字符串隐式转换为结果</summary>
    /// <param name="text">输出文本</param>
    public static implicit operator CryptoResult(String text) => new() { Text = text ?? "" };
}

/// <summary>结果条目</summary>
public sealed class CryptoOutput
{
    /// <summary>显示名称，如“字符串”“HEX”“Base64”</summary>
    public String Label { get; init; } = "";

    /// <summary>当前值</summary>
    public String Value { get; init; } = "";

    /// <summary>回填原文时应采用的格式</summary>
    public CryptoInputFormat Format { get; init; }

    /// <summary>同一格式下的变体，如 HEX 的大写 / 小写 / 短横线 / 空格</summary>
    public IReadOnlyList<CryptoOutputVariant> Variants { get; init; } = [];
}

/// <summary>结果变体</summary>
public sealed class CryptoOutputVariant
{
    /// <summary>显示名称</summary>
    public String Label { get; init; } = "";

    /// <summary>变体值</summary>
    public String Value { get; init; } = "";
}

/// <summary>摘要、编码与转义：纯托管实现，所有操作对异常输入抛明确异常</summary>
public static class CryptoService
{
    private const String NewLine = "\r\n";

    private static readonly System.Text.RegularExpressions.Regex _unicodeRegex = new(@"\\u([0-9a-fA-F]{4})|\\U([0-9a-fA-F]{8})", RegexOptions.Compiled);

    #region 旧接口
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
    #endregion

    #region 命令分发
    /// <summary>执行命令</summary>
    /// <param name="command">命令</param>
    /// <param name="input">输入文本</param>
    /// <param name="options">命令参数</param>
    /// <returns>执行结果</returns>
    public static CryptoResult Execute(CryptoCommand command, String input, CryptoOptions? options = null)
    {
        input ??= "";
        options ??= new CryptoOptions();

        Byte[] InputBytes() => GetInputBytes(input, options.InputFormat);

        switch (command)
        {
            case CryptoCommand.Md5_32:
                return FormatBytes(MD5.HashData(InputBytes()), options);
            case CryptoCommand.Md5_16:
                return FormatBytes(MD5.HashData(InputBytes())[..8], options);
            case CryptoCommand.Sha1:
                return FormatBytes(SHA1.HashData(InputBytes()), options);
            case CryptoCommand.Sha256:
                return FormatBytes(SHA256.HashData(InputBytes()), options);
            case CryptoCommand.Sha384:
                return FormatBytes(SHA384.HashData(InputBytes()), options);
            case CryptoCommand.Sha512:
                return FormatBytes(SHA512.HashData(InputBytes()), options);
            case CryptoCommand.HmacSha1:
                return FormatBytes(HMACSHA1.HashData(GetInputBytes(options.Parameter, options.ParameterFormat), InputBytes()), options);
            case CryptoCommand.HmacSha256:
                return FormatBytes(HMACSHA256.HashData(GetInputBytes(options.Parameter, options.ParameterFormat), InputBytes()), options);
            case CryptoCommand.HmacSha384:
                return FormatBytes(HMACSHA384.HashData(GetInputBytes(options.Parameter, options.ParameterFormat), InputBytes()), options);
            case CryptoCommand.HmacSha512:
                return FormatBytes(HMACSHA512.HashData(GetInputBytes(options.Parameter, options.ParameterFormat), InputBytes()), options);
            case CryptoCommand.Crc32:
                return Crc32Value(InputBytes());
            case CryptoCommand.Crc16:
                return Crc16Value(InputBytes());

            case CryptoCommand.HexEncode:
                return HexEncodeValue(InputBytes());
            case CryptoCommand.HexDecode:
                return TextValue(Encoding.UTF8.GetString(FromHex(input)));
            case CryptoCommand.Base64Encode:
                return Base64EncodeValue(InputBytes());
            case CryptoCommand.Base64Decode:
                return Base64DecodeValue(input);
            case CryptoCommand.Base64UrlEncode:
                return Base64UrlEncodeValue(InputBytes());
            case CryptoCommand.Base64UrlDecode:
                return TextValue(Encoding.UTF8.GetString(FromBase64(input)));
            case CryptoCommand.UrlEncode:
                return UrlEncodeValue(input);
            case CryptoCommand.UrlDecode:
                return TextValue(System.Net.WebUtility.UrlDecode(input));
            case CryptoCommand.HtmlEncode:
                return TextValue(System.Net.WebUtility.HtmlEncode(input));
            case CryptoCommand.HtmlDecode:
                return TextValue(System.Net.WebUtility.HtmlDecode(input));
            case CryptoCommand.UnicodeEncode:
                return TextValue(UnicodeEncodeValue(input).Text);
            case CryptoCommand.UnicodeDecode:
                return TextValue(UnicodeDecodeValue(input).Text);

            case CryptoCommand.RsaEncrypt:
                return RsaEncryptValue(InputBytes(), options);
            case CryptoCommand.RsaDecrypt:
                return RsaDecryptValue(InputBytes(), options);
            case CryptoCommand.RsaSign:
                return RsaSignValue(InputBytes(), options);
            case CryptoCommand.RsaVerify:
                return RsaVerifyValue(InputBytes(), options);

            case CryptoCommand.Timestamp:
                return TimestampValue(input);
            case CryptoCommand.Snowflake:
                return SnowflakeValue(input, options);
            case CryptoCommand.JwtDecode:
                return JwtValue(input);
            case CryptoCommand.NewGuid:
                return GuidValue();
            case CryptoCommand.RandomPassword:
                return RandomPasswordValue(options);
            case CryptoCommand.MachineInfo:
                return MachineInfoValue();

            default:
                throw new ArgumentOutOfRangeException(nameof(command));
        }
    }

    /// <summary>产生非对称密钥对</summary>
    /// <param name="keySize">密钥长度，默认 2048 位</param>
    /// <returns>私钥与公钥</returns>
    public static (String PrivateKey, String PublicKey) GenerateRsaKeyPair(Int32 keySize = 2048)
    {
        var keys = RSAHelper.GenerateKey(keySize);
        return keys.Length > 1 ? (keys[0], keys[1]) : (keys[0], keys[0]);
    }
    #endregion

    #region 摘要与校验
    private static CryptoResult Crc32Value(Byte[] data)
    {
        var crc = Crc32.Compute(data, 0, data.Length);
        var bytes = BigEndian(crc);
        var hex = BitConverter.ToString(bytes).Replace("-", " ");
        var base64 = Convert.ToBase64String(bytes);

        return new CryptoResult
        {
            Text = String.Join(NewLine,
                $"十进制：{crc}",
                $"十六进制：0x{crc:X8}",
                $"字节序：{hex}",
                $"Base64：{base64}"),
            Outputs =
            [
                new CryptoOutput { Label = "十进制", Value = crc.ToString(), Format = CryptoInputFormat.Text },
                new CryptoOutput { Label = "十六进制", Value = $"0x{crc:X8}", Format = CryptoInputFormat.Text },
                new CryptoOutput { Label = "字节序", Value = hex, Format = CryptoInputFormat.Hex },
                new CryptoOutput { Label = "Base64", Value = base64, Format = CryptoInputFormat.Base64 },
            ],
        };
    }

    private static CryptoResult Crc16Value(Byte[] data)
    {
        var ccitt = Crc16.Compute(data, 0, data.Length);
        var modbus = Crc16.ComputeModbus(data, 0, data.Length);

        return new CryptoResult
        {
            Text = String.Join(NewLine,
                $"CRC16/CCITT：{ccitt:X4}（十进制 {ccitt}）",
                $"CRC16/Modbus：{modbus:X4}（十进制 {modbus}）",
                $"Modbus 报文顺序：{(Byte)modbus:X2} {(Byte)(modbus >> 8):X2}"),
            Outputs =
            [
                new CryptoOutput { Label = "CCITT", Value = ccitt.ToString("X4"), Format = CryptoInputFormat.Hex },
                new CryptoOutput { Label = "Modbus", Value = modbus.ToString("X4"), Format = CryptoInputFormat.Hex },
                new CryptoOutput { Label = "Modbus 报文顺序", Value = $"{(Byte)modbus:X2} {(Byte)(modbus >> 8):X2}", Format = CryptoInputFormat.Hex },
            ],
        };
    }

    private static Byte[] BigEndian(UInt32 value) => [(Byte)(value >> 24), (Byte)(value >> 16), (Byte)(value >> 8), (Byte)value];
    #endregion

    #region 编码与转义
    private static CryptoResult HexEncodeValue(Byte[] data)
    {
        if (data.Length == 0) return "";

        var hex = Convert.ToHexString(data);
        var lower = hex.ToLowerInvariant();
        var dashed = BitConverter.ToString(data);
        var spaced = dashed.Replace('-', ' ');

        return new CryptoResult
        {
            Text = String.Join(NewLine, hex, lower, dashed, spaced),
            Outputs =
            [
                new CryptoOutput
                {
                    Label = "HEX",
                    Value = hex,
                    Format = CryptoInputFormat.Hex,
                    Variants =
                    [
                        new() { Label = "大写", Value = hex },
                        new() { Label = "小写", Value = lower },
                        new() { Label = "短横线", Value = dashed },
                        new() { Label = "空格", Value = spaced },
                    ],
                },
            ],
        };
    }

    private static CryptoResult Base64EncodeValue(Byte[] data)
    {
        var standard = Convert.ToBase64String(data);
        var url = ToBase64Url(data);

        return new CryptoResult
        {
            Text = url == standard ? standard : standard + NewLine + url,
            Outputs =
            [
                new CryptoOutput
                {
                    Label = "Base64",
                    Value = standard,
                    Format = CryptoInputFormat.Base64,
                    Variants =
                    [
                        new() { Label = "标准", Value = standard },
                        new() { Label = "URL 安全", Value = url },
                    ],
                },
            ],
        };
    }

    private static CryptoResult Base64DecodeValue(String input)
    {
        var parts = input.Trim().Split('.');
        if (parts.Length <= 1) return TextValue(Encoding.UTF8.GetString(FromBase64(input)));

        return TextValue(String.Join(NewLine, parts.Select(e => Encoding.UTF8.GetString(FromBase64(e)))));
    }

    private static CryptoResult Base64UrlEncodeValue(Byte[] data)
    {
        var value = ToBase64Url(data);

        return new CryptoResult
        {
            Text = value,
            Outputs = [new CryptoOutput { Label = "Base64URL", Value = value, Format = CryptoInputFormat.Base64 }],
        };
    }

    private static CryptoResult TextValue(String text) => new()
    {
        Text = text,
        Outputs = [new CryptoOutput { Label = "字符串", Value = text, Format = CryptoInputFormat.Text }],
    };

    private static CryptoResult UrlEncodeValue(String input)
    {
        var rfc = Uri.EscapeDataString(input);
        var form = System.Net.WebUtility.UrlEncode(input);

        return new CryptoResult
        {
            Text = rfc == form ? rfc : rfc + NewLine + form,
            Outputs = rfc == form
                ? [new CryptoOutput { Label = "URL 编码", Value = rfc, Format = CryptoInputFormat.Text }]
                :
                [
                    new CryptoOutput { Label = "RFC 3986", Value = rfc, Format = CryptoInputFormat.Text },
                    new CryptoOutput { Label = "表单", Value = form, Format = CryptoInputFormat.Text },
                ],
        };
    }

    private static CryptoResult UnicodeEncodeValue(String input)
    {
        var sb = new StringBuilder(input.Length + 16);
        foreach (var ch in input)
        {
            if (ch > 0x7E || ch < 0x20) sb.Append("\\u").Append(((Int32)ch).ToString("X4"));
            else sb.Append(ch);
        }

        return sb.ToString();
    }

    private static CryptoResult UnicodeDecodeValue(String input) => _unicodeRegex.Replace(input, m =>
    {
        if (m.Groups[1].Success) return ((Char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString();

        return Char.ConvertFromUtf32(Convert.ToInt32(m.Groups[2].Value, 16));
    });

    /// <summary>字节转 URL 安全 Base64</summary>
    /// <param name="data">字节</param>
    public static String ToBase64Url(Byte[] data) => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    #endregion

    #region 非对称加密
    private static CryptoResult RsaEncryptValue(Byte[] data, CryptoOptions options)
    {
        var key = RequireKey(options.Key, "请先在参数区填入 RSA 公钥，或点击“生成密钥对”。");
        try
        {
            return FormatBytes(RSAHelper.Encrypt(data, key, false), options);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("RSA 加密失败：请确认密钥有效，且 2048 位密钥单次明文不超过 190 字节。", ex);
        }
    }

    private static CryptoResult RsaDecryptValue(Byte[] data, CryptoOptions options)
    {
        var key = RequireKey(options.Key, "RSA 解密需要私钥，请在参数区填入私钥。");
        Byte[] plain;
        try
        {
            plain = RSAHelper.Decrypt(data, key, true);
        }
        catch
        {
            try
            {
                plain = RSAHelper.Decrypt(data, key, false);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("RSA 解密失败：请确认密钥为私钥，且密文由匹配的公钥加密。", ex);
            }
        }

        return FormatBytes(plain, options);
    }

    private static CryptoResult RsaSignValue(Byte[] data, CryptoOptions options)
    {
        var key = RequireKey(options.Key, "RSA 签名需要私钥，请在参数区填入私钥。");
        try
        {
            return FormatBytes(RSAHelper.SignSha256(data, key), options);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("RSA 签名失败：请确认私钥有效。", ex);
        }
    }

    private static CryptoResult RsaVerifyValue(Byte[] data, CryptoOptions options)
    {
        var key = RequireKey(options.Key, "RSA 验签需要公钥，请在参数区填入公钥。");
        if (options.Signature.IsNullOrEmpty()) throw new ArgumentException("请填写待验证的签名。");

        var signature = ParseSignature(options.Signature);
        Boolean success;
        try
        {
            success = RSAHelper.VerifySha256(data, key, signature);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("RSA 验签失败：请确认公钥与签名格式正确。", ex);
        }

        return new CryptoResult { Text = success ? "验证通过 ✔" : "验证失败 ✘", IsError = !success };
    }

    private static Byte[] ParseSignature(String text)
    {
        var value = text.Trim();
        var compact = value.Replace(" ", "").Replace("-", "").Replace("\r", "").Replace("\n", "");
        if (compact.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) compact = compact[2..];
        if (compact.Length >= 2 && compact.Length % 2 == 0 && compact.All(Uri.IsHexDigit)) return Convert.FromHexString(compact);

        return FromBase64(value);
    }

    private static String RequireKey(String key, String message)
    {
        key = (key ?? "").Trim();
        if (key.Length == 0) throw new ArgumentException(message);

        return key;
    }
    #endregion

    #region 实用工具
    private static CryptoResult TimestampValue(String input)
    {
        var text = input.Trim();
        DateTime dt;
        if (text.Length == 0)
        {
            dt = DateTime.Now;
        }
        else if (Int64.TryParse(text, out var value))
        {
            Int64 ms;
            try
            {
                ms = Math.Abs(value) >= 100_000_000_000L ? value : checked(value * 1000);
            }
            catch (OverflowException)
            {
                throw new FormatException("时间戳超出可转换范围。");
            }

            try
            {
                dt = DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
            }
            catch (ArgumentOutOfRangeException)
            {
                throw new FormatException("时间戳超出可转换范围。");
            }
        }
        else if (!DateTime.TryParse(text, out dt))
        {
            throw new FormatException("无法识别的时间格式，请输入 2026-11-11 22:47 或 1762872431 这样的时间戳。");
        }

        var dto = new DateTimeOffset(dt);
        var span = DateTime.Now - dt;
        var relative = span >= TimeSpan.Zero ? $"{FormatSpan(span)}前" : $"{FormatSpan(span.Negate())}后";

        return String.Join(NewLine,
            $"本地时间：{dt:yyyy-MM-dd HH:mm:ss.fff}",
            $"UTC 时间：{dt.ToUniversalTime():yyyy-MM-dd HH:mm:ss.fff}",
            $"Unix 秒：{dto.ToUnixTimeSeconds()}",
            $"Unix 毫秒：{dto.ToUnixTimeMilliseconds()}",
            $"ISO 8601：{dto:yyyy-MM-dd'T'HH:mm:ss.fffzzz}",
            $"距现在：{relative}");
    }

    private static CryptoResult SnowflakeValue(String input, CryptoOptions options)
    {
        if (!Int64.TryParse(input.Trim(), out var id) || id <= 0) throw new FormatException("请输入有效的雪花 Id（正整数）。");

        var snow = new Snowflake();
        if (!options.Parameter.IsNullOrEmpty())
        {
            if (!DateTime.TryParse(options.Parameter.Trim(), out var baseTime)) throw new FormatException("基准时间格式无法识别。");
            snow.StartTimestamp = baseTime;
        }

        if (!snow.TryParse(id, out var time, out var workerId, out var sequence)) throw new FormatException("这不是有效的雪花 Id。");

        var t = (Int64)(time - snow.StartTimestamp).TotalMilliseconds;

        return String.Join(NewLine,
            $"Id：{id}",
            $"十六进制：{id:X16}",
            $"时间：{time:yyyy-MM-dd HH:mm:ss.fff}",
            $"基准：{snow.StartTimestamp:yyyy-MM-dd HH:mm:ss}",
            $"节点：{workerId}（0x{workerId:X3}）",
            $"序号：{sequence}（0x{sequence:X3}）",
            $"时间偏移：{t} 毫秒");
    }

    private static CryptoResult JwtValue(String input)
    {
        var token = input.Trim();
        if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) token = token[7..].Trim();

        var parts = token.Split('.');
        if (parts.Length < 2) throw new FormatException("JWT 格式错误：至少需要 header.payload 两段。");

        var header = DecodeBase64UrlText(parts[0]);
        var payload = DecodeBase64UrlText(parts[1]);

        var sb = new StringBuilder();
        sb.AppendLine("Header");
        sb.AppendLine(PrettyJson(header));
        sb.AppendLine();
        sb.AppendLine("Payload");
        sb.AppendLine(PrettyJson(payload));

        var exp = ReadJwtTime(payload, "exp");
        var iat = ReadJwtTime(payload, "iat");
        var nbf = ReadJwtTime(payload, "nbf");
        if (iat != null || nbf != null || exp != null) sb.AppendLine();

        if (iat != null) sb.AppendLine($"签发时间 (iat)：{iat:yyyy-MM-dd HH:mm:ss}");
        if (nbf != null) sb.AppendLine($"生效时间 (nbf)：{nbf:yyyy-MM-dd HH:mm:ss}");
        if (exp != null)
        {
            var left = exp.Value - DateTime.Now;
            sb.AppendLine($"过期时间 (exp)：{exp:yyyy-MM-dd HH:mm:ss}（{(left < TimeSpan.Zero ? "已过期" : "剩余 " + FormatSpan(left))}）");
        }
        if (parts.Length > 2) sb.AppendLine($"签名：{parts[2]}（未校验）");

        return sb.ToString().TrimEnd();
    }

    private static String DecodeBase64UrlText(String text) => Encoding.UTF8.GetString(FromBase64(text));

    private static String PrettyJson(String text)
    {
        try
        {
            using var doc = JsonDocument.Parse(text);
            using var stream = new System.IO.MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions
            {
                Indented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            }))
            {
                doc.RootElement.WriteTo(writer);
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }
        catch
        {
            return text;
        }
    }

    private static DateTime? ReadJwtTime(String payload, String name)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            if (doc.RootElement.TryGetProperty(name, out var item) && item.TryGetInt64(out var seconds))
                return DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime;
        }
        catch
        {
            // 非 JSON 或时间越界时忽略
        }

        return null;
    }

    private static CryptoResult GuidValue()
    {
        var guid = Guid.NewGuid();

        return String.Join(NewLine,
            $"N：{guid:N}",
            $"D：{guid:D}",
            $"B：{guid:B}",
            $"P：{guid:P}",
            $"X：{guid:X}");
    }

    private static CryptoResult RandomPasswordValue(CryptoOptions options)
    {
        var length = 16;
        if (!options.Parameter.IsNullOrEmpty() && (!Int32.TryParse(options.Parameter.Trim(), out length) || length < 4 || length > 128))
            throw new FormatException("密码长度应为 4~128 的整数。");

        // 排除 0/O、1/l/I 等易混淆字符
        const String chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%^&*-_=+";
        var list = new List<String>();
        for (var i = 0; i < 5; i++) list.Add(RandomNumberGenerator.GetString(chars, length));

        return String.Join(NewLine, list);
    }

    private static CryptoResult MachineInfoValue()
    {
        var mi = MachineInfo.Current;
        if (mi != null)
        {
            try { mi.Refresh(); } catch { }
        }

        var sb = new StringBuilder();
        sb.AppendLine($"机器名称：{Environment.MachineName}");
        sb.AppendLine($"当前用户：{Environment.UserName}");
        sb.AppendLine($"操作系统：{RuntimeInformation.OSDescription}");
        if (mi != null)
        {
            if (!mi.OSName.IsNullOrEmpty()) sb.AppendLine($"系统名称：{mi.OSName}");
            if (!mi.OSVersion.IsNullOrEmpty()) sb.AppendLine($"系统版本：{mi.OSVersion}");
            if (!mi.Processor.IsNullOrEmpty()) sb.AppendLine($"处理器：{mi.Processor}");
            if (!mi.Vendor.IsNullOrEmpty() || !mi.Product.IsNullOrEmpty()) sb.AppendLine($"设备型号：{mi.Vendor} {mi.Product}".TrimEnd());
            if (mi.Memory > 0) sb.AppendLine($"内存：{FormatSize(mi.Memory)}（可用 {FormatSize(mi.AvailableMemory)}）");
        }
        sb.AppendLine($"系统架构：{RuntimeInformation.OSArchitecture}");
        sb.AppendLine($"进程架构：{RuntimeInformation.ProcessArchitecture}");
        sb.AppendLine($"处理器数：{Environment.ProcessorCount}");
        sb.AppendLine($"运行环境：{RuntimeInformation.FrameworkDescription}");
        sb.AppendLine($"应用版本：{typeof(CryptoService).Assembly.GetName().Version}");
        sb.AppendLine($"启动时长：{FormatSpan(TimeSpan.FromMilliseconds(Environment.TickCount64))}");
        sb.AppendLine($"当前目录：{Environment.CurrentDirectory}");

        return sb.ToString().TrimEnd();
    }

    private static String FormatSize(UInt64 bytes) => bytes >= 1024UL * 1024 * 1024
        ? $"{bytes / 1024.0 / 1024 / 1024:F1} GB"
        : $"{bytes / 1024.0 / 1024:F0} MB";

    private static String FormatSpan(TimeSpan span)
    {
        if (span.TotalSeconds < 1) return "刚刚";
        if (span.TotalDays >= 1) return $"{(Int32)span.TotalDays} 天 {span.Hours} 小时";
        if (span.TotalHours >= 1) return $"{(Int32)span.TotalHours} 小时 {span.Minutes} 分";
        if (span.TotalMinutes >= 1) return $"{(Int32)span.TotalMinutes} 分 {span.Seconds} 秒";

        return $"{span.TotalSeconds:F0} 秒";
    }
    #endregion

    #region 辅助
    private static CryptoResult FormatBytes(Byte[] data, CryptoOptions options)
    {
        var list = new List<String>();
        var outputs = new List<CryptoOutput>();
        if (options.TextOutput)
        {
            var text = Encoding.UTF8.GetString(data);
            list.Add(text);
            outputs.Add(new CryptoOutput { Label = "字符串", Value = text, Format = CryptoInputFormat.Text });
        }
        if (options.HexOutput)
        {
            var hex = Convert.ToHexString(data);
            var lower = hex.ToLowerInvariant();
            var dashed = BitConverter.ToString(data);
            var spaced = dashed.Replace('-', ' ');
            list.Add(hex);
            list.Add(lower);
            list.Add(dashed);
            list.Add(spaced);
            outputs.Add(new CryptoOutput
            {
                Label = "HEX",
                Value = hex,
                Format = CryptoInputFormat.Hex,
                Variants =
                [
                    new() { Label = "大写", Value = hex },
                    new() { Label = "小写", Value = lower },
                    new() { Label = "短横线", Value = dashed },
                    new() { Label = "空格", Value = spaced },
                ],
            });
        }
        if (options.Base64Output)
        {
            var base64 = Convert.ToBase64String(data);
            var url = ToBase64Url(data);
            list.Add(base64);
            if (url != base64) list.Add(url);
            outputs.Add(new CryptoOutput
            {
                Label = "Base64",
                Value = base64,
                Format = CryptoInputFormat.Base64,
                Variants =
                [
                    new() { Label = "标准", Value = base64 },
                    new() { Label = "URL 安全", Value = url },
                ],
            });
        }

        return new CryptoResult { Text = String.Join(NewLine, list), Outputs = outputs };
    }

    /// <summary>把文本按指定格式解析为字节</summary>
    /// <param name="text">输入文本</param>
    /// <param name="format">输入格式</param>
    /// <returns>字节数组</returns>
    public static Byte[] ParseInput(String text, CryptoInputFormat format) => GetInputBytes(text ?? "", format);

    private static Byte[] GetInputBytes(String input, CryptoInputFormat format) => format switch
    {
        CryptoInputFormat.Hex => FromHex(input),
        CryptoInputFormat.Base64 => FromBase64(input),
        _ => Encoding.UTF8.GetBytes(input),
    };

    private static Byte[] FromHex(String text)
    {
        var value = text.Trim();
        if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) value = value[2..];

        value = value.Replace(" ", "").Replace("-", "").Replace("\r", "").Replace("\n", "");
        if (value.Length == 0) return [];
        if (value.Length % 2 != 0) throw new FormatException("十六进制长度必须为偶数。");

        try
        {
            return Convert.FromHexString(value);
        }
        catch (FormatException)
        {
            throw new FormatException("包含非法的十六进制字符。");
        }
    }

    private static Byte[] FromBase64(String text)
    {
        var value = text.Trim().Replace(" ", "").Replace("\r", "").Replace("\n", "");
        if (value.Length == 0) return [];

        value = value.Replace('-', '+').Replace('_', '/');
        value = (value.Length % 4) switch
        {
            2 => value + "==",
            3 => value + "=",
            _ => value,
        };

        try
        {
            return Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            throw new FormatException("包含非法的 Base64 字符。");
        }
    }
    #endregion
}
