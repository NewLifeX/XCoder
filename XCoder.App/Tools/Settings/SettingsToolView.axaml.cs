using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using NewLife;
using NewLife.XCoder.Services;

namespace NewLife.XCoder.Tools.Settings;

/// <summary>设置中心：主题、语言、目录、在线更新与外壳行为</summary>
public partial class SettingsToolView : UserControl
{
    private UpdateManifest? _update;
    private Boolean _loadingShell;
    private String _downloadedPath = "";

    /// <summary>实例化</summary>
    public SettingsToolView()
    {
        InitializeComponent();

        ThemeAutoButton.Click += (_, _) => SwitchTheme("auto");
        ThemeLightButton.Click += (_, _) => SwitchTheme("light");
        ThemeDarkButton.Click += (_, _) => SwitchTheme("dark");
        OpenConfigButton.Click += (_, _) => OpenPath(AppPaths.ConfigDirectory);
        OpenLogButton.Click += (_, _) => OpenPath(AppPaths.LogDirectory);
        OpenCacheButton.Click += (_, _) => OpenPath(AppPaths.CacheDirectory);
        RefreshCredentialButton.Click += (_, _) => RefreshCredentials();
        ClearCredentialButton.Click += (_, _) =>
        {
            CredentialStore.Instance.Clear();
            RefreshCredentials();
        };
        SaveQuickButton.Click += (_, _) => SaveQuickTools();
        ResetQuickButton.Click += (_, _) =>
        {
            QuickToolsStore.Reset();
            RefreshQuickTools();
            QuickText.Text = "已恢复默认";
        };
        CheckUpdateButton.Click += (_, _) => _ = CheckUpdateAsync();
        OpenDownloadButton.Click += (_, _) => OpenDownload();
        DownloadButton.Click += (_, _) => _ = DownloadAsync();
        RunInstallerButton.Click += (_, _) => RunInstaller();

        var codes = LocalizationService.Languages;
        var names = new List<String>(codes.Count);
        foreach (var code in codes) names.Add($"{LocalizationService.Name(code)}（{code}）");

        LanguageBox.ItemsSource = names;
        var index = -1;
        for (var i = 0; i < codes.Count; i++)
        {
            if (codes[i] == LocalizationService.Language) { index = i; break; }
        }
        if (index >= 0) LanguageBox.SelectedIndex = index;
        LanguageBox.SelectionChanged += (_, _) =>
        {
            var selected = LanguageBox.SelectedIndex;
            if (selected < 0 || selected >= codes.Count) return;

            var lang = codes[selected];
            if (lang != LocalizationService.Language)
            {
                LocalizationService.Apply(lang);
                RefreshTexts();
            }
        };

        RefreshTexts();
        RefreshCredentials();
        RefreshQuickTools();
        RefreshShellPreference();

        CloseToTrayBox.IsCheckedChanged += SaveShellPreference;
        FloatOnTopBox.IsCheckedChanged += SaveShellPreference;
        HotkeyBox.LostFocus += SaveHotkey;
        HotkeyBox.KeyDown += (s, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter) SaveHotkey(s, e);
        };
        PathText.Text = $"配置：{AppPaths.ConfigDirectory}{Environment.NewLine}日志：{AppPaths.LogDirectory}{Environment.NewLine}缓存：{AppPaths.CacheDirectory}";

        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "-";
        VersionText.Text = $"{LocalizationService.T("version")}：{version} · {RuntimeInformation.OSDescription}";
    }

    private void RefreshCredentials()
    {
        var keys = CredentialStore.Instance.Keys;
        CredentialText.Text = keys.Count == 0
            ? "暂无凭据"
            : $"{keys.Count} 项：{String.Join("、", keys)}";
    }

    private void RefreshShellPreference()
    {
        _loadingShell = true;
        try
        {
            var preference = ShellPreferenceStore.Load();
            CloseToTrayBox.IsChecked = preference.CloseToTray;
            FloatOnTopBox.IsChecked = preference.FloatOnTop;
            HotkeyBox.Text = preference.Hotkey;
            ShellHintText.Text = preference.CloseToTray
                ? "当前：关闭后仍在托盘运行，从托盘菜单退出"
                : "当前：关闭即退出程序";
        }
        finally
        {
            _loadingShell = false;
        }
    }

    private void SaveShellPreference(Object? sender, RoutedEventArgs e)
    {
        if (_loadingShell) return;

        SaveCurrentShellPreference();
        RefreshShellPreference();
    }

    private void SaveCurrentShellPreference()
    {
        var hotkey = HotkeyBox.Text?.Trim() ?? "";

        // 热键文本非法时不落盘，保留旧值并提示，避免下次启动静默失效
        if (!hotkey.IsNullOrEmpty())
        {
            try
            {
                GlobalHotkeyService.Parse(hotkey);
            }
            catch (ArgumentException ex)
            {
                ShellHintText.Text = $"热键格式无效：{ex.Message}";
                return;
            }
        }

        ShellPreferenceStore.Save(new ShellPreference(CloseToTrayBox.IsChecked == true, FloatOnTopBox.IsChecked == true, hotkey));
    }

    private void SaveHotkey(Object? sender, RoutedEventArgs e)
    {
        if (_loadingShell) return;

        SaveCurrentShellPreference();
        ShellHintText.Text = "热键已保存，重启应用后生效";
    }

    private void RefreshQuickTools()
    {
        var keys = QuickToolsStore.Load();
        QuickBox.Text = String.Join(',', keys);
        QuickText.Text = $"当前 {keys.Count} 个";
    }

    private void SaveQuickTools()
    {
        var input = QuickBox.Text;
        var keys = String.IsNullOrWhiteSpace(input) ? [] : QuickToolsStore.Split(input);
        if (keys.Count == 0)
        {
            QuickToolsStore.Reset();
            RefreshQuickTools();
            QuickText.Text = "已恢复默认";
            return;
        }

        var saved = QuickToolsStore.Save(keys);

        // 先刷新列表再写提示，否则"已保存"会被 Refresh 的"当前 N 个"覆盖
        RefreshQuickTools();
        QuickText.Text = $"已保存 {saved.Count} 个";
    }

    private void SwitchTheme(String mode)
    {
        ThemeService.Apply(mode);
        RefreshTexts();
    }

    private async Task CheckUpdateAsync()
    {
        CheckUpdateButton.IsEnabled = false;
        UpdateText.Text = "正在检查…";
        OpenDownloadButton.IsVisible = false;
        UpdateNoteText.IsVisible = false;

        try
        {
            var manifest = await UpdateChecker.FetchAsync();
            _update = manifest;

            if (manifest == null)
            {
                UpdateText.Text = "检查失败（网络不可用或清单不可达），不影响继续使用";
                return;
            }

            var current = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "";
            if (!UpdateChecker.IsNewer(current, manifest.Version))
            {
                UpdateText.Text = $"已是最新版本（{current}）";
                return;
            }

            UpdateText.Text = $"发现新版本 {manifest.Version}";
            if (!manifest.Notes.IsNullOrEmpty())
            {
                UpdateNoteText.Text = manifest.Notes;
                UpdateNoteText.IsVisible = true;
            }
            if (!manifest.Url.IsNullOrEmpty()) OpenDownloadButton.IsVisible = true;
            DownloadButton.IsVisible = !manifest.Url.IsNullOrEmpty();
        }
        finally
        {
            CheckUpdateButton.IsEnabled = true;
        }
    }

    private async Task DownloadAsync()
    {
        var url = _update?.Url;
        if (url.IsNullOrEmpty())
        {
            UpdateText.Text = "当前没有可下载的更新包";
            return;
        }

        DownloadButton.IsEnabled = false;
        RunInstallerButton.IsVisible = false;
        UpdateText.Text = "正在下载安装包…";
        try
        {
            var path = await UpdateChecker.DownloadAsync(url!);
            _downloadedPath = path;
            UpdateText.Text = "已下载：" + path;

            // 只有 exe / msi 才提供直接运行入口，压缩包仍走「打开目录」
            RunInstallerButton.IsVisible = UpdateChecker.IsInstallerFile(path);
            OpenPath(Path.GetDirectoryName(path) ?? AppPaths.CacheDirectory);
        }
        catch (Exception ex)
        {
            UpdateText.Text = "下载失败：" + ex.Message + "（可点「打开下载页」手动下载）";
        }
        finally
        {
            DownloadButton.IsEnabled = true;
        }
    }

    private void RunInstaller()
    {
        var path = _downloadedPath;
        if (path.IsNullOrEmpty() || !UpdateChecker.IsInstallerFile(path))
        {
            UpdateText.Text = "安装包不存在，请重新下载";
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(path!) { UseShellExecute = true });
            UpdateText.Text = "已启动安装包，请按提示完成安装";
        }
        catch (Exception ex)
        {
            UpdateText.Text = "启动安装包失败：" + ex.Message + "（可到下载目录手动运行）";
        }
    }

    private void OpenDownload()
    {
        var url = _update?.Url;
        if (url.IsNullOrEmpty()) return;

        try
        {
            Process.Start(new ProcessStartInfo(url!) { UseShellExecute = true });
        }
        catch (Exception)
        {
            // 打不开浏览器不影响界面
        }
    }

    private void RefreshTexts()
    {
        ThemeText.Text = ThemeService.Label;
        LanguageText.Text = LocalizationService.LanguageName;

        switch (ThemeService.Mode)
        {
            case "light": ThemeLightButton.Classes.Set("primary", true); ThemeAutoButton.Classes.Set("primary", false); ThemeDarkButton.Classes.Set("primary", false); break;
            case "dark": ThemeDarkButton.Classes.Set("primary", true); ThemeAutoButton.Classes.Set("primary", false); ThemeLightButton.Classes.Set("primary", false); break;
            default: ThemeAutoButton.Classes.Set("primary", true); ThemeLightButton.Classes.Set("primary", false); ThemeDarkButton.Classes.Set("primary", false); break;
        }
    }

    private void OpenPath(String path)
    {
        try
        {
            if (AppPaths.IsWindows) Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
            else if (AppPaths.IsMacOS) Process.Start(new ProcessStartInfo("open", $"\"{path}\"") { UseShellExecute = true });
            else Process.Start(new ProcessStartInfo("xdg-open", $"\"{path}\"") { UseShellExecute = true });
        }
        catch (Exception)
        {
            // 打不开目录不影响功能，界面上依然能看到路径
        }
    }
}
