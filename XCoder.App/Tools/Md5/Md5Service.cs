using System;
using System.Collections.Generic;
using System.Text;
using NewLife.XCoder.Tools.Crypto;

namespace NewLife.XCoder.Tools.Md5;

/// <summary>批量计算结果</summary>
/// <param name="Source">原始文本</param>
/// <param name="Hash32">32 位 MD5</param>
/// <param name="Hash16">16 位 MD5</param>
public sealed record Md5Result(String Source, String Hash32, String Hash16);

/// <summary>MD5 计算：离线只做摘要，反查需借助在线服务</summary>
public static class Md5Service
{
    /// <summary>计算 32 位小写 MD5</summary>
    /// <param name="text">原文</param>
    public static String Compute32(String text) => CryptoService.Run(text ?? "", CryptoOperation.Md5);

    /// <summary>计算 16 位 MD5（32 位中间 16 位）</summary>
    /// <param name="text">原文</param>
    public static String Compute16(String text)
    {
        var hash = Compute32(text);

        return hash.Length >= 24 ? hash.Substring(8, 16) : hash;
    }

    /// <summary>批量计算，每行一条；空行跳过</summary>
    /// <param name="text">多行文本</param>
    public static IReadOnlyList<Md5Result> Batch(String text)
    {
        var list = new List<Md5Result>();
        if (text == null) return list;

        foreach (var line in text.Replace("\r\n", "\n").Split('\n'))
        {
            var item = line.Trim();
            if (item.Length == 0) continue;

            list.Add(new Md5Result(item, Compute32(item), Compute16(item)));
        }

        return list;
    }

    /// <summary>格式化批量结果为制表符分隔的文本</summary>
    /// <param name="list">结果</param>
    public static String Format(IReadOnlyList<Md5Result> list)
    {
        var sb = new StringBuilder();
        foreach (var item in list) sb.AppendLine($"{item.Source}\t{item.Hash32}\t{item.Hash16}");

        return sb.ToString().TrimEnd();
    }
}
