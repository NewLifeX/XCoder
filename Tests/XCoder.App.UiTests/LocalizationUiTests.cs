using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using NewLife.XCoder.Services;
using NewLife.XCoder.Shell;
using NewLife.XCoder.Tools.Platform;
using NewLife.XCoder.Tools.Settings;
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
    [DisplayName("设置页在后台错过语言切换后重新显示会刷新")]
    public async Task SettingsView_RefreshAfterReattach()
    {
        var old = LocalizationService.Preference;
        try
        {
            await UiSession.Run(() =>
            {
                var view = new SettingsToolView();
                var window = new Window { Content = view };
                window.Show();

                LocalizationService.Apply("zh-TW", false);
                var label = view.FindControl<TextBlock>("LanguageText");
                Assert.Equal("繁體中文", label!.Text);

                window.Content = null;
                LocalizationService.Apply("zh-CN", false);
                window.Content = view;

                Assert.Equal("简体中文", label!.Text);
                window.Close();
            });
        }
        finally
        {
            LocalizationService.Apply(old, false);
        }
    }

    [Fact]
    [DisplayName("切换繁体后界面字体切到繁体 CJK 回退链")]
    public async Task UiFont_SwitchesWithLanguage()
    {
        var old = LocalizationService.Preference;
        try
        {
            await UiSession.Run(() =>
            {
                LocalizationService.Apply("zh-CN", false);

                var view = new SettingsToolView();
                var window = new Window { Content = view };
                window.Show();
                var titleFont = view.FindControl<TextBlock>("TitleText")?.FontFamily;
                var quickFont = view.FindControl<TextBox>("QuickBox")?.FontFamily;
                Assert.Contains("Microsoft YaHei UI", titleFont!.FamilyNames);
                Assert.Contains("Cascadia Code", quickFont!.FamilyNames);

                LocalizationService.Apply("zh-TW", false);
                titleFont = view.FindControl<TextBlock>("TitleText")?.FontFamily;
                Assert.Contains("Microsoft JhengHei UI", titleFont!.FamilyNames);
                var font = Avalonia.Application.Current!.Resources["FontUI"] as Avalonia.Media.FontFamily;
                Assert.NotNull(font);
                Assert.Contains("Microsoft JhengHei UI", font!.FamilyNames);

                LocalizationService.Apply("zh-CN", false);
                titleFont = view.FindControl<TextBlock>("TitleText")?.FontFamily;
                Assert.Contains("Microsoft YaHei UI", titleFont!.FamilyNames);
                font = Avalonia.Application.Current!.Resources["FontUI"] as Avalonia.Media.FontFamily;
                Assert.NotNull(font);
                Assert.Contains("Microsoft YaHei UI", font!.FamilyNames);
                window.Close();
            });
        }
        finally
        {
            LocalizationService.Apply(old, false);
        }
    }

    [Fact]
    [DisplayName("语言下拉按当前界面语言显示名称")]
    public async Task LanguageOptions_UseCurrentLanguageNames()
    {
        var old = LocalizationService.Preference;
        try
        {
            await UiSession.Run(() =>
            {
                LocalizationService.Apply("zh-CN", false);

                var view = new SettingsToolView();
                var box = view.FindControl<ComboBox>("LanguageBox");

                Assert.NotNull(box);
                var items = box!.Items.Cast<Object>().Select(e => e?.ToString() ?? "").ToList();
                Assert.DoesNotContain("繁體中文", items);
                Assert.Contains(items, e => e.Contains("zh-TW"));

                LocalizationService.Apply("zh-TW", false);
                view = new SettingsToolView();
                box = view.FindControl<ComboBox>("LanguageBox");
                items = box!.Items.Cast<Object>().Select(e => e?.ToString() ?? "").ToList();
                Assert.DoesNotContain("简体中文", items);
                Assert.Contains(items, e => e.Contains("zh-CN"));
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
