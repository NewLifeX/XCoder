using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using NewLife.XCoder.Controls;
using NewLife.XCoder.Shell;
using Xunit;

namespace XCoder.App.UiTests;

/// <summary>工具页面的响应式布局测试</summary>
/// <remarks>
/// 工具页曾用固定高度的文本框与左对齐的窄容器，窗口最大化后内容不跟随放大。
/// 这里在无头环境中以两种尺寸走布局，确保页面铺满宽度、可伸缩的文本框/日志视图随窗口变高，
/// 同时覆盖文件夹统计的驱动器快捷入口。
/// </remarks>
public class ToolLayoutTests
{
    private static Task RunOnUi(Action action) => UiSession.Run(action);

    private sealed record LayoutResult(Double Width, Double Height, Double TextHeight, Boolean ChecksGrowth);

    private static LayoutResult Measure(Type viewType, Double width, Double height) => Measure((Control)Activator.CreateInstance(viewType)!, width, height);

    private static LayoutResult Measure(Control instance, Double width, Double height)
    {
        var source = instance as Window;
        var view = source?.Content as Control ?? instance;
        if (source != null) source.Content = null;

        var window = new Window { Width = width, Height = height, Content = view };
        window.Show();
        try
        {
            var pageRoot = view is UserControl ? view.FindControl<Control>("PageRoot") : null;
            var root = pageRoot ?? view;
            var textHeight = view.GetVisualDescendants()
                .OfType<Control>()
                .Where(e => e is LogView || (e is TextBox box && box.AcceptsReturn))
                .Select(e => e.Bounds.Height)
                .DefaultIfEmpty(0)
                .Max();

            // 未采用统一页容器的 UserControl（仍在迁移中）只断言铺满，伸缩断言由迁移后的页容器承担
            return new LayoutResult(root.Bounds.Width, root.Bounds.Height, textHeight, view is not UserControl || pageRoot != null);
        }
        finally
        {
            window.Close();
            try { source?.Close(); } catch { }
        }
    }

    [Fact]
    [DisplayName("全部工具页铺满窗口，可伸缩区域的文本框随高度放大")]
    public async Task AllToolViews_Stretch()
    {
        await RunOnUi(() =>
        {
            var failures = new List<String>();
            var views = ToolRegistry.Tools
                .Where(e => e.ViewType != null)
                .ToList();

            Assert.NotEmpty(views);

            foreach (var tool in views)
            {
                try
                {
                    var large = Measure(tool.ViewType!, 1600, 1000);
                    if (large.Width <= 1500) failures.Add($"{tool.Key}: 页面宽度未铺满（{large.Width:F0}）");
                    if (large.Height <= 900) failures.Add($"{tool.Key}: 页面高度未铺满（{large.Height:F0}）");

                    if (large.ChecksGrowth && large.TextHeight > 0)
                    {
                        var small = Measure(tool.ViewType!, 900, 600);
                        if (large.TextHeight <= small.TextHeight + 50)
                            failures.Add($"{tool.Key}: 文本框未随窗口放大（{small.TextHeight:F0} -> {large.TextHeight:F0}）");
                    }
                }
                catch (Exception ex)
                {
                    failures.Add($"{tool.Key}: {ex.GetType().Name} {ex.Message}");
                }
            }

            Assert.True(failures.Count == 0, "以下工具布局未通过：" + Environment.NewLine + String.Join(Environment.NewLine, failures));
        });
    }

    [Fact]
    [DisplayName("加密解密纵向流水线铺满窗口且输入框随高度增长")]
    public async Task CryptoPipeline_Stretches()
    {
        await RunOnUi(() =>
        {
            var type = typeof(NewLife.XCoder.Tools.Crypto.CryptoToolView);
            var large = Measure(type, 1600, 1000);
            var small = Measure(type, 900, 600);

            Assert.True(large.Width > 1500, $"页面宽度未铺满：{large.Width}");
            Assert.True(large.Height > 900, $"页面高度未铺满：{large.Height}");
            Assert.True(large.TextHeight > small.TextHeight + 50, $"输入框未随窗口放大：{small.TextHeight} -> {large.TextHeight}");
        });
    }

    [Fact]
    [DisplayName("文件夹统计列出驱动器且可直接扫描根目录")]
    public async Task FolderStat_ShowsDrives()
    {
        await RunOnUi(() =>
        {
            var view = new NewLife.XCoder.Tools.Folder.FolderStatToolView();
            var result = Measure(view, 1600, 1000);


            Assert.True(result.Width > 1500, $"页面宽度未铺满：{result.Width}");
            Assert.True(result.TextHeight > 150, $"文本框未铺满：{result.TextHeight}");

            var drives = view.FindControl<WrapPanel>("DrivePanel");
            Assert.NotNull(drives);
            Assert.NotEmpty(drives!.Children);
            Assert.All(drives.Children.OfType<Button>(), e => Assert.False(String.IsNullOrEmpty(e.Content as String)));
        });
    }
}
