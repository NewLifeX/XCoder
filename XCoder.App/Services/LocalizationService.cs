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
        ["zh-TW"] = new(StringComparer.Ordinal)
        {
            ["app.title"] = "碼神工具",
            ["home"] = "工作台",
            ["allTools"] = "全部工具",
            ["search"] = "搜尋工具",
            ["settings"] = "設定",
            ["theme"] = "主題",
            ["theme.auto"] = "跟隨系統",
            ["theme.light"] = "淺色",
            ["theme.dark"] = "深色",
            ["language"] = "語言",
            ["paths"] = "設定與記錄",
            ["open"] = "開啟",
            ["version"] = "版本",
            ["refresh"] = "重新整理",
            ["close"] = "關閉",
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
        ["ja-JP"] = new(StringComparer.Ordinal)
        {
            ["app.title"] = "XCoder ツール",
            ["home"] = "ワークベンチ",
            ["allTools"] = "すべてのツール",
            ["search"] = "ツール検索",
            ["settings"] = "設定",
            ["theme"] = "テーマ",
            ["theme.auto"] = "システムに従う",
            ["theme.light"] = "ライト",
            ["theme.dark"] = "ダーク",
            ["language"] = "言語",
            ["paths"] = "設定とログ",
            ["open"] = "開く",
            ["version"] = "バージョン",
            ["refresh"] = "更新",
            ["close"] = "閉じる",
            ["favorites"] = "よく使うツール",
            ["recent"] = "最近使用",
        },
        ["ko-KR"] = new(StringComparer.Ordinal)
        {
            ["app.title"] = "XCoder 도구",
            ["home"] = "작업대",
            ["allTools"] = "모든 도구",
            ["search"] = "도구 검색",
            ["settings"] = "설정",
            ["theme"] = "테마",
            ["theme.auto"] = "시스템 따르기",
            ["theme.light"] = "라이트",
            ["theme.dark"] = "다크",
            ["language"] = "언어",
            ["paths"] = "설정 및 로그",
            ["open"] = "열기",
            ["version"] = "버전",
            ["refresh"] = "새로 고침",
            ["close"] = "닫기",
            ["favorites"] = "즐겨찾기",
            ["recent"] = "최근 사용",
        },
        ["de-DE"] = new(StringComparer.Ordinal)
        {
            ["app.title"] = "XCoder",
            ["home"] = "Arbeitsbereich",
            ["allTools"] = "Alle Werkzeuge",
            ["search"] = "Werkzeuge suchen",
            ["settings"] = "Einstellungen",
            ["theme"] = "Design",
            ["theme.auto"] = "Systemeinstellung",
            ["theme.light"] = "Hell",
            ["theme.dark"] = "Dunkel",
            ["language"] = "Sprache",
            ["paths"] = "Konfiguration & Protokolle",
            ["open"] = "Öffnen",
            ["version"] = "Version",
            ["refresh"] = "Aktualisieren",
            ["close"] = "Schließen",
            ["favorites"] = "Favoriten",
            ["recent"] = "Zuletzt verwendet",
        },
        ["fr-FR"] = new(StringComparer.Ordinal)
        {
            ["app.title"] = "XCoder",
            ["home"] = "Espace de travail",
            ["allTools"] = "Tous les outils",
            ["search"] = "Rechercher un outil",
            ["settings"] = "Paramètres",
            ["theme"] = "Thème",
            ["theme.auto"] = "Suivre le système",
            ["theme.light"] = "Clair",
            ["theme.dark"] = "Sombre",
            ["language"] = "Langue",
            ["paths"] = "Configuration et journaux",
            ["open"] = "Ouvrir",
            ["version"] = "Version",
            ["refresh"] = "Actualiser",
            ["close"] = "Fermer",
            ["favorites"] = "Favoris",
            ["recent"] = "Récents",
        },
        ["es-ES"] = new(StringComparer.Ordinal)
        {
            ["app.title"] = "XCoder",
            ["home"] = "Área de trabajo",
            ["allTools"] = "Todas las herramientas",
            ["search"] = "Buscar herramientas",
            ["settings"] = "Ajustes",
            ["theme"] = "Tema",
            ["theme.auto"] = "Seguir el sistema",
            ["theme.light"] = "Claro",
            ["theme.dark"] = "Oscuro",
            ["language"] = "Idioma",
            ["paths"] = "Configuración y registros",
            ["open"] = "Abrir",
            ["version"] = "Versión",
            ["refresh"] = "Actualizar",
            ["close"] = "Cerrar",
            ["favorites"] = "Favoritos",
            ["recent"] = "Recientes",
        },
        ["pt-BR"] = new(StringComparer.Ordinal)
        {
            ["app.title"] = "XCoder",
            ["home"] = "Área de trabalho",
            ["allTools"] = "Todas as ferramentas",
            ["search"] = "Pesquisar ferramentas",
            ["settings"] = "Configurações",
            ["theme"] = "Tema",
            ["theme.auto"] = "Seguir o sistema",
            ["theme.light"] = "Claro",
            ["theme.dark"] = "Escuro",
            ["language"] = "Idioma",
            ["paths"] = "Configuração e logs",
            ["open"] = "Abrir",
            ["version"] = "Versão",
            ["refresh"] = "Atualizar",
            ["close"] = "Fechar",
            ["favorites"] = "Favoritos",
            ["recent"] = "Recentes",
        },
        ["ru-RU"] = new(StringComparer.Ordinal)
        {
            ["app.title"] = "XCoder",
            ["home"] = "Рабочая область",
            ["allTools"] = "Все инструменты",
            ["search"] = "Поиск инструментов",
            ["settings"] = "Настройки",
            ["theme"] = "Тема",
            ["theme.auto"] = "Как в системе",
            ["theme.light"] = "Светлая",
            ["theme.dark"] = "Тёмная",
            ["language"] = "Язык",
            ["paths"] = "Конфигурация и журналы",
            ["open"] = "Открыть",
            ["version"] = "Версия",
            ["refresh"] = "Обновить",
            ["close"] = "Закрыть",
            ["favorites"] = "Избранное",
            ["recent"] = "Недавние",
        },
        ["ar-SA"] = new(StringComparer.Ordinal)
        {
            ["app.title"] = "XCoder",
            ["home"] = "مساحة العمل",
            ["allTools"] = "كل الأدوات",
            ["search"] = "بحث عن الأدوات",
            ["settings"] = "الإعدادات",
            ["theme"] = "المظهر",
            ["theme.auto"] = "متابعة النظام",
            ["theme.light"] = "فاتح",
            ["theme.dark"] = "داكن",
            ["language"] = "اللغة",
            ["paths"] = "الإعدادات والسجلات",
            ["open"] = "فتح",
            ["version"] = "الإصدار",
            ["refresh"] = "تحديث",
            ["close"] = "إغلاق",
            ["favorites"] = "المفضلة",
            ["recent"] = "الأحدث",
        },
    };

    /// <summary>当前语言</summary>
    public static String Language { get; private set; } = "zh-CN";

    /// <summary>可选语言</summary>
    public static IReadOnlyList<String> Languages { get; } = ["zh-CN", "zh-TW", "en-US", "ja-JP", "ko-KR", "de-DE", "fr-FR", "es-ES", "pt-BR", "ru-RU", "ar-SA"];

    /// <summary>语言的本地名称，如 zh-CN → 简体中文</summary>
    /// <param name="code">语言代码</param>
    /// <returns>本地名称；未知代码原样返回</returns>
    public static String Name(String code) => code switch
    {
        "zh-CN" => "简体中文",
        "zh-TW" => "繁體中文",
        "en-US" => "English",
        "ja-JP" => "日本語",
        "ko-KR" => "한국어",
        "de-DE" => "Deutsch",
        "fr-FR" => "Français",
        "es-ES" => "Español",
        "pt-BR" => "Português",
        "ru-RU" => "Русский",
        "ar-SA" => "العربية",
        _ => code ?? "",
    };

    /// <summary>当前语言的本地名称</summary>
    public static String LanguageName => Name(Language);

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
