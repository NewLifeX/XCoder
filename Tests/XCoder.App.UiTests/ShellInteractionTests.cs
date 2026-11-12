using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using NewLife.XCoder.Services;
using NewLife.XCoder.Shell;
using Xunit;

namespace XCoder.App.UiTests;

/// <summary>外壳交互：标签工作区与状态栏（APP-3 / APP-7）</summary>
/// <remarks>
/// 在无头会话里真正 Show 窗口并调用打开工具，验证：
/// 打开工具后工作区切换到标签视图、标签出现、内容宿主被填充、状态栏文本随之变化。
/// </remarks>
public class ShellInteractionTests
{
    private static Task RunOnUi(Func<Task> action) => UiSession.Run(action);

    [Fact]
    [DisplayName("打开工具后出现标签、内容被填充、状态栏显示工具名")]
    public async Task OpenTool_ShowsTabAndStatus()
    {
        await RunOnUi(async () =>
        {
            var window = new ShellWindow();
            window.Show();

            try
            {
                // 初始在工作台视图
                var home = window.FindControl<ScrollViewer>("HomeScroll");
                var workspace = window.FindControl<Grid>("WorkspacePanel");
                var tabs = window.FindControl<StackPanel>("TabsPanel");
                var content = window.FindControl<ContentControl>("ToolContent");
                var statusName = window.FindControl<TextBlock>("StatusName");
                var statusText = window.FindControl<TextBlock>("StatusText");

                Assert.NotNull(home);
                Assert.NotNull(workspace);
                Assert.NotNull(tabs);
                Assert.NotNull(content);
                Assert.NotNull(statusName);
                Assert.NotNull(statusText);

                Assert.True(home!.IsVisible);
                Assert.False(workspace!.IsVisible);
                Assert.Empty(tabs!.Children);

                window.OpenToolByKey("sql");
                await Task.Delay(100);

                // 打开后：工作区可见、工作台隐藏、出现一个标签、内容宿主有内容
                Assert.True(workspace.IsVisible);
                Assert.False(home.IsVisible);
                Assert.NotEmpty(tabs.Children);
                Assert.NotNull(content!.Content);
                Assert.Equal(ToolRegistry.Find("sql")!.DisplayTitle, statusName!.Text);
                Assert.Equal(LocalizationService.T("Opened · Session kept"), statusText!.Text);

                // 再打开一个工具：标签累加，状态栏切换到新工具
                window.OpenToolByKey("md5");
                await Task.Delay(100);

                Assert.Equal(2, tabs.Children.Count);
                Assert.Equal(ToolRegistry.Find("md5")!.DisplayTitle, statusName.Text);

                // 重复打开同一工具不新增标签
                window.OpenToolByKey("md5");
                await Task.Delay(100);

                Assert.Equal(2, tabs.Children.Count);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    [DisplayName("打开未知工具键不抛异常也不改状态")]
    public async Task OpenTool_UnknownKey_Noop()
    {
        await RunOnUi(async () =>
        {
            var window = new ShellWindow();
            window.Show();

            try
            {
                var before = window.FindControl<TextBlock>("StatusName")?.Text;

                window.OpenToolByKey("no-such-tool");

                Assert.Equal(before, window.FindControl<TextBlock>("StatusName")?.Text);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    [DisplayName("首页搜索框能筛出工具卡片")]
    public async Task Search_FiltersCards()
    {
        await RunOnUi(async () =>
        {
            var window = new ShellWindow();
            window.Show();

            try
            {
                var search = window.FindControl<TextBox>("SearchBox");
                var home = window.FindControl<StackPanel>("HomePanel");

                Assert.NotNull(search);
                Assert.NotNull(home);

                search!.Text = "modbus";
                await Task.Delay(200);

                // 搜索结果区应出现（至少有一个区块）
                Assert.NotEmpty(home!.Children);

                search.Text = "";
                await Task.Delay(200);

                Assert.NotEmpty(home.Children);
            }
            finally
            {
                window.Close();
            }
        });
    }
}
