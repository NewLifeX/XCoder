using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NewLife;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>扩展名统计</summary>
/// <param name="Extension">扩展名（小写，含点）</param>
/// <param name="Count">文件数</param>
/// <param name="Size">总字节数</param>
public sealed record ExtensionStat(String Extension, Int32 Count, Int64 Size);

/// <summary>文件大小条目</summary>
/// <param name="Path">完整路径</param>
/// <param name="Size">字节数</param>
public sealed record FileStat(String Path, Int64 Size);

/// <summary>目录统计结果</summary>
/// <param name="Root">根目录</param>
/// <param name="TotalFiles">文件总数</param>
/// <param name="TotalDirectories">子目录总数</param>
/// <param name="TotalSize">总字节数</param>
/// <param name="Extensions">按大小排序的扩展名统计</param>
/// <param name="LargestFiles">最大的若干文件</param>
/// <param name="Skipped">无权限跳过的目录数</param>
public sealed record FolderStatResult(
    String Root,
    Int64 TotalFiles,
    Int64 TotalDirectories,
    Int64 TotalSize,
    IReadOnlyList<ExtensionStat> Extensions,
    IReadOnlyList<FileStat> LargestFiles,
    Int32 Skipped);

/// <summary>目录扫描：统计大小、数量与分布；无权限目录跳过并计数</summary>
public static class FolderScanner
{
    /// <summary>扫描目录</summary>
    /// <param name="path">目录路径</param>
    /// <param name="top">返回的最大文件与扩展名数量</param>
    public static FolderStatResult Scan(String path, Int32 top = 20)
    {
        if (path.IsNullOrWhiteSpace()) throw new ArgumentException("请提供目录路径", nameof(path));

        var root = Path.GetFullPath(path.Trim().Trim('"'));
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException($"目录不存在：{root}");

        var files = 0L;
        var dirs = 0L;
        var size = 0L;
        var skipped = 0;
        var extensions = new Dictionary<String, (Int32 Count, Int64 Size)>(StringComparer.OrdinalIgnoreCase);
        var largest = new List<FileStat>();

        var stack = new Stack<String>();
        stack.Push(root);

        while (stack.Count > 0)
        {
            var current = stack.Pop();

            try
            {
                foreach (var dir in Directory.EnumerateDirectories(current))
                {
                    dirs++;
                    stack.Push(dir);
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                skipped++;
            }

            try
            {
                foreach (var file in Directory.EnumerateFiles(current))
                {
                    FileInfo info;
                    try { info = new FileInfo(file); }
                    catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { skipped++; continue; }

                    files++;
                    size += info.Length;

                    var ext = info.Extension.ToLowerInvariant();
                    if (ext.Length == 0) ext = "(无扩展名)";
                    extensions.TryGetValue(ext, out var stat);
                    extensions[ext] = (stat.Count + 1, stat.Size + info.Length);

                    largest.Add(new FileStat(info.FullName, info.Length));
                    if (largest.Count > top * 4)
                    {
                        largest.Sort((a, b) => b.Size.CompareTo(a.Size));
                        largest.RemoveRange(top, largest.Count - top);
                    }
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                skipped++;
            }
        }

        largest.Sort((a, b) => b.Size.CompareTo(a.Size));
        if (largest.Count > top) largest.RemoveRange(top, largest.Count - top);

        var extList = extensions
            .Select(e => new ExtensionStat(e.Key, e.Value.Count, e.Value.Size))
            .OrderByDescending(e => e.Size)
            .Take(top)
            .ToList();

        return new FolderStatResult(root, files, dirs, size, extList, largest, skipped);
    }

    /// <summary>格式化字节数</summary>
    /// <param name="size">字节数</param>
    public static String FormatSize(Int64 size)
    {
        String[] units = ["B", "KB", "MB", "GB", "TB"];
        Double value = size;
        var index = 0;
        while (value >= 1024 && index < units.Length - 1)
        {
            value /= 1024;
            index++;
        }

        return index == 0 ? $"{size} B" : $"{value:F2} {units[index]}";
    }

    /// <summary>把统计结果导出为 CSV 文本</summary>
    /// <param name="result">统计结果</param>
    /// <returns>CSV 文本，含概览、扩展名分布与最大文件三张表</returns>
    public static String ToCsv(FolderStatResult result)
    {
        if (result == null) throw new ArgumentNullException(nameof(result));

        var sb = new StringBuilder();
        sb.AppendLine("概览,值");
        sb.AppendLine($"目录,{Escape(result.Root)}");
        sb.AppendLine($"文件数,{result.TotalFiles}");
        sb.AppendLine($"子目录数,{result.TotalDirectories}");
        sb.AppendLine($"总大小(字节),{result.TotalSize}");
        sb.AppendLine($"总大小,{FormatSize(result.TotalSize)}");
        sb.AppendLine($"跳过目录,{result.Skipped}");
        sb.AppendLine();

        sb.AppendLine("扩展名,数量,字节数,大小");
        foreach (var item in result.Extensions)
        {
            sb.AppendLine($"{Escape(item.Extension)},{item.Count},{item.Size},{FormatSize(item.Size)}");
        }
        sb.AppendLine();

        sb.AppendLine("文件,字节数,大小");
        foreach (var item in result.LargestFiles)
        {
            sb.AppendLine($"{Escape(item.Path)},{item.Size},{FormatSize(item.Size)}");
        }

        return sb.ToString();
    }

    private static String Escape(String? value)
    {
        var text = value ?? "";
        if (!text.Contains(',') && !text.Contains('"') && !text.Contains('\n')) return text;

        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
}
