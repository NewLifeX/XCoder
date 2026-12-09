using System;
using Avalonia.Controls;
using NewLife.XCoder.Services;

namespace NewLife.XCoder.Shell;

/// <summary>工具分类</summary>
/// <param name="Key">分类标识</param>
/// <param name="Title">分类名称（英文原文，词表键）</param>
/// <param name="Icon">图标字形</param>
public sealed record ToolCategory(String Key, String Title, String Icon)
{
    /// <summary>当前语言下的分类名称</summary>
    public String DisplayTitle => LocalizationService.T(Title);
}

/// <summary>工具描述：工作台卡片与命令面板的唯一数据来源</summary>
/// <param name="Key">唯一标识</param>
/// <param name="Title">工具名称</param>
/// <param name="Description">一句话说明</param>
/// <param name="Category">所属分类</param>
/// <param name="Icon">图标字形</param>
/// <param name="ViewType">工具窗口类型，仅供诊断与测试；为空表示尚未迁移</param>
/// <param name="Keywords">搜索关键字</param>
/// <param name="ViewFactory">视图工厂；不依赖反射构造，AOT/裁剪下不会因构造器被裁掉而失效</param>
public sealed record ToolDescriptor(
    String Key,
    String Title,
    String Description,
    String Category,
    String Icon,
    Type? ViewType = null,
    String[]? Keywords = null,
    Func<Control>? ViewFactory = null)
{
    /// <summary>当前语言下的工具名称</summary>
    public String DisplayTitle => LocalizationService.T(Title);

    /// <summary>当前语言下的一句话说明</summary>
    public String DisplayDescription => LocalizationService.T(Description);

    /// <summary>创建新视图实例</summary>
    /// <returns>新实例；尚未迁移时返回 null</returns>
    public Control? CreateView() => ViewFactory?.Invoke();
}

/// <summary>已打开的工具实例；标签与浮动窗口共享同一实例</summary>
public sealed class ToolSession
{
    /// <summary>实例化</summary>
    public ToolSession(ToolDescriptor descriptor, Avalonia.Controls.Control view, Avalonia.Controls.Window? source)
    {
        Descriptor = descriptor;
        View = view;
        SourceWindow = source;
    }

    /// <summary>工具描述</summary>
    public ToolDescriptor Descriptor { get; }

    /// <summary>工具内容视图</summary>
    public Avalonia.Controls.Control View { get; }

    /// <summary>来源窗口；仅用于维持其生命周期，不显示</summary>
    public Avalonia.Controls.Window? SourceWindow { get; }

    /// <summary>浮动窗口宿主；为空表示在标签中</summary>
    public Avalonia.Controls.Window? FloatingWindow { get; set; }
}
