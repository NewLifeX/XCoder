using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>一次扫描的汇总：扩展名分布、最大文件与跳过数</summary>
/// <remarks>只在扫描线程写入，界面线程读取快照；内部用锁保证一致性，数据量有上限。</remarks>
public sealed class DiskScanSummary
{
    private readonly Object _lock = new();
    private readonly Dictionary<String, (Int64 Count, Int64 Size)> _extensions = new(StringComparer.OrdinalIgnoreCase);
    private readonly PriorityQueue<FileStat, Int64> _largest = new();
    private Int32 _skipped;

    /// <summary>保留的最大文件数量</summary>
    public const Int32 MaxFiles = 50;

    /// <summary>跳过的目录或文件数</summary>
    public Int32 Skipped
    {
        get { lock (_lock) return _skipped; }
    }

    /// <summary>清空</summary>
    public void Clear()
    {
        lock (_lock)
        {
            _extensions.Clear();
            _largest.Clear();
            _skipped = 0;
        }
    }

    /// <summary>加入一个文件</summary>
    /// <param name="path">完整路径</param>
    /// <param name="size">文件大小</param>
    public void AddFile(String path, Int64 size)
    {
        var ext = Path.GetExtension(path);
        if (String.IsNullOrEmpty(ext)) ext = "(无扩展名)";
        ext = ext.ToLowerInvariant();

        lock (_lock)
        {
            _extensions.TryGetValue(ext, out var stat);
            _extensions[ext] = (stat.Count + 1, stat.Size + size);

            if (_largest.Count < MaxFiles)
            {
                _largest.Enqueue(new FileStat(path, size), size);
            }
            else if (_largest.TryPeek(out _, out var min) && size > min)
            {
                _largest.Dequeue();
                _largest.Enqueue(new FileStat(path, size), size);
            }
        }
    }

    /// <summary>累加跳过数</summary>
    /// <param name="count">数量</param>
    public void AddSkipped(Int32 count)
    {
        if (count == 0) return;

        lock (_lock)
        {
            _skipped += count;
        }
    }

    /// <summary>取扩展名分布</summary>
    /// <param name="top">最大数量</param>
    /// <returns>按大小倒序</returns>
    public IReadOnlyList<ExtensionStat> GetExtensions(Int32 top = 20)
    {
        lock (_lock)
        {
            return _extensions
                .Select(e => new ExtensionStat(e.Key, (Int32)e.Value.Count, e.Value.Size))
                .OrderByDescending(e => e.Size)
                .Take(top)
                .ToList();
        }
    }

    /// <summary>取最大文件</summary>
    /// <param name="top">最大数量</param>
    /// <returns>按大小倒序</returns>
    public IReadOnlyList<FileStat> GetLargestFiles(Int32 top = 20)
    {
        lock (_lock)
        {
            return _largest.UnorderedItems
                .Select(e => e.Element)
                .OrderByDescending(e => e.Size)
                .Take(top)
                .ToList();
        }
    }
}

/// <summary>扫描进度快照</summary>
/// <param name="Size">已统计字节数</param>
/// <param name="Files">已统计文件数</param>
/// <param name="Directories">已统计目录数</param>
/// <param name="Skipped">跳过数量</param>
/// <param name="ScannedDirectories">本次已处理的目录数</param>
/// <param name="CurrentPath">当前目录</param>
/// <param name="IsComplete">是否完成</param>
public sealed record ScanProgress(
    Int64 Size,
    Int64 Files,
    Int64 Directories,
    Int32 Skipped,
    Int32 ScannedDirectories,
    String CurrentPath,
    Boolean IsComplete)
{
    /// <summary>空进度</summary>
    public static ScanProgress Empty { get; } = new(0, 0, 0, 0, 0, "", true);
}
