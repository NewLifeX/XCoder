namespace NewLife.XCoder.Models;

/// <summary>正则结果文本显示辅助</summary>
internal static class RegexTextHelper
{
    /// <summary>转义换行、回车与制表符，避免表格行被撑成多行</summary>
    /// <param name="value">原始文本</param>
    /// <returns>单行显示文本</returns>
    public static String Escape(String value)
    {
        if (String.IsNullOrEmpty(value)) return "";

        return value.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
    }
}
