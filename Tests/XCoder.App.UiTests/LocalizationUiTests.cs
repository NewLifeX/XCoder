using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using NewLife.XCoder.Services;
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
}
