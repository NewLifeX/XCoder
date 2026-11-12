using Avalonia.Controls;
using NewLife.XCoder.ViewModels;

namespace NewLife.XCoder.Views;

/// <summary>串口调试工具窗口</summary>
public partial class SerialPortWindow : Window
{
    /// <summary>实例化串口调试工具窗口</summary>
    public SerialPortWindow()
    {
        InitializeComponent();

        DataContext = new SerialPortViewModel();
    }
}
