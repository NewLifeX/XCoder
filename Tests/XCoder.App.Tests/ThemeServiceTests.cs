using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia.Styling;
using NewLife.XCoder.Services;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>主题服务：偏好读写与三态切换</summary>
public class ThemeServiceTests : IDisposable
{
    private readonly String _dir;
    private readonly String _old;
    private readonly String _oldMode;
    private readonly String _oldLanguage;

    public ThemeServiceTests()
    {
        _old = ThemeService.FilePath;
        _oldMode = ThemeService.Mode;
        _oldLanguage = LocalizationService.Preference;
        LocalizationService.Apply("zh-CN", false);

        _dir = Path.Combine(Path.GetTempPath(), "xcoder-theme-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        ThemeService.FilePath = Path.Combine(_dir, "ui.theme");
    }

    public void Dispose()
    {
        ThemeService.FilePath = _old;
        ThemeService.Apply(_oldMode, false);
        LocalizationService.Apply(_oldLanguage, false);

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
    [DisplayName("没有偏好文件时回落到跟随系统")]
    public void Initialize_NoFile_Auto()
    {
        ThemeService.Apply("dark", false);
        ThemeService.Initialize();

        Assert.Equal("auto", ThemeService.Mode);
        Assert.Equal("跟随系统", ThemeService.Label);
    }

    [Fact]
    [DisplayName("启动时读取已保存的偏好")]
    public void Initialize_ReadsSavedMode()
    {
        File.WriteAllText(ThemeService.FilePath, "dark");

        ThemeService.Initialize();

        Assert.Equal("dark", ThemeService.Mode);
        Assert.Equal("深色", ThemeService.Label);
    }

    [Fact]
    [DisplayName("偏好文件内容非法时回落到跟随系统")]
    public void Initialize_InvalidContent_Auto()
    {
        File.WriteAllText(ThemeService.FilePath, "purple");

        ThemeService.Initialize();

        Assert.Equal("auto", ThemeService.Mode);
    }

    [Fact]
    [DisplayName("三种模式循环切换并写入偏好文件")]
    public void Cycle_OrderAndPersist()
    {
        ThemeService.Apply("auto", false);

        ThemeService.Cycle();
        Assert.Equal("light", ThemeService.Mode);

        ThemeService.Cycle();
        Assert.Equal("dark", ThemeService.Mode);

        ThemeService.Cycle();
        Assert.Equal("auto", ThemeService.Mode);

        Assert.Equal("auto", File.ReadAllText(ThemeService.FilePath).Trim());
    }

    [Fact]
    [DisplayName("非法模式名被规范为跟随系统")]
    public void Apply_InvalidMode_FallsBack()
    {
        ThemeService.Apply("rainbow", false);

        Assert.Equal("auto", ThemeService.Mode);
    }

    [Fact]
    [DisplayName("模式变化会通知订阅者")]
    public void Apply_RaisesChanged()
    {
        String? received = null;
        void Handler(String mode) => received = mode;

        ThemeService.Changed += Handler;
        try
        {
            ThemeService.Apply("light", false);
        }
        finally
        {
            ThemeService.Changed -= Handler;
        }

        Assert.Equal("light", received);
    }

    [Fact]
    [DisplayName("偏好目录不存在时自动创建")]
    public void Apply_CreatesDirectory()
    {
        ThemeService.FilePath = Path.Combine(_dir, "nested", "deep", "ui.theme");

        ThemeService.Apply("dark");

        Assert.True(File.Exists(ThemeService.FilePath));
    }

    [Fact]
    [DisplayName("标题栏深色只在深色主题下生效")]
    public void WindowChrome_DarkTitleBar_FollowsTheme()
    {
        Assert.True(WindowChrome.IsDarkTitleBar(ThemeVariant.Dark));
        Assert.False(WindowChrome.IsDarkTitleBar(ThemeVariant.Light));

        // 主题未知时保持系统默认，不强行染深
        Assert.False(WindowChrome.IsDarkTitleBar(null));
    }

    [Fact]
    [DisplayName("系统接受标题栏深色属性")]
    public void WindowChrome_ApplyTitleBar_Accepted()
    {
        // 非 Windows 平台没有沉浸式深色属性，跳过
        if (!OperatingSystem.IsWindows()) return;

        var handle = Win32.CreateWindowEx(0, "STATIC", "xcoder-titlebar-test", 0x00CF0000, 0, 0, 200, 100, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        Assert.NotEqual(IntPtr.Zero, handle);
        try
        {
            Assert.True(WindowChrome.ApplyTitleBar(handle, true));
            Assert.True(WindowChrome.ApplyTitleBar(handle, false));
        }
        finally
        {
            Win32.DestroyWindow(handle);
        }
    }

    private static class Win32
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateWindowEx(Int32 exStyle, String className, String windowName, Int32 style,
            Int32 x, Int32 y, Int32 width, Int32 height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern Boolean DestroyWindow(IntPtr hwnd);
    }
}
