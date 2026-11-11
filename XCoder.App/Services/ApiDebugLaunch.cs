using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using NewLife;
using NewLife.XCoder.Shell;
using NewLife.XCoder.ViewModels;

namespace NewLife.XCoder.Services;

/// <summary>API 调试启动请求</summary>
/// <param name="Address">要连接的地址，如 udp://192.168.1.5:5500</param>
/// <param name="ClientMode">是否切换到客户端模式</param>
public sealed record ApiDebugRequest(String Address, Boolean ClientMode);

/// <summary>API 调试工具启动器：把其他工具选中的地址直接带进 API 调试</summary>
/// <remarks>
/// 工具实例由外壳按需创建，创建前先把请求暂存，创建时由 ViewModel 取走；
/// 已经打开过 API 调试时直接改已有实例，避免出现“打开了却还是旧地址”。
/// </remarks>
public static class ApiDebugLaunch
{
    private static WeakReference<ApiDebugViewModel>? _current;

    /// <summary>待应用的请求</summary>
    public static ApiDebugRequest? Pending { get; private set; }

    /// <summary>请求打开 API 调试</summary>
    /// <param name="address">要连接的地址</param>
    /// <param name="clientMode">是否切换到客户端模式</param>
    /// <returns>是否已交给外壳打开工具；没有外壳时返回 false</returns>
    public static Boolean Open(String address, Boolean clientMode = false)
    {
        if (address.IsNullOrEmpty()) return false;
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop || desktop.MainWindow is not ShellWindow shell) return false;

        var request = new ApiDebugRequest(address, clientMode);
        Pending = request;

        shell.OpenToolByKey("api");

        // 工具已经打开过时外壳不会新建 ViewModel，这里直接改已有实例
        if (_current != null && _current.TryGetTarget(out var vm))
        {
            vm.Apply(request);
            Pending = null;
        }

        return true;
    }

    /// <summary>登记当前 API 调试实例，并取走待应用的请求</summary>
    /// <param name="vm">API 调试 ViewModel</param>
    /// <returns>待应用请求；没有时返回 null</returns>
    public static ApiDebugRequest? Attach(ApiDebugViewModel vm)
    {
        _current = new WeakReference<ApiDebugViewModel>(vm);

        var pending = Pending;
        Pending = null;

        return pending;
    }
}
