using Avalonia.Controls;
using NewLife.XCoder.ViewModels;

namespace NewLife.XCoder.Views;

/// <summary>MQTT 客户端窗口</summary>
public partial class MqttWindow : Window
{
    /// <summary>实例化 MQTT 客户端窗口</summary>
    public MqttWindow()
    {
        InitializeComponent();

        DataContext = new MqttViewModel();
    }
}
