using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NewLife;
using NewLife.Log;

namespace NewLife.XCoder.Services;

/// <summary>外壳行为偏好</summary>
/// <param name="CloseToTray">关闭主窗口时收进托盘而不是退出</param>
/// <param name="FloatOnTop">浮动窗口默认置顶</param>
/// <param name="Hotkey">全局唤醒热键，如 Ctrl+Alt+Shift+X；空表示不注册</param>
public sealed record ShellPreference(Boolean CloseToTray = true, Boolean FloatOnTop = true, String Hotkey = "Ctrl+Alt+Shift+X")
{
    /// <summary>默认偏好</summary>
    public static ShellPreference Default { get; } = new();
}

/// <summary>外壳行为偏好读写（ui.shell，一行一个 key=value）</summary>
public static class ShellPreferenceStore
{
    /// <summary>偏好文件路径（测试可注入临时路径）</summary>
    public static String FilePath { get; set; } = Path.Combine(AppPaths.ConfigDirectory, "ui.shell");

    /// <summary>读取偏好，文件缺失或损坏时回落到默认</summary>
    /// <returns>偏好</returns>
    public static ShellPreference Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return ShellPreference.Default;

            return Parse(File.ReadAllText(FilePath));
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
            return ShellPreference.Default;
        }
    }

    /// <summary>保存偏好</summary>
    /// <param name="preference">偏好</param>
    public static void Save(ShellPreference preference)
    {
        if (preference == null) return;

        try
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (!dir.IsNullOrEmpty()) Directory.CreateDirectory(dir!);

            var lines = new List<String>
            {
                "# 码神工具 外壳行为偏好",
                "closeToTray=" + (preference.CloseToTray ? "true" : "false"),
                "floatOnTop=" + (preference.FloatOnTop ? "true" : "false"),
            };

            if (!preference.Hotkey.IsNullOrWhiteSpace()) lines.Add("hotkey=" + preference.Hotkey.Trim());

            File.WriteAllLines(FilePath, lines, new UTF8Encoding(false));
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }
    }

    /// <summary>解析偏好文本，未知键忽略</summary>
    /// <param name="text">文件内容</param>
    /// <returns>偏好</returns>
    public static ShellPreference Parse(String? text)
    {
        var result = ShellPreference.Default;
        if (text.IsNullOrWhiteSpace()) return result;

        var closeToTray = result.CloseToTray;
        var floatOnTop = result.FloatOnTop;
        var hotkey = result.Hotkey;

        foreach (var raw in text!.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;

            var index = line.IndexOf('=');
            if (index <= 0) continue;

            var key = line[..index].Trim();
            var value = line[(index + 1)..].Trim();

            if (key.Equals("closeToTray", StringComparison.OrdinalIgnoreCase))
                closeToTray = ToBool(value, closeToTray);
            else if (key.Equals("floatOnTop", StringComparison.OrdinalIgnoreCase))
                floatOnTop = ToBool(value, floatOnTop);
            else if (key.Equals("hotkey", StringComparison.OrdinalIgnoreCase))
                hotkey = value;
        }

        return new ShellPreference(closeToTray, floatOnTop, hotkey);
    }

    private static Boolean ToBool(String value, Boolean fallback)
    {
        if (value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1") return true;
        if (value.Equals("false", StringComparison.OrdinalIgnoreCase) || value == "0") return false;

        return fallback;
    }
}
