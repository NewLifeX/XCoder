using Avalonia;
using Avalonia.Headless;

namespace XCoder.App.UiTests;

/// <summary>无头 UI 测试的 Avalonia 启动配置</summary>
/// <remarks>
/// 复用应用自身的 <see cref="NewLife.XCoder.App"/>，因此主题、样式、资源字典与真实启动一致；
/// UseHeadlessDrawing 让 Skia 用内存绘制，避免依赖显示器。
/// 测试里通过 <c>HeadlessUnitTestSession.StartNew(typeof(TestAppBuilder))</c> 使用本配置。
/// </remarks>
public static class TestAppBuilder
{
    /// <summary>构建无头应用</summary>
    /// <returns>可用于测试的 AppBuilder</returns>
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<NewLife.XCoder.App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true });
}
