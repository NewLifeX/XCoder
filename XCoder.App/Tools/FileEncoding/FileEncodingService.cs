using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NewLife;

namespace NewLife.XCoder.Tools.FileEncoding;

/// <summary>编码探测结果</summary>
/// <param name="EncodingName">标准化编码名</param>
/// <param name="HasBom">是否带 BOM</param>
/// <param name="Length">文件字节数</param>
/// <param name="Preview">前若干字符预览</param>
public sealed record EncodingDetectResult(String EncodingName, Boolean HasBom, Int64 Length, String Preview);

/// <summary>文件转换结果</summary>
/// <param name="SourceEncoding">源编码</param>
/// <param name="TargetEncoding">目标编码</param>
/// <param name="BackupPath">备份文件路径（未备份为空）</param>
/// <param name="Length">写入字节数</param>
public sealed record FileConvertResult(String SourceEncoding, String TargetEncoding, String? BackupPath, Int64 Length);

/// <summary>文件编码探测与转换：BOM 优先，其次 UTF-8 严格解码、GB18030；转换前自动备份</summary>
public static class FileEncodingService
{
    private static readonly String[] _Names = ["utf-8", "utf-8-bom", "gb18030", "gbk", "big5", "utf-16", "utf-16BE", "utf-32", "iso-8859-1", "ascii"];

    /// <summary>支持的编码名</summary>
    public static IReadOnlyList<String> SupportedEncodings => _Names;

    /// <summary>探测文件编码</summary>
    /// <param name="path">文件路径</param>
    public static EncodingDetectResult Detect(String path)
    {
        if (path.IsNullOrWhiteSpace()) throw new ArgumentException("请提供文件路径", nameof(path));
        if (!File.Exists(path)) throw new FileNotFoundException("文件不存在", path);

        var data = File.ReadAllBytes(path);
        var (name, hasBom) = DetectName(data);
        var text = GetEncoding(name).GetString(data, hasBom ? BomLength(data) : 0, data.Length - (hasBom ? BomLength(data) : 0));

        var preview = text.Length > 400 ? text[..400] + "…" : text;

        return new EncodingDetectResult(name, hasBom, data.Length, preview);
    }

    /// <summary>转换文件编码</summary>
    /// <param name="path">源文件</param>
    /// <param name="targetEncoding">目标编码名</param>
    /// <param name="addBom">UTF-8 是否写入 BOM</param>
    /// <param name="outputPath">输出路径；为空则覆盖源文件并生成 .bak 备份</param>
    public static FileConvertResult Convert(String path, String targetEncoding, Boolean addBom = false, String? outputPath = null)
    {
        if (path.IsNullOrWhiteSpace()) throw new ArgumentException("请提供文件路径", nameof(path));
        if (!File.Exists(path)) throw new FileNotFoundException("文件不存在", path);

        var source = Detect(path);
        var sourceEncoding = GetEncoding(source.EncodingName);
        var data = File.ReadAllBytes(path);
        var skip = source.HasBom ? BomLength(data) : 0;
        var text = sourceEncoding.GetString(data, skip, data.Length - skip);

        var bytes = Encode(text, targetEncoding, addBom);

        String? backup = null;
        var target = outputPath.IsNullOrWhiteSpace() ? path : outputPath!;
        if (String.Equals(Path.GetFullPath(target), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
        {
            backup = path + ".bak";
            File.Copy(path, backup, true);
        }

        File.WriteAllBytes(target, bytes);

        return new FileConvertResult(source.EncodingName, targetEncoding, backup, bytes.Length);
    }

    private static (String Name, Boolean HasBom) DetectName(Byte[] data)
    {
        if (data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF) return ("utf-8-bom", true);
        if (data.Length >= 4 && data[0] == 0xFF && data[1] == 0xFE && data[2] == 0 && data[3] == 0) return ("utf-32", true);
        if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0xFE) return ("utf-16", true);
        if (data.Length >= 2 && data[0] == 0xFE && data[1] == 0xFF) return ("utf-16BE", true);

        if (TryDecode(data, new UTF8Encoding(false, true))) return ("utf-8", false);
        if (TryDecode(data, GetEncoding("gb18030"))) return ("gb18030", false);

        return ("iso-8859-1", false);
    }

    private static Int32 BomLength(Byte[] data)
    {
        if (data.Length >= 4 && data[0] == 0xFF && data[1] == 0xFE && data[2] == 0 && data[3] == 0) return 4;
        if (data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF) return 3;
        if (data.Length >= 2 && ((data[0] == 0xFF && data[1] == 0xFE) || (data[0] == 0xFE && data[1] == 0xFF))) return 2;

        return 0;
    }

    private static Boolean TryDecode(Byte[] data, Encoding encoding)
    {
        try
        {
            encoding.GetString(data);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    private static Encoding GetEncoding(String name) => name switch
    {
        "utf-8" => new UTF8Encoding(false, true),
        "utf-8-bom" => new UTF8Encoding(true),
        "utf-16" => new UnicodeEncoding(false, true, true),
        "utf-16BE" => new UnicodeEncoding(true, true, true),
        "utf-32" => new UTF32Encoding(false, true, true),
        "ascii" => Encoding.ASCII,
        "iso-8859-1" => Encoding.Latin1,
        _ => Encoding.GetEncoding(name),
    };

    private static Byte[] Encode(String text, String targetEncoding, Boolean addBom)
    {
        var name = targetEncoding.IsNullOrWhiteSpace() ? "utf-8" : targetEncoding.Trim().ToLowerInvariant();
        var encoding = GetEncoding(name);
        var body = encoding.GetBytes(text);
        var preamble = name switch
        {
            "utf-8" or "utf-8-bom" when addBom || name == "utf-8-bom" => new Byte[] { 0xEF, 0xBB, 0xBF },
            "utf-16" or "utf-16BE" or "utf-32" => encoding.GetPreamble(),
            _ => Array.Empty<Byte>(),
        };

        if (preamble.Length == 0) return body;

        var result = new Byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);

        return result;
    }
}
