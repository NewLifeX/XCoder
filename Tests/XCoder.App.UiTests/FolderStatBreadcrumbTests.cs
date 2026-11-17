using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.VisualTree;
using NewLife.XCoder.Tools.Folder;
using Xunit;

namespace XCoder.App.UiTests;

/// <summary>磁盘星图面包屑导航的布局测试</summary>
/// <remarks>
/// 路径较深时面包屑溢出，Fluent 主题默认把横向滚动条覆盖绘制在内容之上，
/// 会把路径文字盖住。这里断言滚动条与内容各占一行，互不重叠。
/// </remarks>
public class FolderStatBreadcrumbTests
{
    private static Task RunOnUi(Action action) => UiSession.Run(action);

    /// <summary>构造一个指定层级深度的视图，跳过卷列表加载，避免被真实磁盘内容覆盖</summary>
    private static FolderStatToolView CreateDeepView(Int32 depth)
    {
        var view = new FolderStatToolView();

        var type = typeof(FolderStatToolView);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

        // 标记已加载，Show 时不再执行 LoadVolumes 覆盖面包屑
        type.GetField("_loaded", flags)!.SetValue(view, true);

        DiskNode? current = null;
        for (var i = 0; i < depth; i++)
        {
            var name = $"VeryLongDirectoryName{i:D2}";
            current = DiskNode.CreateFile(name, $@"C:\{name}", 1024 * 1024, FileCategory.Other, current);
        }
        type.GetField("_current", flags)!.SetValue(view, current);
        type.GetMethod("UpdateChrome", flags)!.Invoke(view, null);

        return view;
    }

    [Fact]
    [DisplayName("面包屑溢出时滚动条独占一行，不覆盖路径文字")]
    public Task Breadcrumb_ScrollBar_DoesNotCoverText() => RunOnUi(() =>
    {
        var view = CreateDeepView(12);
        var window = new Window { Width = 900, Height = 700, Content = view };
        window.Show();
        try
        {
            var scroll = view.FindControl<ScrollViewer>("CrumbScroll");
            Assert.NotNull(scroll);

            var bar = scroll!.GetVisualDescendants().OfType<ScrollBar>()
                .FirstOrDefault(e => e.Orientation == Orientation.Horizontal);
            Assert.NotNull(bar);

            var presenter = scroll.GetVisualDescendants().OfType<ScrollContentPresenter>().FirstOrDefault();
            Assert.NotNull(presenter);

            Assert.True(bar!.IsVisible, "面包屑溢出后应出现横向滚动条");
            Assert.True(presenter!.Bounds.Bottom <= bar.Bounds.Top + 0.5,
                $"滚动条与路径文字重叠：内容底部 {presenter.Bounds.Bottom:F1}，滚动条顶部 {bar.Bounds.Top:F1}");
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    [DisplayName("面包屑不溢出时不显示滚动条")]
    public Task Breadcrumb_ShortPath_NoScrollBar() => RunOnUi(() =>
    {
        var view = CreateDeepView(2);
        var window = new Window { Width = 1400, Height = 700, Content = view };
        window.Show();
        try
        {
            var scroll = view.FindControl<ScrollViewer>("CrumbScroll");
            Assert.NotNull(scroll);

            var bar = scroll!.GetVisualDescendants().OfType<ScrollBar>()
                .FirstOrDefault(e => e.Orientation == Orientation.Horizontal);
            Assert.NotNull(bar);

            Assert.False(bar!.IsVisible, "面包屑未溢出时不应显示横向滚动条");
        }
        finally
        {
            window.Close();
        }
    });
}
