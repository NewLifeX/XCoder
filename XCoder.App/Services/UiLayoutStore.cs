using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NewLife;
using NewLife.Log;

namespace NewLife.XCoder.Services;

/// <summary>窗口几何：位置与大小（像素）</summary>
/// <param name="X">左上角 X</param>
/// <param name="Y">左上角 Y</param>
/// <param name="Width">宽度</param>
/// <param name="Height">高度</param>
public sealed record WindowGeometry(Int32 X, Int32 Y, Int32 Width, Int32 Height);

/// <summary>界面布局记忆：按工具键记住浮动窗口的位置与大小</summary>
/// <remarks>
/// 存成一行一个工具的纯文本（<c>key x y w h</c>），放在配置目录。
/// 读取时做范围校验：显示器拔掉导致坐标越界、或人为把窗口拖成极端尺寸时直接忽略，回落到默认位置。
/// </remarks>
public static class UiLayoutStore
{
    private static readonly Object _lock = new();

    /// <summary>布局文件路径（测试可注入临时路径）</summary>
    public static String FilePath { get; set; } = Path.Combine(AppPaths.ConfigDirectory, "ui.windows");

    /// <summary>宽高下限</summary>
    public const Int32 MinSize = 320;

    /// <summary>宽高上限</summary>
    public const Int32 MaxSize = 12000;

    /// <summary>读取某工具的窗口几何</summary>
    /// <param name="key">工具键</param>
    /// <returns>几何；无记录或记录非法时返回 null</returns>
    public static WindowGeometry? Load(String key)
    {
        if (key.IsNullOrEmpty()) return null;

        try
        {
            if (!File.Exists(FilePath)) return null;

            foreach (var raw in File.ReadAllLines(FilePath))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;

                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 5 || !String.Equals(parts[0], key, StringComparison.Ordinal)) continue;

                return Parse(String.Join(' ', parts[1..]));
            }
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }

        return null;
    }

    /// <summary>保存某工具的窗口几何</summary>
    /// <param name="key">工具键</param>
    /// <param name="geometry">几何</param>
    public static void Save(String key, WindowGeometry geometry)
    {
        if (key.IsNullOrEmpty() || geometry == null) return;
        if (!IsValid(geometry)) return;

        lock (_lock)
        {
            try
            {
                var lines = new List<String>();
                if (File.Exists(FilePath))
                {
                    foreach (var raw in File.ReadAllLines(FilePath))
                    {
                        var line = raw.Trim();
                        if (line.Length == 0) continue;

                        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 1 && String.Equals(parts[0], key, StringComparison.Ordinal)) continue;

                        lines.Add(line);
                    }
                }

                lines.Add($"{key} {geometry.X} {geometry.Y} {geometry.Width} {geometry.Height}");

                Directory.CreateDirectory(AppPaths.ConfigDirectory);
                File.WriteAllLines(FilePath, lines, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
            }
        }
    }

    /// <summary>解析 <c>x y w h</c> 文本</summary>
    /// <param name="text">文本</param>
    /// <returns>几何；格式或范围不合法返回 null</returns>
    public static WindowGeometry? Parse(String? text)
    {
        if (text.IsNullOrWhiteSpace()) return null;

        var parts = text!.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 4) return null;

        if (!Int32.TryParse(parts[0], out var x) || !Int32.TryParse(parts[1], out var y)
            || !Int32.TryParse(parts[2], out var w) || !Int32.TryParse(parts[3], out var h)) return null;

        var geometry = new WindowGeometry(x, y, w, h);

        return IsValid(geometry) ? geometry : null;
    }

    /// <summary>几何是否在合理范围内</summary>
    /// <param name="geometry">几何</param>
    public static Boolean IsValid(WindowGeometry geometry)
    {
        if (geometry == null) return false;
        if (geometry.Width < MinSize || geometry.Height < MinSize) return false;
        if (geometry.Width > MaxSize || geometry.Height > MaxSize) return false;

        // 允许负坐标（多屏左/上方向的副屏），但不接受离谱的值
        return geometry.X is > -20000 and < 20000 && geometry.Y is > -20000 and < 20000;
    }
}
