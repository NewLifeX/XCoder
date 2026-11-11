using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using NewLife;
using NewLife.XCoder.Services;

namespace NewLife.XCoder.Tools.Settings;

/// <summary>设置中心：主题、语言、目录与外壳行为</summary>
public partial class SettingsToolView : UserControl
{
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

        LanguageBox.ItemsSource = LocalizationService.Languages;
        LanguageBox.SelectedItem = LocalizationService.Language;
        LanguageBox.SelectionChanged += (_, _) =>
        {
            if (LanguageBox.SelectedItem is String lang && lang != LocalizationService.Language)
            {
                LocalizationService.Apply(lang);
                RefreshTexts();
            }
        };

        RefreshTexts();
        PathText.Text = $"配置：{AppPaths.ConfigDirectory}{Environment.NewLine}日志：{AppPaths.LogDirectory}{Environment.NewLine}缓存：{AppPaths.CacheDirectory}";

        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "-";
        VersionText.Text = $"{LocalizationService.T("version")}：{version} · {RuntimeInformation.OSDescription}";
    }

    private void SwitchTheme(String mode)
    {
        ThemeService.Apply(mode);
        RefreshTexts();
    }

    private void RefreshTexts()
    {
        ThemeText.Text = ThemeService.Label;
        LanguageText.Text = LocalizationService.Language == "en-US" ? "English" : "简体中文";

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
