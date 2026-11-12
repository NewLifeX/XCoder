using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Avalonia.Threading;
using NewLife;
using NewLife.Log;

namespace NewLife.XCoder.Services;

/// <summary>多语言服务：薄封装 NewLife.Core 的本地化机制</summary>
/// <remarks>
/// 英文原文即词表键，译文放在 <c>Locales/*.yml</c>，编译期由 NewLife.Core 源生成器写入程序集；
/// 偏好为 <see cref="Auto"/> 时跟随系统 UI 语言，否则锁定到指定语言。
/// 语言切换会触发 <see cref="Changed"/>，界面通过 <c>{loc:Tr ...}</c> 绑定即时刷新。
/// </remarks>
public static class LocalizationService
{
    /// <summary>跟随系统</summary>
    public const String Auto = "auto";

    /// <summary>语言偏好文件路径（测试可注入临时路径）</summary>
    public static String FilePath { get; set; } = Path.Combine(AppPaths.ConfigDirectory, "ui.lang");

    private static readonly String[] _Languages = ["zh-CN", "zh-TW", "en-US", "ja-JP", "ko-KR", "de-DE", "fr-FR", "es-ES", "pt-BR", "ru-RU", "ar-SA"];

    private static readonly Dictionary<String, LanguageInfo> _infos = Localization.GetLanguages().ToDictionary(e => e.Name, StringComparer.OrdinalIgnoreCase);

    private static String _preference = Auto;

    static LocalizationService() => LocalizationSource.EnsureSubscribed();

    /// <summary>当前偏好：<see cref="Auto"/> 或语言代码</summary>
    public static String Preference => _preference;

    /// <summary>是否跟随系统语言</summary>
    public static Boolean IsAuto => _preference == Auto;

    /// <summary>当前生效语言代码</summary>
    public static String Language => _preference == Auto ? AutoLanguage : _preference;

    /// <summary>当前生效语言的本地名称</summary>
    public static String LanguageName => Name(Language);

    /// <summary>当前偏好的显示名称；跟随系统时附带系统语言</summary>
    public static String PreferenceName => IsAuto ? Format("Follow system ({0})", LanguageName) : Name(_preference);

    /// <summary>可选语言</summary>
    public static IReadOnlyList<String> Languages => _Languages;

    /// <summary>语言切换通知，参数为生效语言代码</summary>
    public static event Action<String>? Changed;

    /// <summary>跟随系统时实际生效的语言代码</summary>
    public static String AutoLanguage => Normalize(Localization.SystemCulture) ?? Normalize(CultureInfo.CurrentUICulture) ?? "en-US";

    /// <summary>语言代码的本地名称</summary>
    /// <param name="code">语言代码，如 zh-CN</param>
    /// <returns>本地名称；未知代码原样返回</returns>
    public static String Name(String code)
    {
        if (code.IsNullOrEmpty()) return "";

        return _infos.TryGetValue(code, out var info) && !info.NativeName.IsNullOrEmpty() ? info.NativeName : code;
    }

    /// <summary>启动时加载语言偏好</summary>
    public static void Initialize()
    {
        LocalizationSource.EnsureSubscribed();

        var preference = Auto;
        try
        {
            if (File.Exists(FilePath))
            {
                var text = File.ReadAllText(FilePath).Trim();
                if (text.Equals(Auto, StringComparison.OrdinalIgnoreCase) || Array.IndexOf(_Languages, text) >= 0) preference = text;
            }
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }

        Apply(preference, false);
    }

    /// <summary>切换语言</summary>
    /// <param name="language">语言代码，或 <see cref="Auto"/> 表示跟随系统</param>
    /// <param name="save">是否保存偏好</param>
    /// <returns>是否切换成功；不支持的语言返回 false</returns>
    public static Boolean Apply(String language, Boolean save = true)
    {
        var preference = language.IsNullOrWhiteSpace() || language.Equals(Auto, StringComparison.OrdinalIgnoreCase) ? Auto : language;

        String effective;
        if (preference == Auto)
        {
            Localization.SetLanguage(null);
            effective = AutoLanguage;
        }
        else
        {
            var code = Localization.NormalizeCulture(preference);
            if (code.IsNullOrEmpty()) return false;

            Localization.SetLanguage(code);
            preference = code;
            effective = code;
        }

        _preference = preference;

        if (save)
        {
            try
            {
                var dir = Path.GetDirectoryName(FilePath);
                if (!dir.IsNullOrEmpty()) Directory.CreateDirectory(dir);
                File.WriteAllText(FilePath, preference);
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
            }
        }

        Changed?.Invoke(effective);
        return true;
    }

    /// <summary>在 UI 线程上切换语言</summary>
    /// <param name="language">语言代码，或 <see cref="Auto"/></param>
    public static void ApplyOnUi(String language)
    {
        var dispatcher = Avalonia.Application.Current?.Dispatcher;
        if (dispatcher != null)
        {
            if (dispatcher.CheckAccess()) Apply(language);
            else dispatcher.Post(() => Apply(language));
            return;
        }

        if (Dispatcher.UIThread.CheckAccess()) Apply(language);
        else Dispatcher.UIThread.Post(() => Apply(language));
    }

    /// <summary>取译文</summary>
    /// <param name="source">英文原文（词表键）</param>
    /// <returns>当前语言译文；缺少译文时返回英文原文</returns>
    public static String T(String source) => source.IsNullOrEmpty() ? "" : L.T(source);

    /// <summary>取译文并格式化</summary>
    /// <param name="source">英文原文（词表键）</param>
    /// <param name="args">格式化参数</param>
    /// <returns>当前语言译文；缺少译文时返回英文原文</returns>
    public static String Format(String source, params Object[] args) => source.IsNullOrEmpty() ? "" : L.T(source, args);

    private static readonly String[] _dynamicPrefixes =
    [
        "连接失败：", "执行失败：", "操作失败：", "读取失败：", "导出失败：", "发送失败：",
        "生成失败：", "打开失败：", "保存失败：", "复制失败：", "加密失败：", "解密失败：",
        "计算失败：", "写入成功：", "已导出：", "错误：", "已选择 ", "密钥对已生成：",
        "生成 RSA 密钥失败：", "端口超出范围：", "异常响应：", "写入成功：地址=",
    ];

    /// <summary>翻译运行期消息（状态、日志）</summary>
    /// <param name="text">中文原文或动态拼接文本</param>
    /// <returns>当前语言译文；未命中时返回原文，长消息按已知前缀翻译</returns>
    /// <remarks>
    /// 动态消息往往由中文模板拼接异常信息，无法逐条登记为词表键；
    /// 这里先做整串匹配，再按常见前缀翻译，保留尾部动态内容。
    /// </remarks>
    public static String Translate(String text)
    {
        if (text.IsNullOrEmpty()) return "";

        var translated = L.T(text);
        if (translated != text) return translated;

        foreach (var prefix in _dynamicPrefixes)
        {
            if (text.Length > prefix.Length && text.StartsWith(prefix, StringComparison.Ordinal))
            {
                var head = L.T(prefix);
                if (head != prefix) return head + text[prefix.Length..];
            }
        }

        return text;
    }

    private static String? Normalize(CultureInfo? culture)
    {
        if (culture == null || culture.Name.IsNullOrEmpty()) return null;

        var code = Localization.NormalizeCulture(culture.Name);
        return code.IsNullOrEmpty() ? null : code;
    }
}
