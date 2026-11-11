using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NewLife;
using NewLife.Log;

namespace NewLife.XCoder.Services;

/// <summary>首页快捷入口：记住用户挑的工具，最多 8 个</summary>
/// <remarks>
/// 文件一行一个工具键；读不到或为空时回落到内置默认组合，保证首页永远有内容。
/// 与「最近使用」互补：快捷入口是用户固定的，最近使用是自动滚动的。
/// </remarks>
public static class QuickToolsStore
{
    /// <summary>快捷入口文件路径（测试可注入临时路径）</summary>
    public static String FilePath { get; set; } = Path.Combine(AppPaths.ConfigDirectory, "quick.tools");

    /// <summary>最多收藏数量</summary>
    public const Int32 MaxCount = 8;

    /// <summary>默认快捷入口</summary>
    public static IReadOnlyList<String> DefaultKeys { get; } = ["modeling", "network", "mqtt", "sql", "crypto", "redis", "serial", "folder"];

    /// <summary>读取快捷入口键；没有配置时返回默认组合</summary>
    /// <returns>工具键清单</returns>
    public static IReadOnlyList<String> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return DefaultKeys;

            var list = Parse(File.ReadAllText(FilePath));

            return list.Count > 0 ? list : DefaultKeys;
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
            return DefaultKeys;
        }
    }

    /// <summary>保存快捷入口</summary>
    /// <param name="keys">工具键清单</param>
    /// <returns>实际保存的清单（去空、去重、限长）</returns>
    public static IReadOnlyList<String> Save(IEnumerable<String>? keys)
    {
        var list = Normalize(keys);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath) ?? AppPaths.ConfigDirectory);
            File.WriteAllLines(FilePath, list, new UTF8Encoding(false));
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }

        return list;
    }

    /// <summary>恢复默认</summary>
    public static void Reset()
    {
        try
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }
    }

    /// <summary>解析文本为工具键清单（去空行、去注释、去重、限长）</summary>
    /// <param name="text">文件内容</param>
    /// <returns>工具键清单</returns>
    public static IReadOnlyList<String> Parse(String? text)
    {
        var list = new List<String>();
        if (text.IsNullOrWhiteSpace()) return list;

        foreach (var raw in text!.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;

            list.Add(line);
        }

        return Normalize(list);
    }

    /// <summary>把逗号/空格分隔的输入拆成键清单</summary>
    /// <param name="text">如 "sql,can,md5"</param>
    /// <returns>工具键清单</returns>
    public static IReadOnlyList<String> Split(String? text)
        => Normalize((text ?? "").Split([',', '，', ' ', ';', '、'], StringSplitOptions.RemoveEmptyEntries));

    private static List<String> Normalize(IEnumerable<String>? keys)
    {
        var list = new List<String>();
        if (keys == null) return list;

        var seen = new HashSet<String>(StringComparer.Ordinal);
        foreach (var item in keys)
        {
            if (item.IsNullOrWhiteSpace()) continue;

            var key = item.Trim();
            if (!seen.Add(key)) continue;

            list.Add(key);
            if (list.Count >= MaxCount) break;
        }

        return list;
    }
}
