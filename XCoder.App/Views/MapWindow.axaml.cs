using Avalonia.Controls;
using NewLife.XCoder.ViewModels;

namespace NewLife.XCoder.Views;

/// <summary>地图接口窗口</summary>
public partial class MapWindow : Window
{
    /// <summary>实例化地图接口窗口</summary>
    public MapWindow()
    {
        InitializeComponent();
        DataContext = new MapViewModel();
    }
}
