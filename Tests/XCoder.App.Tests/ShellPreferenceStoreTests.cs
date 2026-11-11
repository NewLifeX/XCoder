using System;
using System.ComponentModel;
using System.IO;
using NewLife.XCoder.Services;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>外壳行为偏好读写</summary>
public class ShellPreferenceStoreTests : IDisposable
{
    private readonly String _dir;
    private readonly String _old;

    public ShellPreferenceStoreTests()
    {
        _old = ShellPreferenceStore.FilePath;
        _dir = Path.Combine(Path.GetTempPath(), "xcoder-shell-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        ShellPreferenceStore.FilePath = Path.Combine(_dir, "ui.shell");
    }

    public void Dispose()
    {
        ShellPreferenceStore.FilePath = _old;

        try
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    [Fact]
    [DisplayName("没有偏好文件时用默认值（收进托盘、浮动置顶）")]
    public void Load_NoFile_Default()
    {
        var preference = ShellPreferenceStore.Load();

        Assert.True(preference.CloseToTray);
        Assert.True(preference.FloatOnTop);
    }

    [Fact]
    [DisplayName("保存后能原样读回")]
    public void SaveAndLoad_RoundTrip()
    {
        ShellPreferenceStore.Save(new ShellPreference(false, true));

        var preference = ShellPreferenceStore.Load();

        Assert.False(preference.CloseToTray);
        Assert.True(preference.FloatOnTop);
    }

    [Fact]
    [DisplayName("解析忽略注释、未知键与非法值")]
    public void Parse_Cases()
    {
        var text = """
            # 注释
            closeToTray=0
            floatOnTop=maybe
            unknownKey=1
            badline
            """;

        var preference = ShellPreferenceStore.Parse(text);

        Assert.False(preference.CloseToTray);
        Assert.True(preference.FloatOnTop);   // 非法值保留默认
    }

    [Fact]
    [DisplayName("大小写与 1/0 写法都能识别")]
    public void Parse_AcceptsVariants()
    {
        var preference = ShellPreferenceStore.Parse("CloseToTray=TRUE\nfloatOnTop=1");

        Assert.True(preference.CloseToTray);
        Assert.True(preference.FloatOnTop);
    }

    [Fact]
    [DisplayName("空内容返回默认值")]
    public void Parse_Empty_Default()
    {
        Assert.True(ShellPreferenceStore.Parse(null).CloseToTray);
        Assert.True(ShellPreferenceStore.Parse("   ").FloatOnTop);
    }

    [Fact]
    [DisplayName("目录不存在时自动创建")]
    public void Save_CreatesDirectory()
    {
        ShellPreferenceStore.FilePath = Path.Combine(_dir, "nested", "ui.shell");

        ShellPreferenceStore.Save(new ShellPreference(false, false));

        Assert.True(File.Exists(ShellPreferenceStore.FilePath));
        Assert.False(ShellPreferenceStore.Load().CloseToTray);
    }
}
