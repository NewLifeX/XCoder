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
        SetStatus("正在反查 " + hash + " …", false);

        var result = await Md5Lookup.LookupAsync(hash);
        if (result.Found)
        {
            SetStatus($"命中（{(result.Source == "local" ? "本地字典" : "在线库")}）：{result.Plain}", false);
            return;
        }

        // 本地与在线都没命中，再给浏览器入口
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        var uri = new Uri("https://www.bing.com/search?q=" + Uri.EscapeDataString(hash + " md5"));
        var ok = await top.Launcher.LaunchUriAsync(uri);
        SetStatus(ok ? "未命中，已在浏览器打开反查：" + hash : "未命中，且无法打开浏览器", true);
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = NewLife.XCoder.Services.LocalizationService.Translate(text);
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
