using Avalonia.Controls;
using NewLife.XCoder.ViewModels;

namespace NewLife.XCoder.Views;

/// <summary>GPS 辅助工具窗口</summary>
public partial class GpsWindow : Window
{
    /// <summary>实例化 GPS 辅助工具窗口</summary>
    public GpsWindow()
    {
        InitializeComponent();
        DataContext = new GpsViewModel();
    }
}
