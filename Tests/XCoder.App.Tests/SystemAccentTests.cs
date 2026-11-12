using System;
using System.ComponentModel;
using Avalonia.Media;
using NewLife.XCoder.Services;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>系统强调色推导</summary>
public class SystemAccentTests
{
    [Fact]
    [DisplayName("深色主题的悬停色更亮、浅底色更暗")]
    public void BuildAccent_Dark()
    {
        var accent = Color.Parse("#0B72D9");

        var (baseColor, hover, soft) = SystemAppearance.BuildAccent(accent, true);

        Assert.Equal(accent, baseColor);
        Assert.True(Luminance(hover) > Luminance(baseColor));
        Assert.True(Luminance(soft) < 0.25);
    }

    [Fact]
    [DisplayName("浅色主题的悬停色更暗、浅底色接近白")]
    public void BuildAccent_Light()
    {
        var accent = Color.Parse("#0B72D9");

        var (baseColor, hover, soft) = SystemAppearance.BuildAccent(accent, false);

        Assert.Equal(accent, baseColor);
        Assert.True(Luminance(hover) < Luminance(baseColor));
        Assert.True(Luminance(soft) > 0.85);
    }

    [Fact]
    [DisplayName("过亮的强调色在浅色主题自动压暗")]
    public void BuildAccent_DimsBrightAccentOnLight()
    {
        var yellow = Color.Parse("#FFE100");

        var (baseColor, _, _) = SystemAppearance.BuildAccent(yellow, false);

        Assert.True(Luminance(baseColor) <= 0.7);
        Assert.NotEqual(yellow, baseColor);
    }

    [Fact]
    [DisplayName("过暗的强调色在深色主题自动提亮")]
    public void BuildAccent_BrightensDarkAccentOnDark()
    {
        var navy = Color.Parse("#101820");

        var (baseColor, _, _) = SystemAppearance.BuildAccent(navy, true);

        Assert.True(Luminance(baseColor) >= 0.35);
        Assert.NotEqual(navy, baseColor);
    }

    private static Double Luminance(Color color) => (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255;
}
