using System.ComponentModel;
using System.Linq;
using Avalonia.Media;
using NewLife.XCoder;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>字体回退链测试</summary>
public class FontOptionsTests
{
    [Fact]
    [DisplayName("等宽字体回退链覆盖跨平台字体与中文回退")]
    public void MonoFallback_ContainsCrossPlatformFamilies()
    {
        var family = new FontFamily(FontOptions.MonoFallback);
        var names = family.FamilyNames.ToArray();

        Assert.Contains("Cascadia Code", names);
        Assert.Contains("JetBrains Mono", names);
        Assert.Contains("Consolas", names);
        Assert.Contains("DejaVu Sans Mono", names);
        Assert.Contains("Microsoft YaHei UI", names);
    }

    [Fact]
    [DisplayName("界面与等宽字体按语言选择 CJK 回退")]
    public void LanguageFonts_UseMatchingCjkFamilies()
    {
        Assert.Contains("Microsoft YaHei UI", new FontFamily(FontOptions.GetUiFontFamily("zh-CN")).FamilyNames);
        Assert.Contains("Microsoft JhengHei UI", new FontFamily(FontOptions.GetUiFontFamily("zh-TW")).FamilyNames);
        Assert.Contains("Yu Gothic UI", new FontFamily(FontOptions.GetUiFontFamily("ja-JP")).FamilyNames);
        Assert.Contains("Malgun Gothic", new FontFamily(FontOptions.GetUiFontFamily("ko-KR")).FamilyNames);

        Assert.Contains("Noto Sans Mono CJK TC", new FontFamily(FontOptions.GetMonoFallback("zh-TW")).FamilyNames);
        Assert.Contains("Malgun Gothic", new FontFamily(FontOptions.GetMonoFallback("ko-KR")).FamilyNames);
    }

    [Fact]
    [DisplayName("字体管理器把缺失的 Consolas 映射到等宽回退链")]
    public void Create_MapsConsolasToMonoFallback()
    {
        var options = FontOptions.Create();

        Assert.NotNull(options.FontFamilyMappings);
        Assert.True(options.FontFamilyMappings.TryGetValue("Consolas", out var family));
        Assert.NotNull(family);
        Assert.Contains("Cascadia Code", family!.FamilyNames);
        Assert.Contains("Noto Sans Mono CJK SC", family.FamilyNames);
    }
}
