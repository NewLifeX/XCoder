using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using NewLife.XCoder.Services;
using NewLife.XCoder.Shell;

namespace NewLife.XCoder;

/// <summary>码神工具应用宿主</summary>
public partial class App : Application
{
    /// <summary>加载应用级样式与主题资源</summary>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>创建统一工作台外壳</summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            ThemeService.Initialize();
            desktop.MainWindow = new ShellWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
