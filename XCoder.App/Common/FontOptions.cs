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
}
