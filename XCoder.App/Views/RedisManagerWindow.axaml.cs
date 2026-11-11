using Avalonia.Controls;
using Avalonia.Input;
using NewLife.XCoder.Models;
using NewLife.XCoder.ViewModels;

namespace NewLife.XCoder.Views;

/// <summary>Redis 管理器窗口</summary>
public partial class RedisManagerWindow : Window
{
    /// <summary>实例化 Redis 管理器窗口</summary>
    public RedisManagerWindow()
    {
        InitializeComponent();
        DataContext = new RedisManagerViewModel();
    }

    /// <summary>双击节点：服务器展开数据库、数据库搜索 Key、Key 加载值</summary>
    /// <param name="sender">事件源</param>
    /// <param name="e">事件参数</param>
    private void OnTreeDoubleTapped(Object? sender, TappedEventArgs e)
    {
        if (DataContext is not RedisManagerViewModel vm) return;
        if (Tree.SelectedItem is not RedisTreeNode node) return;

        vm.HandleNodeDoubleClick(node);
    }
}
