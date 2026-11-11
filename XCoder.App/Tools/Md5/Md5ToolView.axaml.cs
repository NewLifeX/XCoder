using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace NewLife.XCoder.Tools.Md5;

/// <summary>MD5 计算工具</summary>
public partial class Md5ToolView : UserControl
{
    /// <summary>实例化</summary>
    public Md5ToolView()
    {
        InitializeComponent();

        ComputeButton.Click += OnCompute;
        QueryButton.Click += (_, _) => _ = QueryAsync();
        ClearButton.Click += (_, _) =>
        {
            InputBox.Text = "";
            OutputBox.Text = "";
            SetStatus("等待操作", false);
        };
    }

    private void OnCompute(Object? sender, RoutedEventArgs e)
    {
        var list = Md5Service.Batch(InputBox.Text ?? "");
        OutputBox.Text = Md5Service.Format(list);
        SetStatus($"共计算 {list.Count} 条", false);
    }

    private async Task QueryAsync()
    {
        // 单行时用该行的 32 位摘要，多行时用第一行
        var list = Md5Service.Batch(InputBox.Text ?? "");
        if (list.Count == 0)
        {
            SetStatus("请先输入内容", true);
            return;
        }

        var hash = list[0].Hash32;
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        var uri = new Uri("https://www.bing.com/search?q=" + Uri.EscapeDataString(hash + " md5"));
        var ok = await top.Launcher.LaunchUriAsync(uri);
        SetStatus(ok ? "已在浏览器打开反查：" + hash : "无法打开浏览器", !ok);
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = text;
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
