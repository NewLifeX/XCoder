using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using NewLife.Log;
using NewLife.XCoder.Services;
using NewLife.XCoder.Shell;

namespace NewLife.XCoder;

/// <summary>码神工具应用宿主</summary>
public partial class App : Application
{
    /// <summary>是否正在退出。托盘常驻模式下关闭窗口只隐藏，只有退出才真正结束进程</summary>
    public static Boolean IsExiting { get; private set; }

    private GlobalHotkeyService? _hotkey;

    /// <summary>加载应用级样式与主题资源</summary>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>创建统一工作台外壳</summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            AppPaths.EnsureCreated();
            ThemeService.Initialize();
            LocalizationService.Initialize();
            SystemAppearance.Initialize();

            desktop.MainWindow = new ShellWindow();
            desktop.ShutdownMode = Avalonia.Controls.ShutdownMode.OnExplicitShutdown;

            // 系统标题栏跟随应用主题，深色主题下不再残留白色标题栏
            WindowChrome.Attach(desktop);

            LocalizeTray();
            LocalizationService.Changed += _ => LocalizeTray();

            // 重复启动时把已有窗口拎到最前
            if (Program.Single != null) Program.Single.ActivateRequested += () => Dispatcher.UIThread.Post(ShowMainWindow);

            StartGlobalHotkey();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>按外壳偏好注册全局唤醒热键；失败只记日志，不影响使用</summary>
    private void StartGlobalHotkey()
    {
        var gesture = ShellPreferenceStore.Load().Hotkey;
        if (gesture.IsNullOrWhiteSpace()) return;

        try
        {
            _hotkey = new GlobalHotkeyService();
            if (_hotkey.Register(gesture, () => Dispatcher.UIThread.Post(ShowMainWindow)))
                XTrace.WriteLine($"全局热键已注册：{gesture}");
            else
            {
                XTrace.WriteLine($"全局热键注册失败（可能被其他程序占用）：{gesture}");
                _hotkey.Dispose();
                _hotkey = null;
            }
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
            _hotkey.TryDispose();
            _hotkey = null;
        }
    }

    /// <summary>请求退出应用</summary>
    public static void RequestExit()
    {
        IsExiting = true;
        if (Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) desktop.Shutdown();
    }

    /// <summary>显示并激活主窗口</summary>
    public static void ShowMainWindow()
    {
        if (Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return;

        var window = desktop.MainWindow;
        if (window == null) return;

        window.Show();
        if (window.WindowState == Avalonia.Controls.WindowState.Minimized) window.WindowState = Avalonia.Controls.WindowState.Normal;
        window.Activate();
    }

    private void LocalizeTray()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Post(LocalizeTray);
            return;
        }

        var icons = TrayIcon.GetIcons(this);
        if (icons == null || icons.Count == 0) return;

        var icon = icons[0];
        icon.ToolTipText = LocalizationService.T("XCoder");
        // 菜单顺序与 App.axaml 保持一致：显示主窗口 / 设置中心 / 分隔线 / 退出
        if (icon.Menu?.Items is not { Count: >= 4 } items) return;

        if (items[0] is NativeMenuItem show) show.Header = LocalizationService.T("Show main window");
        if (items[1] is NativeMenuItem settings) settings.Header = LocalizationService.T("Settings");
        if (items[3] is NativeMenuItem exit) exit.Header = LocalizationService.T("Exit");
    }

    private void OnTrayClicked(Object? sender, EventArgs e) => Dispatcher.UIThread.Post(ShowMainWindow);

    private void OnTrayShow(Object? sender, EventArgs e) => Dispatcher.UIThread.Post(ShowMainWindow);

    private void OnTraySettings(Object? sender, EventArgs e) => Dispatcher.UIThread.Post(() =>
    {
        ShowMainWindow();
        if (Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow is ShellWindow shell) shell.OpenToolByKey("settings");
    });

    private void OnTrayExit(Object? sender, EventArgs e) => Dispatcher.UIThread.Post(RequestExit);
}
