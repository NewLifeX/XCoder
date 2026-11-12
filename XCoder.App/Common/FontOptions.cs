using System.Collections.Generic;
using Avalonia.Media;

namespace NewLife.XCoder;

/// <summary>字体回退配置</summary>
/// <remarks>
/// 设计稿优先使用 Cascadia Code / JetBrains Mono，但不同系统不一定安装；
/// 统一声明等宽回退链，并在字体管理器层面把缺失的 Consolas 映射到该链，
/// 避免 Linux/macOS 退化为比例字体。
/// </remarks>
public static class FontOptions
{
    /// <summary>等宽字体回退链</summary>
    public const String MonoFallback = "Cascadia Code, JetBrains Mono, Consolas, SF Mono, Menlo, DejaVu Sans Mono, Noto Sans Mono, Noto Sans Mono CJK SC, Microsoft YaHei UI, PingFang SC";

    /// <summary>创建字体管理器选项</summary>
    /// <returns>字体管理器选项</returns>
    public static FontManagerOptions Create() => new()
    {
        FontFamilyMappings = new Dictionary<String, FontFamily>
        {
            ["Consolas"] = new(MonoFallback),
        },
    };

    /// <summary>按界面语言选择 UI 字体回退链</summary>
    /// <param name="language">语言代码，如 zh-CN / zh-TW / ja-JP</param>
    /// <returns>以 Inter 为拉丁字体、按语言选择 CJK 字体的回退链</returns>
    public static String GetUiFontFamily(String language) => language switch
    {
        "zh-TW" => "Inter, Microsoft JhengHei UI, Microsoft JhengHei, PingFang TC, Noto Sans CJK TC, Noto Sans TC",
        "zh-CN" => "Inter, Microsoft YaHei UI, Microsoft YaHei, PingFang SC, Noto Sans CJK SC, Noto Sans SC",
        "ja-JP" => "Inter, Yu Gothic UI, Yu Gothic, Hiragino Sans, Noto Sans CJK JP, Noto Sans JP",
        "ko-KR" => "Inter, Malgun Gothic, Apple SD Gothic Neo, Noto Sans CJK KR, Noto Sans KR",
        "ar-SA" => "Inter, Segoe UI, Tahoma, Noto Sans Arabic",
        _ => "Inter, Segoe UI",
    };

    /// <summary>按界面语言选择等宽字体回退链</summary>
    /// <param name="language">语言代码，如 zh-CN / zh-TW / ja-JP</param>
    /// <returns>等宽字体链；CJK 回退字体与界面语言一致</returns>
    public static String GetMonoFallback(String language) => language switch
    {
        "zh-TW" => "Cascadia Code, JetBrains Mono, Consolas, SF Mono, Menlo, DejaVu Sans Mono, Noto Sans Mono, Noto Sans Mono CJK TC, Microsoft JhengHei UI, PingFang TC",
        "ja-JP" => "Cascadia Code, JetBrains Mono, Consolas, SF Mono, Menlo, DejaVu Sans Mono, Noto Sans Mono, Noto Sans Mono CJK JP, Yu Gothic UI, Hiragino Sans",
        "ko-KR" => "Cascadia Code, JetBrains Mono, Consolas, SF Mono, Menlo, DejaVu Sans Mono, Noto Sans Mono, Noto Sans Mono CJK KR, Malgun Gothic, Apple SD Gothic Neo",
        _ => MonoFallback,
    };
}
