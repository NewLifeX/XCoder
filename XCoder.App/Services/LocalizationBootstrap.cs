using System.Runtime.CompilerServices;

namespace NewLife.XCoder.Services;

/// <summary>多语言启动引导：在 Main 之前捕获系统语言</summary>
internal static class LocalizationBootstrap
{
    /// <summary>模块加载时记录进程启动时的系统 UI 语言</summary>
    /// <remarks>
    /// Program.Main 会先加载 NewLife.Setting，NewLife.Core 可能按配置调用 SetDefaultLanguage，
    /// 从而在 Localization.SystemCulture 首次求值前改写当前 UI 语言。
    /// 这里在模块初始化阶段提前捕获，保证“跟随系统”始终回到真正的系统语言。
    /// </remarks>
    [ModuleInitializer]
    internal static void Initialize() => LocalizationService.CaptureSystemLanguage();
}
