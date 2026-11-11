using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Threading;
using NewLife;
using NewLife.Log;

namespace NewLife.XCoder.Services;

/// <summary>多语言词表服务</summary>
/// <remarks>
/// 采用内置词表 + 键值查表，界面通过 <see cref="T"/> 取文案；
/// 未命中时回退到简体中文原文，再回退到键本身，避免界面上出现空白。
/// 语言偏好写入配置目录，重启后保持。
/// </remarks>
public static class LocalizationService
{
    private static readonly String _File = Path.Combine(AppPaths.ConfigDirectory, "ui.lang");

    private static readonly Dictionary<String, Dictionary<String, String>> _Maps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["zh-CN"] = new(StringComparer.Ordinal)
        {
            ["app.title"] = "码神工具",
            ["home"] = "工作台",
            ["allTools"] = "全部工具",
            ["search"] = "搜索工具",
            ["settings"] = "设置",
            ["theme"] = "主题",
            ["theme.auto"] = "跟随系统",
            ["theme.light"] = "浅色",
            ["theme.dark"] = "深色",
            ["language"] = "语言",
            ["paths"] = "配置与日志",
            ["open"] = "打开",
            ["version"] = "版本",
            ["refresh"] = "刷新",
            ["close"] = "关闭",
            ["favorites"] = "常用工具",
            ["recent"] = "最近使用",
        },
        ["en-US"] = new(StringComparer.Ordinal)
        {
            ["app.title"] = "XCoder",
            ["home"] = "Workbench",
            ["allTools"] = "All Tools",
            ["search"] = "Search tools",
            ["settings"] = "Settings",
            ["theme"] = "Theme",
            ["theme.auto"] = "Follow system",
            ["theme.light"] = "Light",
            ["theme.dark"] = "Dark",
            ["language"] = "Language",
            ["paths"] = "Config & Logs",
            ["open"] = "Open",
            ["version"] = "Version",
            ["refresh"] = "Refresh",
            ["close"] = "Close",
            ["favorites"] = "Favorites",
            ["recent"] = "Recent",
        },
    };

    /// <summary>当前语言</summary>
    public static String Language { get; private set; } = "zh-CN";

    /// <summary>可选语言</summary>
    public static IReadOnlyList<String> Languages { get; } = ["zh-CN", "en-US"];

    /// <summary>语言切换通知</summary>
    public static event Action<String>? Changed;

    /// <summary>启动时加载语言偏好</summary>
    public static void Initialize()
    {
        var lang = "zh-CN";
        try
        {
            if (File.Exists(_File))
            {
                var text = File.ReadAllText(_File).Trim();
                if (_Maps.ContainsKey(text)) lang = text;
            }
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }

        Language = lang;
    }

    /// <summary>切换语言</summary>
    /// <param name="language">语言代码，如 zh-CN / en-US</param>
    /// <param name="save">是否保存偏好</param>
    public static void Apply(String language, Boolean save = true)
    {
        var lang = _Maps.ContainsKey(language ?? "") ? language! : "zh-CN";

        Language = lang;

        if (save)
        {
            try
            {
                Directory.CreateDirectory(AppPaths.ConfigDirectory);
                File.WriteAllText(_File, lang);
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
            }
        }

        Changed?.Invoke(lang);
    }

    /// <summary>取文案</summary>
    /// <param name="key">词表键</param>
    /// <returns>当前语言文案；缺失时回退简体中文，再回退键名</returns>
    public static String T(String key)
    {
        if (key.IsNullOrEmpty()) return "";

        if (_Maps.TryGetValue(Language, out var map) && map.TryGetValue(key, out var text)) return text;
        if (_Maps["zh-CN"].TryGetValue(key, out var fallback)) return fallback;

        return key;
    }

    /// <summary>在 UI 线程上派发语言切换</summary>
    /// <param name="language">语言代码</param>
    public static void ApplyOnUi(String language)
    {
        if (Dispatcher.UIThread.CheckAccess()) Apply(language);
        else Dispatcher.UIThread.Post(() => Apply(language));
    }
}
