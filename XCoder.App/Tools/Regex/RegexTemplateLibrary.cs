using System;
using System.Collections.Generic;
using System.IO;

namespace NewLife.XCoder.Tools.Regex;

/// <summary>模板节点：分类目录或模板文件</summary>
public sealed class RegexTemplateNode
{
    /// <summary>显示名称（目录名或去掉扩展名的文件名）</summary>
    public String Name { get; init; } = "";

    /// <summary>模板文件路径；分类目录为空</summary>
    public String? FilePath { get; init; }

    /// <summary>分类路径，如“平衡组”，根层为空</summary>
    public String Category { get; init; } = "";

    /// <summary>子节点；文件节点为空</summary>
    public IReadOnlyList<RegexTemplateNode> Children { get; init; } = [];

    /// <summary>是否模板文件</summary>
    public Boolean IsFile => FilePath != null;

    /// <summary>分类加名称的完整路径，如“平衡组/完整示例”</summary>
    public String FullName => String.IsNullOrEmpty(Category) ? Name : Category + "/" + Name;
}

/// <summary>正则模板库：扫描模板目录并插入到编辑框</summary>
/// <remarks>
/// 模板放在程序目录 <c>Assets/Regex/Pattern</c>（正则）与 <c>Assets/Regex/Sample</c>（测试内容），
/// 子目录即右键菜单分组，用户可以直接增删 txt 文件定制自己的模板。
/// </remarks>
public static class RegexTemplateLibrary
{
    /// <summary>模板根目录；测试可改写</summary>
    public static String RootDirectory { get; set; } = Path.Combine(AppContext.BaseDirectory, "Assets", "Regex");

    /// <summary>正则模板目录</summary>
    public static String PatternDirectory => Path.Combine(RootDirectory, "Pattern");

    /// <summary>测试内容目录</summary>
    public static String SampleDirectory => Path.Combine(RootDirectory, "Sample");

    /// <summary>加载模板树：目录在前、文件在后，同类按名称排序</summary>
    /// <param name="directory">模板根目录</param>
    /// <returns>模板节点；目录不存在或无法访问时返回空列表</returns>
    public static IReadOnlyList<RegexTemplateNode> Load(String directory)
    {
        try
        {
            return LoadDirectory(directory, "");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static List<RegexTemplateNode> LoadDirectory(String directory, String category)
    {
        var list = new List<RegexTemplateNode>();
        if (!Directory.Exists(directory)) return list;

        var dirs = Directory.GetDirectories(directory);
        Array.Sort(dirs, StringComparer.Ordinal);
        foreach (var dir in dirs)
        {
            var name = Path.GetFileName(dir);
            var sub = String.IsNullOrEmpty(category) ? name : category + "/" + name;
            var children = LoadDirectory(dir, sub);
            if (children.Count > 0) list.Add(new RegexTemplateNode { Name = name, Category = category, Children = children });
        }

        var files = Directory.GetFiles(directory, "*.txt");
        Array.Sort(files, StringComparer.Ordinal);
        foreach (var file in files)
        {
            list.Add(new RegexTemplateNode { Name = Path.GetFileNameWithoutExtension(file), FilePath = file, Category = category });
        }

        return list;
    }

    /// <summary>读取模板内容</summary>
    /// <param name="node">模板文件节点</param>
    /// <returns>模板文本</returns>
    public static String Read(RegexTemplateNode node)
    {
        if (node?.FilePath == null) throw new ArgumentException("模板节点不是文件", nameof(node));

        return File.ReadAllText(node.FilePath);
    }

    /// <summary>把模板插入到选区位置（无选区时插入到光标处）</summary>
    /// <param name="text">原始文本</param>
    /// <param name="selectionStart">选区起点</param>
    /// <param name="selectionEnd">选区终点</param>
    /// <param name="content">模板内容</param>
    /// <returns>替换后的文本与插入结束后的光标位置</returns>
    public static (String Text, Int32 Caret) Insert(String? text, Int32 selectionStart, Int32 selectionEnd, String content)
    {
        text ??= "";
        content ??= "";

        var start = Math.Clamp(Math.Min(selectionStart, selectionEnd), 0, text.Length);
        var end = Math.Clamp(Math.Max(selectionStart, selectionEnd), start, text.Length);
        var result = text.Remove(start, end - start).Insert(start, content);

        return (result, start + content.Length);
    }

    /// <summary>判断模板是否依赖忽略空白模式（带 # 注释的模板必须开启）</summary>
    /// <param name="pattern">正则表达式文本</param>
    /// <returns>含独立注释行或行尾注释时返回 true</returns>
    public static Boolean NeedsIgnorePatternWhitespace(String pattern)
    {
        if (String.IsNullOrEmpty(pattern)) return false;

        foreach (var line in pattern.Split('\n'))
        {
            var text = line.Trim();
            if (text.Length == 0) continue;
            if (text[0] == '#') return true;
            if (text.IndexOf(" #", StringComparison.Ordinal) >= 0 || text.IndexOf("\t#", StringComparison.Ordinal) >= 0) return true;
        }

        return false;
    }
}
