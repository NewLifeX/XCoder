using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace NewLife.XCoder.Tools.Regex;

/// <summary>单条匹配结果</summary>
/// <param name="Index">起始位置</param>
/// <param name="Length">长度</param>
/// <param name="Value">匹配文本</param>
/// <param name="Groups">捕获组（含第 0 组）</param>
public sealed record RegexMatchResult(Int32 Index, Int32 Length, String Value, IReadOnlyList<String> Groups);

/// <summary>正则匹配与替换；非法表达式抛出 ArgumentException</summary>
public static class RegexService
{
    /// <summary>执行匹配</summary>
    /// <param name="input">输入文本</param>
    /// <param name="pattern">表达式</param>
    /// <param name="options">选项</param>
    public static IReadOnlyList<RegexMatchResult> Matches(String input, String pattern, RegexOptions options = RegexOptions.None)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));
        if (pattern == null) throw new ArgumentNullException(nameof(pattern));

        var regex = Create(pattern, options);
        var list = new List<RegexMatchResult>();
        foreach (Match match in regex.Matches(input))
        {
            var groups = new List<String>(match.Groups.Count);
            foreach (Group group in match.Groups) groups.Add(group.Value);
            list.Add(new RegexMatchResult(match.Index, match.Length, match.Value, groups));
        }

        return list;
    }

    /// <summary>执行替换</summary>
    /// <param name="input">输入文本</param>
    /// <param name="pattern">表达式</param>
    /// <param name="replacement">替换内容（支持 $1）</param>
    /// <param name="options">选项</param>
    public static String Replace(String input, String pattern, String replacement, RegexOptions options = RegexOptions.None)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));
        if (pattern == null) throw new ArgumentNullException(nameof(pattern));

        var regex = Create(pattern, options);

        return regex.Replace(input, replacement ?? "");
    }

    /// <summary>创建带 2 秒超时保护的正则对象</summary>
    /// <param name="pattern">表达式</param>
    /// <param name="options">选项</param>
    /// <returns>正则对象</returns>
    /// <exception cref="ArgumentException">表达式非法</exception>
    public static System.Text.RegularExpressions.Regex Create(String pattern, RegexOptions options = RegexOptions.None)
    {
        if (pattern == null) throw new ArgumentNullException(nameof(pattern));

        try
        {
            // 加超时，避免灾难性回溯卡死界面
            return new System.Text.RegularExpressions.Regex(pattern, options, TimeSpan.FromSeconds(2));
        }
        catch (ArgumentException ex)
        {
            throw new ArgumentException("正则表达式无效：" + ex.Message, nameof(pattern), ex);
        }
    }
}
