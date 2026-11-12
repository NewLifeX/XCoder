using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Styling;
using NewLife.XCoder.Services;
using Xunit;

namespace XCoder.App.UiTests;

/// <summary>窗口主题跟随：标题栏染色依赖窗口的实际主题与主题切换通知</summary>
/// <remarks>
/// 无头环境没有原生窗口句柄，无法断言标题栏颜色本身；
/// 这里保证 <see cref="WindowChrome"/> 依赖的两个前提成立：实际主题跟随应用设置、切换时会发出通知。
/// </remarks>
public class WindowChromeTests
{
    [Fact]
    [DisplayName("窗口实际主题跟随应用设置并在切换时通知")]
    public Task Window_ThemeFollowsApplication() => UiSession.Run(() =>
    {
        var old = ThemeService.Mode;
        var window = new Window();
        try
        {
            ThemeService.Apply("dark", false);
            Assert.Equal(ThemeVariant.Dark, window.ActualThemeVariant);

            var raised = 0;
            window.ActualThemeVariantChanged += (s, e) => raised++;

            ThemeService.Apply("light", false);
            Assert.Equal(ThemeVariant.Light, window.ActualThemeVariant);
            Assert.Equal(1, raised);
        }
        finally
        {
            window.Close();
            ThemeService.Apply(old, false);
        }

        return Task.CompletedTask;
    });
}
