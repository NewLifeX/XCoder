using System;
using Avalonia.Controls;

namespace NewLife.XCoder.Shell;

/// <summary>浮动工具窗口：承载与标签相同的工具实例</summary>
public partial class FloatingToolWindow : Window
{
    private readonly Action? _onReturn;

    /// <summary>实例化（供 XAML 设计器使用）</summary>
    public FloatingToolWindow() => InitializeComponent();

    /// <summary>按工具创建浮动窗口</summary>
    /// <param name="tool">工具描述</param>
    /// <param name="view">工具内容视图</param>
    /// <param name="onReturn">移回标签时的回调</param>
    public FloatingToolWindow(ToolDescriptor tool, Control view, Action onReturn) : this()
    {
        _onReturn = onReturn;
        Title = tool.Title + " · 浮动窗口";
        TitleText.Text = tool.Icon + "  " + tool.Title;
        Host.Content = view;

        PinBox.IsCheckedChanged += (_, _) => Topmost = PinBox.IsChecked == true;
        ReturnButton.Click += (_, _) =>
        {
            Host.Content = null;
            _onReturn?.Invoke();
            Close();
        };
    }

    /// <summary>工具内容宿主</summary>
    public ContentControl HostControl => Host;
}
