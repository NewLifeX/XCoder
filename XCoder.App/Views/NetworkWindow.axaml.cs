using Avalonia.Controls;
using NewLife.XCoder.ViewModels;

namespace NewLife.XCoder.Views;

/// <summary>网络调试工具窗口</summary>
public partial class NetworkWindow : Window
{
    /// <summary>实例化网络调试工具窗口</summary>
    public NetworkWindow()
    {
        InitializeComponent();

        DataContext = new NetworkViewModel();
    }
}
