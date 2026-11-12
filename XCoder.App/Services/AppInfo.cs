using System;
using System.Reflection;
using NewLife.Common;
using NewLife.Reflection;

namespace NewLife.XCoder.Services;

/// <summary>应用标识信息：显示名称与版本号</summary>
/// <remarks>
/// 显示名称取自系统配置 <see cref="SysConfig"/>，首次运行按程序集 AssemblyTitle 初始化，
/// 之后可由应用目录下的 Config/Sys.config 或启动参数 -Name 覆盖，界面不再写死名称。
/// 版本号取本程序集的信息版本（csproj 的 Version，形如 8.2.2026.1112），比程序集版本更贴近发布号。
/// </remarks>
public static class AppInfo
{
    #region 属性
    /// <summary>显示名称</summary>
    public static String DisplayName => ResolveDisplayName();

    /// <summary>版本号</summary>
    public static String Version => ResolveVersion();

    /// <summary>版本展示文案，形如「版本 8.2.2026.1112」</summary>
    public static String VersionText => $"{LocalizationService.T("Version")} {Version}";
    #endregion

    #region 方法
    /// <summary>解析显示名称</summary>
    /// <remarks>
    /// 本程序集作为入口程序集运行时采用 SysConfig 的显示名称；
    /// 被其它宿主加载时（如单元测试宿主），SysConfig 描述的是宿主而非本应用，改用本程序集标题。
    /// </remarks>
    /// <returns>显示名称</returns>
    private static String ResolveDisplayName()
    {
        var title = typeof(AppInfo).Assembly.GetCustomAttribute<AssemblyTitleAttribute>()?.Title;

        if (Assembly.GetEntryAssembly() == typeof(AppInfo).Assembly)
        {
            try
            {
                var name = SysConfig.Current.DisplayName;
                if (!name.IsNullOrWhiteSpace()) return name;
            }
            catch
            {
                // 配置读取失败不能拖垮启动，回退到程序集标题
            }
        }

        return title.IsNullOrWhiteSpace() ? "码神工具" : title!;
    }

    /// <summary>解析版本号，优先信息版本，其次程序集版本</summary>
    /// <returns>版本号</returns>
    private static String ResolveVersion()
    {
        var asm = typeof(AppInfo).Assembly;

        var version = AssemblyX.Create(asm)?.FileVersion;
        if (!version.IsNullOrWhiteSpace()) return version!;

        return asm.GetName().Version?.ToString() ?? "";
    }
    #endregion
}
