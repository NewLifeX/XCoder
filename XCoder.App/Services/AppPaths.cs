using System;
using System.IO;
using System.Runtime.InteropServices;
using NewLife;

namespace NewLife.XCoder.Services;

/// <summary>应用配置与日志路径</summary>
/// <remarks>
/// 按平台约定放置用户级数据：Windows 在 %AppData%\NewLife\XCoder，
/// Linux 在 ~/.config/XCoder，macOS 在 ~/Library/Application Support/XCoder。
/// 所有目录按需创建，配置与日志分离。
/// </remarks>
public static class AppPaths
{
    /// <summary>应用名</summary>
    public const String AppName = "XCoder";

    /// <summary>根目录</summary>
    public static String Root { get; } = ResolveRoot();

    /// <summary>配置目录</summary>
    public static String ConfigDirectory { get; } = Path.Combine(Root, "Config");

    /// <summary>日志目录</summary>
    public static String LogDirectory { get; } = Path.Combine(Root, "Logs");

    /// <summary>缓存目录（临时文件、下载）</summary>
    public static String CacheDirectory { get; } = Path.Combine(Root, "Cache");

    /// <summary>主配置文件</summary>
    public static String ConfigFile { get; } = Path.Combine(ConfigDirectory, "xcoder.config");

    /// <summary>界面偏好文件</summary>
    public static String UiPreferenceFile { get; } = Path.Combine(ConfigDirectory, "ui.theme");

    /// <summary>是否 Windows</summary>
    public static Boolean IsWindows => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    /// <summary>是否 Linux</summary>
    public static Boolean IsLinux => RuntimeInformation.IsOSPlatform(OSPlatform.Linux);

    /// <summary>是否 macOS</summary>
    public static Boolean IsMacOS => RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

    /// <summary>确保目录存在</summary>
    public static void EnsureCreated()
    {
        Directory.CreateDirectory(ConfigDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(CacheDirectory);
    }

    /// <summary>计算平台根目录</summary>
    /// <returns>根目录绝对路径</returns>
    public static String ResolveRoot()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (home.IsNullOrEmpty()) home = Environment.CurrentDirectory;

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (appData.IsNullOrEmpty()) appData = Path.Combine(home, "AppData", "Roaming");

            return Path.Combine(appData, "NewLife", AppName);
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return Path.Combine(home, "Library", "Application Support", AppName);

        // Linux 及其它类 Unix 遵循 XDG 约定
        var xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        var baseDir = xdg.IsNullOrEmpty() ? Path.Combine(home, ".config") : xdg!;

        return Path.Combine(baseDir, AppName);
    }

    /// <summary>敏感信息脱敏，用于界面展示</summary>
    /// <param name="value">原始值</param>
    /// <returns>脱敏后的值</returns>
    public static String MaskSecret(String? value)
    {
        if (value.IsNullOrEmpty()) return "";

        var text = value!.Trim();
        if (text.Length <= 4) return new String('*', text.Length);
        if (text.Length <= 8) return text[..2] + "****";

        return text[..2] + "****" + text[^2..];
    }
}
