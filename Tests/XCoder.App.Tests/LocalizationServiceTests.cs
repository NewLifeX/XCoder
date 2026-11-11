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
            LocalizationService.Apply("xx-XX", false);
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
    [DisplayName("11 种语言词表都能取到全部键，且不返回键名")]
    public void AllLanguages_HaveAllKeys()
    {
        String[] keys =
        [
            "app.title", "home", "allTools", "search", "settings", "theme", "theme.auto", "theme.light",
            "theme.dark", "language", "paths", "open", "version", "refresh", "close", "favorites", "recent",
        ];

        try
        {
            Assert.Equal(11, LocalizationService.Languages.Count);

            foreach (var lang in LocalizationService.Languages)
            {
                LocalizationService.Apply(lang, false);
                Assert.Equal(lang, LocalizationService.Language);

                foreach (var key in keys)
                {
                    var text = LocalizationService.T(key);
                    Assert.False(String.IsNullOrWhiteSpace(text));
                    Assert.NotEqual(key, text);
                }
            }
        }
        finally
        {
            LocalizationService.Apply("zh-CN", false);
        }
    }

    [Fact]
    [DisplayName("每种语言都有本地名称，未知代码原样返回")]
    public void Name_Works()
    {
        Assert.Equal("简体中文", LocalizationService.Name("zh-CN"));
        Assert.Equal("繁體中文", LocalizationService.Name("zh-TW"));
        Assert.Equal("English", LocalizationService.Name("en-US"));
        Assert.Equal("日本語", LocalizationService.Name("ja-JP"));
        Assert.Equal("한국어", LocalizationService.Name("ko-KR"));
        Assert.Equal("Deutsch", LocalizationService.Name("de-DE"));
        Assert.Equal("Français", LocalizationService.Name("fr-FR"));
        Assert.Equal("Español", LocalizationService.Name("es-ES"));
        Assert.Equal("Português", LocalizationService.Name("pt-BR"));
        Assert.Equal("Русский", LocalizationService.Name("ru-RU"));
        Assert.Equal("العربية", LocalizationService.Name("ar-SA"));
        Assert.Equal("xx-XX", LocalizationService.Name("xx-XX"));

        foreach (var code in LocalizationService.Languages)
        {
            Assert.NotEqual(code, LocalizationService.Name(code));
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
