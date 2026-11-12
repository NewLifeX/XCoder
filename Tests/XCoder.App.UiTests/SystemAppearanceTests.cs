using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using NewLife.XCoder.Services;
using Xunit;

namespace XCoder.App.UiTests;

/// <summary>系统强调色与高对比度覆盖：写入与回落</summary>
public class SystemAppearanceTests
{
    [Fact]
    [DisplayName("强调色覆盖令牌，取消后回落到主题默认色")]
    public Task Accent_OverridesAndFallsBack() => UiSession.Run(() =>
    {
        var app = Application.Current!;
        try
        {
            SystemAppearance.Apply(Values(Color.Parse("#C42B1C")), true);

            var brush = Assert.IsType<SolidColorBrush>(app.Resources["Accent"]);
            Assert.Equal(SystemAppearance.BuildAccent(Color.Parse("#C42B1C"), true).Accent, brush.Color);

            SystemAppearance.Apply(Values(), true);

            Assert.False(app.Resources.ContainsKey("Accent"));
            Assert.True(app.Resources.TryGetResource("Accent", app.ActualThemeVariant, out var fallback));
            Assert.IsType<SolidColorBrush>(fallback);
        }
        finally
        {
            SystemAppearance.Apply(null, app.ActualThemeVariant == ThemeVariant.Dark);
        }

        return Task.CompletedTask;
    });

    [Fact]
    [DisplayName("高对比度启用纯黑底白字，取消后恢复主题底色")]
    public Task HighContrast_OverridesThenRestores() => UiSession.Run(() =>
    {
        var app = Application.Current!;
        var old = ThemeService.Mode;
        try
        {
            ThemeService.Apply("dark", false);

            SystemAppearance.Apply(Values(contrast: ColorContrastPreference.High), true);
            Assert.True(SystemAppearance.HighContrast);
            var page = Assert.IsType<SolidColorBrush>(app.Resources["BgPage"]);
            Assert.Equal(Colors.Black, page.Color);
            var text = Assert.IsType<SolidColorBrush>(app.Resources["TextPrimary"]);
            Assert.Equal(Colors.White, text.Color);

            SystemAppearance.Apply(Values(), true);
            Assert.False(SystemAppearance.HighContrast);
            Assert.False(app.Resources.ContainsKey("BgPage"));
            Assert.True(app.Resources.TryGetResource("BgPage", app.ActualThemeVariant, out var restored));
            Assert.NotEqual(Colors.Black, Assert.IsType<SolidColorBrush>(restored).Color);
        }
        finally
        {
            ThemeService.Apply(old, false);
            SystemAppearance.Apply(null, false);
        }

        return Task.CompletedTask;
    });

    [Fact]
    [DisplayName("高对比度浅色主题使用白底黑字")]
    public Task HighContrast_Light() => UiSession.Run(() =>
    {
        var app = Application.Current!;
        try
        {
            SystemAppearance.Apply(Values(contrast: ColorContrastPreference.High), false);

            var page = Assert.IsType<SolidColorBrush>(app.Resources["BgPage"]);
            Assert.Equal(Colors.White, page.Color);
            var text = Assert.IsType<SolidColorBrush>(app.Resources["TextPrimary"]);
            Assert.Equal(Colors.Black, text.Color);
        }
        finally
        {
            SystemAppearance.Apply(null, false);
        }

        return Task.CompletedTask;
    });

    private static PlatformColorValues Values(Color? accent = null, ColorContrastPreference contrast = ColorContrastPreference.NoPreference) => new()
    {
        AccentColor1 = accent ?? Colors.Transparent,
        ContrastPreference = contrast,
        ThemeVariant = PlatformThemeVariant.Dark,
    };
}



