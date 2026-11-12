using System;
using System.ComponentModel;
using NewLife.XCoder.Services;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>应用标识信息测试</summary>
/// <remarks>界面左下角版本号与左上角名称都来自这里，避免再次写死在界面里而不随发布包变化。</remarks>
public class AppInfoTests
{
    [Fact]
    [DisplayName("显示名称非空，宿主环境下回退到程序集标题")]
    public void DisplayName_NotEmpty()
    {
        Assert.False(String.IsNullOrWhiteSpace(AppInfo.DisplayName));
        Assert.Equal("码神工具", AppInfo.DisplayName);
    }

    [Fact]
    [DisplayName("版本号取信息版本，与程序集主次版本一致")]
    public void Version_FromAssembly()
    {
        var asm = typeof(AppInfo).Assembly.GetName().Version;

        Assert.NotNull(asm);
        Assert.False(String.IsNullOrWhiteSpace(AppInfo.Version));
        Assert.StartsWith($"{asm!.Major}.{asm.Minor}", AppInfo.Version);

        // 信息版本带日期段（8.2.2026.1112），排除退化为 8.2.* 通配程序集版本的情况
        Assert.True(AppInfo.Version.Split('.').Length >= 3);
    }

    [Fact]
    [DisplayName("版本展示文案由本地化前缀与版本号拼成")]
    public void VersionText_ContainsVersion()
    {
        Assert.StartsWith(LocalizationService.T("Version"), AppInfo.VersionText);
        Assert.EndsWith(" " + AppInfo.Version, AppInfo.VersionText);
    }
}
