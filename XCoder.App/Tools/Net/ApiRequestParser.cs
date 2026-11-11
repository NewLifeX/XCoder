using System;
using NewLife;
using NewLife.Serialization;

namespace NewLife.XCoder.Tools.Net;

/// <summary>API 调试的请求参数解析</summary>
/// <remarks>
/// NewLife.Remoting 的 Action 参数既可以是简单字符串，也可以是 JSON 对象。
/// 这里把"用户输入 → 传给 InvokeAsync 的对象"的判定集中起来：
/// 以 <c>{</c> 开头且能解析成 JSON 对象的按结构化参数传，其余（含数组、普通文本）按原始字符串传。
/// 数组不单独处理是因为不同服务端对顶层数组参数的约定不一致，保持原文更可预测。
/// </remarks>
public static class ApiRequestParser
{
    /// <summary>解析请求参数</summary>
    /// <param name="text">用户输入的参数文本</param>
    /// <returns>可直接传给 InvokeAsync 的参数对象</returns>
    public static Object ParseArguments(String? text)
    {
        if (text == null) return "";

        var value = text.Trim();
        if (value.Length == 0) return "";

        // 只对明显的 JSON 对象做结构化，避免把普通字符串误判
        if (value[0] != '{') return text;

        try
        {
            var json = JsonParser.Decode(value);
            if (json != null) return json;
        }
        catch (Exception)
        {
            // 解析失败按原始文本传递，让服务端给出明确的参数错误
        }

        return text;
    }

    /// <summary>判断参数是否被识别为 JSON 对象</summary>
    /// <param name="text">用户输入的参数文本</param>
    /// <returns>是 JSON 对象返回 true</returns>
    public static Boolean LooksLikeJson(String? text)
    {
        if (text.IsNullOrWhiteSpace()) return false;

        var value = text!.Trim();
        if (value.Length == 0 || value[0] != '{') return false;

        try
        {
            return JsonParser.Decode(value) != null;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>校验 Action 名称</summary>
    /// <param name="action">Action 名称，如 Api/Info、User/Login</param>
    /// <returns>错误说明；通过返回 null</returns>
    public static String? ValidateAction(String? action)
    {
        if (action.IsNullOrWhiteSpace()) return "请选择或填写 Action";

        var text = action!.Trim();
        if (text.Length > 256) return "Action 名称过长";
        if (text.Contains(' ')) return "Action 名称不能包含空格";
        if (text.Contains('?')) return "Action 名称不包含查询串，参数请填在参数框";
        if (text.Contains("://")) return "Action 名称只需方法名，不要带协议与主机";

        return null;
    }

    /// <summary>把接收到的结果整理成一行日志文本（过长时截断）</summary>
    /// <param name="result">调用结果</param>
    /// <param name="maxLength">最大长度</param>
    /// <returns>日志文本</returns>
    public static String FormatResult(Object? result, Int32 maxLength = 4000)
    {
        if (result == null) return "< 空结果";

        var text = result as String ?? result.ToJson();

        if (text.Length > maxLength) return "< " + text[..maxLength] + " ...（已截断）";

        return "< " + text;
    }
}
