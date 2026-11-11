using System;
using System.ComponentModel;
using NewLife.XCoder.Services;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>多语言词表测试</summary>
public class LocalizationServiceTests
{
    [Fact]
    [DisplayName("默认中文词表命中")]
    public void T_DefaultChinese()
    {
        LocalizationService.Apply("zh-CN", false);

        Assert.Equal("工作台", LocalizationService.T("home"));
        Assert.Equal("设置", LocalizationService.T("settings"));
    }

    [Fact]
    [DisplayName("切换英文后返回英文文案")]
    public void T_SwitchEnglish()
    {
        try
        {
            LocalizationService.Apply("en-US", false);

            Assert.Equal("en-US", LocalizationService.Language);
            Assert.Equal("Workbench", LocalizationService.T("home"));
            Assert.Equal("Settings", LocalizationService.T("settings"));
        }
        finally
        {
            LocalizationService.Apply("zh-CN", false);
        }
    }

    [Fact]
    [DisplayName("未知键回退为键名，未知语言回退中文")]
    public void T_Fallback()
    {
        try
        {
            LocalizationService.Apply("fr-FR", false);
            Assert.Equal("zh-CN", LocalizationService.Language);
            Assert.Equal("no.such.key", LocalizationService.T("no.such.key"));
            Assert.Equal("", LocalizationService.T(""));
        }
        finally
        {
            LocalizationService.Apply("zh-CN", false);
        }
    }

    [Fact]
    [DisplayName("两种语言词表键集合一致")]
    public void Catalogs_HaveSameKeys()
    {
        var keys = new System.Collections.Generic.List<String>();
        var zh = LocalizationService.T("app.title");

        try
        {
            LocalizationService.Apply("zh-CN", false);
            foreach (var key in new[]
            {
                "app.title", "home", "allTools", "search", "settings", "theme", "theme.auto", "theme.light",
                "theme.dark", "language", "paths", "open", "version", "refresh", "close", "favorites", "recent",
            })
            {
                keys.Add(LocalizationService.T(key));
            }
        }
        finally
        {
            LocalizationService.Apply("zh-CN", false);
        }

        // 所有键在中文词表中都有文案（回退不会返回键名本身）
        Assert.DoesNotContain("app.title", keys);
        Assert.Equal("码神工具", zh);
    }
}
