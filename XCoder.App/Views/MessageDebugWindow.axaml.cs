using Avalonia.Controls;
using NewLife.XCoder.ViewModels;

namespace NewLife.XCoder.Views;

/// <summary>消息调试工具窗口</summary>
public partial class MessageDebugWindow : Window
{
    /// <summary>实例化消息调试工具窗口</summary>
    public MessageDebugWindow()
    {
        InitializeComponent();
        DataContext = new MessageDebugViewModel();
    }
}
