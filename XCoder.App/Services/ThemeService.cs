using System;
using System.IO;
using Avalonia;
using Avalonia.Styling;
using NewLife;
using NewLife.Log;

namespace NewLife.XCoder.Services;

/// <summary>主题服务：跟随系统 / 浅色 / 深色，偏好写入用户目录</summary>
public static class ThemeService
{
    /// <summary>主题偏好文件路径（测试可注入临时路径）</summary>
    public static String FilePath { get; set; } = AppPaths.UiPreferenceFile;

    /// <summary>当前模式：auto / light / dark</summary>
    public static String Mode { get; private set; } = "auto";

    /// <summary>模式名称</summary>
    public static String Label => Mode switch
    {
        "light" => LocalizationService.T("Light"),
        "dark" => LocalizationService.T("Dark"),
        _ => LocalizationService.T("Follow system"),
    };

    /// <summary>模式变化通知</summary>
    public static event Action<String>? Changed;

    /// <summary>启动时初始化主题</summary>
    public static void Initialize()
    {
        var mode = "auto";
        try
        {
            if (File.Exists(FilePath))
            {
                var text = File.ReadAllText(FilePath).Trim();
                if (text is "auto" or "light" or "dark") mode = text;
            }
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }

        Apply(mode, false);
    }

    /// <summary>按顺序切换：跟随系统 → 浅色 → 深色</summary>
    public static void Cycle()
    {
        var mode = Mode switch
        {
            "auto" => "light",
            "light" => "dark",
            _ => "auto",
        };

        Apply(mode, true);
    }

    /// <summary>应用主题模式</summary>
    /// <param name="mode">auto / light / dark</param>
    /// <param name="save">是否保存到用户偏好</param>
    public static void Apply(String mode, Boolean save = true)
    {
        if (mode is not ("auto" or "light" or "dark")) mode = "auto";

        Mode = mode;
        if (Application.Current != null)
        {
            Application.Current.RequestedThemeVariant = mode switch
            {
                "light" => ThemeVariant.Light,
                "dark" => ThemeVariant.Dark,
                _ => ThemeVariant.Default,
            };
        }

        if (save)
        {
            try
            {
                var dir = Path.GetDirectoryName(FilePath);
                if (!dir.IsNullOrEmpty()) Directory.CreateDirectory(dir);
                File.WriteAllText(FilePath, mode);
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
            }
        }

        Changed?.Invoke(mode);
    }
}
