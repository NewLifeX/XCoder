using System.Text.RegularExpressions;

namespace NewLife.XCoder.Models;

/// <summary>正则分组结果项</summary>
public class RegexGroupItem
{
    /// <summary>序号</summary>
    public Int32 Index { get; set; }

    /// <summary>分组名称</summary>
    public String Name { get; set; } = "";

    /// <summary>值</summary>
    public String Value { get; set; } = "";

    /// <summary>行号；未匹配成功时为 0</summary>
    public Int32 Line { get; set; }

    /// <summary>位置</summary>
    public Int32 Position { get; set; }

    /// <summary>长度</summary>
    public Int32 Length { get; set; }

    /// <summary>是否匹配成功（可选分组未命中时为 false）</summary>
    public Boolean Success { get; set; }

    /// <summary>位置描述</summary>
    public String Location => $"({Position},{Length})";

    /// <summary>单行显示值（转义换行与制表符）</summary>
    public String Display => RegexTextHelper.Escape(Value);

    /// <summary>成功标记</summary>
    public String SuccessText => Success ? "✓" : "—";

    /// <summary>原始 Group 对象</summary>
    public Group? Group { get; set; }
}
