using Avalonia.Controls;
using NewLife.XCoder.ViewModels;

namespace NewLife.XCoder.Views;

/// <summary>手机备份窗口</summary>
public partial class BackupWindow : Window
{
    /// <summary>实例化手机备份窗口</summary>
    public BackupWindow()
    {
        InitializeComponent();
        DataContext = new BackupViewModel();
    }
}
