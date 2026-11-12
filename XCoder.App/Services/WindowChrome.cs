using System;
using System.Collections.Specialized;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;

namespace NewLife.XCoder.Services;

/// <summary>窗口外观：让系统标题栏跟随应用主题</summary>
/// <remarks>
/// Windows 的原生标题栏默认跟随系统设置，应用切到深色主题后仍会留下一条白色标题栏，
/// 在整片深色界面里非常扎眼。这里通过 DWM 的沉浸式深色模式属性把标题栏与边框一起染深，
/// 主题切换时实时更新。macOS/Linux 的原生标题栏本就跟随系统主题，无需额外处理。
/// </remarks>
public static class WindowChrome
{
    // Windows 10 20H1 及以后用 20，更早版本用 19
    private const Int32 DwmUseImmersiveDarkMode = 20;
    private const Int32 DwmUseImmersiveDarkModeOld = 19;

    /// <summary>标题栏是否应使用深色</summary>
    /// <param name="variant">窗口实际生效的主题</param>
    /// <returns>深色主题返回 true</returns>
    public static Boolean IsDarkTitleBar(ThemeVariant? variant) => variant == ThemeVariant.Dark;

    /// <summary>接管桌面生命周期内的全部窗口，后续新建的窗口自动纳入</summary>
    /// <param name="lifetime">桌面生命周期</param>
    public static void Attach(IClassicDesktopStyleApplicationLifetime lifetime)
    {
        if (!OperatingSystem.IsWindows()) return;

        foreach (var window in lifetime.Windows) Attach(window);

        if (lifetime.Windows is INotifyCollectionChanged notify) notify.CollectionChanged += OnWindowsChanged;
    }

    /// <summary>让窗口标题栏跟随应用主题，并在主题切换时自动更新</summary>
    /// <param name="window">窗口</param>
    public static void Attach(Window window)
    {
        if (!OperatingSystem.IsWindows()) return;

        // 句柄要到窗口显示时才可用，因此首次应用放在 Opened，之后跟随主题变化
        window.Opened += (s, e) => Update(window);
        window.ActualThemeVariantChanged += (s, e) => Update(window);
        Update(window);
    }

    private static void OnWindowsChanged(Object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems == null) return;

        foreach (var item in e.NewItems)
        {
            if (item is Window window) Attach(window);
        }
    }

    private static void Update(Window window)
    {
        var handle = window.TryGetPlatformHandle()?.Handle;
        if (handle == null || handle.Value == IntPtr.Zero) return;

        ApplyTitleBar(handle.Value, IsDarkTitleBar(window.ActualThemeVariant));
    }

    /// <summary>把窗口标题栏与边框染成深色或浅色</summary>
    /// <param name="handle">窗口句柄</param>
    /// <param name="dark">是否深色</param>
    /// <returns>系统是否接受；非 Windows 或句柄无效时返回 false</returns>
    public static Boolean ApplyTitleBar(IntPtr handle, Boolean dark)
    {
        if (!OperatingSystem.IsWindows() || handle == IntPtr.Zero) return false;

        var value = dark ? 1 : 0;
        if (DwmSetWindowAttribute(handle, DwmUseImmersiveDarkMode, ref value, sizeof(Int32)) == 0) return true;

        // 早期 Windows 10 的属性编号是 19
        return DwmSetWindowAttribute(handle, DwmUseImmersiveDarkModeOld, ref value, sizeof(Int32)) == 0;
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern Int32 DwmSetWindowAttribute(IntPtr hwnd, Int32 attribute, ref Int32 value, Int32 size);
}
