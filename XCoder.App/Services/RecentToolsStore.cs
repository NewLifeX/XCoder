using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NewLife;
using NewLife.Log;

namespace NewLife.XCoder.Services;

/// <summary>最近使用工具：记录最近打开的工具键，首页据此给出快捷入口</summary>
/// <remarks>
/// 一行一个工具键，最近的排在最前；同一个工具重复打开时只保留一条并提到最前。
/// 记录数量有上限，避免首页越滚越长。
/// </remarks>
public static class RecentToolsStore
{
    /// <summary>最近使用文件路径（测试可注入临时路径）</summary>
    public static String FilePath { get; set; } = Path.Combine(AppPaths.ConfigDirectory, "recent.tools");

    /// <summary>最多保留条数</summary>
    public const Int32 MaxCount = 8;

    /// <summary>读取最近使用列表</summary>
    /// <returns>工具键清单，最近在前</returns>
    public static IReadOnlyList<String> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return [];

            return Parse(File.ReadAllText(FilePath));
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
            return [];
        }
    }

    /// <summary>记录一次使用</summary>
    /// <param name="key">工具键</param>
    /// <returns>更新后的列表</returns>
    public static IReadOnlyList<String> Push(String key)
    {
        if (key.IsNullOrEmpty()) return Load();

        var list = new List<String> { key!.Trim() };
        foreach (var item in Load())
        {
            if (String.Equals(item, key.Trim(), StringComparison.Ordinal)) continue;
            if (list.Count >= MaxCount) break;

            list.Add(item);
        }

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

    /// <summary>清空记录</summary>
    public static void Clear()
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

    /// <summary>解析文本为工具键清单（去空行、去重、限长）</summary>
    /// <param name="text">文件内容</param>
    /// <returns>工具键清单</returns>
    public static IReadOnlyList<String> Parse(String? text)
    {
        var list = new List<String>();
        if (text.IsNullOrWhiteSpace()) return list;

        var seen = new HashSet<String>(StringComparer.Ordinal);
        foreach (var raw in text!.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
            if (!seen.Add(line)) continue;

            list.Add(line);
            if (list.Count >= MaxCount) break;
        }

        return list;
    }
}
