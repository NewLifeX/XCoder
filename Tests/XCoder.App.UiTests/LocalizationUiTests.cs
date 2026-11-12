using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using NewLife.XCoder.Services;
using NewLife.XCoder.Shell;
using NewLife.XCoder.Tools.Platform;
using NewLife.XCoder.Tools.Symmetric;
using Xunit;

namespace XCoder.App.UiTests;

/// <summary>界面多语言：工具页静态文案随语言切换</summary>
public class LocalizationUiTests
{
    [Fact]
    [DisplayName("切换韩语后工具页静态文案显示韩语")]
    public async Task ToolView_UsesKorean()
    {
        var old = LocalizationService.Preference;
        try
        {
            await UiSession.Run(() =>
            {
                LocalizationService.Apply("ko-KR", false);

                var view = new SymmetricToolView();
                var title = view.FindControl<TextBlock>("TitleText");

                Assert.NotNull(title);
                Assert.Equal("대칭 암호화", title!.Text);
            });
        }
        finally
        {
            LocalizationService.Apply(old, false);
        }
    }

    [Fact]
    [DisplayName("切换韩语后工具卡片说明显示韩语")]
    public async Task ToolCardDescription_UsesKorean()
    {
        var old = LocalizationService.Preference;
        try
        {
            await UiSession.Run(() =>
            {
                LocalizationService.Apply("ko-KR", false);

                var window = new ShellWindow();
                window.Show();
                var texts = window.GetVisualDescendants().OfType<TextBlock>().Select(e => e.Text).ToList();

                Assert.Contains("데이터베이스에 연결하거나 모델을 가져와 엔터티 코드와 DDL 생성", texts);
            });
        }
        finally
        {
            LocalizationService.Apply(old, false);
        }
    }

    [Fact]
    [DisplayName("切换韩语后平台能力清单显示韩语")]
    public async Task PlatformCapabilities_UsesKorean()
    {
        var old = LocalizationService.Preference;
        try
        {
            await UiSession.Run(() =>
            {
                LocalizationService.Apply("ko-KR", false);

                var view = new PlatformToolView();
                var box = view.FindControl<TextBox>("CapabilityBox");

                Assert.NotNull(box);
                Assert.Contains("시리얼 통신", box!.Text);
                Assert.DoesNotContain("串口通信", box.Text);
            });
        }
        finally
        {
            LocalizationService.Apply(old, false);
        }
    }
}
