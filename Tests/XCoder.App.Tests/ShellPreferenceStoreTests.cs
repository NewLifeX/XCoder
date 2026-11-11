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

    [Fact]
    [DisplayName("热键非法时 TrySave 不落盘并返回原因")]
    public void TrySave_InvalidHotkey_Rejects()
    {
        ShellPreferenceStore.Save(new ShellPreference(true, true, "Ctrl+Alt+Shift+X"));

        var ok = ShellPreferenceStore.TrySave(new ShellPreference(false, false), "X", out var error);

        Assert.False(ok);
        Assert.Contains("修饰键", error);

        // 旧值保持不变
        var loaded = ShellPreferenceStore.Load();
        Assert.True(loaded.CloseToTray);
        Assert.Equal("Ctrl+Alt+Shift+X", loaded.Hotkey);
    }

    [Fact]
    [DisplayName("热键合法时 TrySave 落盘，置空则不注册")]
    public void TrySave_ValidHotkey_Saves()
    {
        Assert.True(ShellPreferenceStore.TrySave(new ShellPreference(false, true), "Ctrl+Shift+F9", out var error));
        Assert.Equal("", error);
        Assert.Equal("Ctrl+Shift+F9", ShellPreferenceStore.Load().Hotkey);

        Assert.True(ShellPreferenceStore.TrySave(new ShellPreference(false, true), "  ", out _));
        Assert.Equal("", ShellPreferenceStore.Load().Hotkey);
    }

    [Fact]
    [DisplayName("侧栏折叠偏好默认展开，保存后能原样读回")]
    public void SidebarCollapsed_RoundTrip()
    {
        Assert.False(ShellPreferenceStore.Load().SidebarCollapsed);

        ShellPreferenceStore.Save(ShellPreference.Default with { SidebarCollapsed = true });
        Assert.True(ShellPreferenceStore.Load().SidebarCollapsed);

        ShellPreferenceStore.Save(ShellPreference.Default with { SidebarCollapsed = false });
        Assert.False(ShellPreferenceStore.Load().SidebarCollapsed);
    }

    [Fact]
    [DisplayName("旧版偏好文件缺少侧栏键时按展开处理")]
    public void Parse_MissingSidebar_DefaultsExpanded()
    {
        var preference = ShellPreferenceStore.Parse("closeToTray=false\nfloatOnTop=true\nhotkey=");

        Assert.False(preference.SidebarCollapsed);
    }
}
