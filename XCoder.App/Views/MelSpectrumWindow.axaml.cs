using Avalonia.Controls;
using NewLife.XCoder.ViewModels;

namespace NewLife.XCoder.Views;

/// <summary>音频梅尔频谱窗口</summary>
public partial class MelSpectrumWindow : Window
{
    /// <summary>实例化音频梅尔频谱窗口</summary>
    public MelSpectrumWindow()
    {
        InitializeComponent();
        DataContext = new MelSpectrumViewModel();
    }
}
