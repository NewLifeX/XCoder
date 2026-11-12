using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>磁盘扫描器：按层加载、单作业增量统计、可取消</summary>
/// <remarks>
/// 关键点：
/// 1. 每次目录枚举只读一遍（<see cref="FileSystemEnumerable{TResult}"/> 一次拿到名称/大小/属性）；
/// 2. 只长期保留目录节点，文件节点仅在显示层物化；
/// 3. 所有枚举串行通过 <see cref="SemaphoreSlim"/>，避免同一目录被并发遍历；
/// 4. 大小与计数用原子累加，界面线程随时可读；进度按 100ms 合并上报。
/// </remarks>
public sealed class DiskScanner : IDisposable
{
    private static readonly EnumerationOptions _options = new()
    {
        AttributesToSkip = 0,
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
        ReturnSpecialDirectories = false,
        MatchType = MatchType.Simple,
    };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Object _sync = new();
    private CancellationTokenSource? _cts;
    private Task? _scanTask;
    private DiskScanSummary _summary = new();
    private DiskNode? _summaryRoot;
    private volatile Boolean _summaryComplete;
    private Int32 _busy;
    private Int64 _lastReport;

    /// <summary>进度变化（后台线程触发）</summary>
    public event EventHandler? Changed;

    /// <summary>根节点（此电脑）</summary>
    public DiskNode? Root { get; private set; }

    /// <summary>最近一次进度快照</summary>
    public ScanProgress Progress { get; private set; } = ScanProgress.Empty;

    /// <summary>当前扫描汇总</summary>
    public DiskScanSummary Summary => Volatile.Read(ref _summary);

    /// <summary>汇总对应的扫描根；为空表示尚未扫描</summary>
    public DiskNode? SummaryRoot => _summaryRoot;

    /// <summary>是否正在扫描</summary>
    public Boolean IsBusy => Volatile.Read(ref _busy) != 0;

    /// <summary>创建“此电脑”根节点与磁盘卷</summary>
    /// <param name="drives">驱动器列表</param>
    /// <returns>根节点</returns>
    public DiskNode BuildTree(IReadOnlyList<FolderDrive> drives)
    {
        if (drives == null) throw new ArgumentNullException(nameof(drives));

        var root = DiskNode.CreateDirectory("此电脑", "", null, true);
        var volumes = new List<DiskNode>(drives.Count);
        foreach (var drive in drives)
        {
            volumes.Add(DiskNode.CreateVolume(drive, root));
        }

        root.SetLevel(null, volumes);
        root.MarkComplete();
        Root = root;
        return root;
    }

    /// <summary>按层加载目录内容（供界面立即显示）</summary>
    /// <param name="dir">目录节点</param>
    /// <param name="token">取消令牌</param>
    public async Task LoadLevelAsync(DiskNode dir, CancellationToken token = default)
    {
        if (dir == null) throw new ArgumentNullException(nameof(dir));
        if (dir.IsGroup || !dir.IsDirectory) return;

        Cancel();
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (!dir.IsReady) return;

            // 已经加载且文件节点仍在，直接复用
            if (dir.IsLoaded && dir.Files.Count > 0) return;

            var scan = Enumerate(dir, null, true, token);

            // 只统计一次；已经扫描过的目录只补文件节点，不重复累计
            ApplyStats(dir, scan);

            var children = dir.Children.Count > 0
                ? dir.Children.ToList()
                : scan.Directories.Select(e => DiskNode.CreateDirectory(e.Name, e.Path, dir)).ToList();
            var files = scan.Files.Count > 0
                ? scan.Files.Select(e => DiskNode.CreateFile(e.Name, e.Path, e.Size, e.Category)).ToList()
                : dir.Files.Count > 0 ? dir.Files.ToList() : null;

            dir.SetLevel(files, children);
            if (children.Count == 0 && files is not { Count: > 0 }) dir.MarkComplete();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>扫描子树</summary>
    /// <param name="node">扫描根</param>
    /// <returns>扫描任务</returns>
    public Task ScanAsync(DiskNode node)
    {
        if (node == null) throw new ArgumentNullException(nameof(node));
        if (node.IsGroup || !node.IsDirectory) return Task.CompletedTask;

        Cancel();

        if (!node.IsReady || node.IsComplete)
        {
            if (!ReferenceEquals(_summaryRoot, node))
            {
                _summary = new DiskScanSummary();
                _summaryRoot = node;
                _summaryComplete = true;
            }

            UpdateProgress(node, true, 0, node.FullPath);
            return Task.CompletedTask;
        }

        // 同一根续扫时保留汇总，换根或上一轮已完成则重新开始
        if (!ReferenceEquals(_summaryRoot, node) || _summaryComplete)
        {
            _summary = new DiskScanSummary();
            _summaryRoot = node;
            _summaryComplete = false;
        }

        var summary = Summary;
        var cts = new CancellationTokenSource();
        _cts = cts;
        Volatile.Write(ref _busy, 1);
        _lastReport = 0;
        Progress = new ScanProgress(node.Size, node.FileCount, node.DirCount, summary.Skipped, 0, node.FullPath, false);

        var task = Task.Run(() =>
        {
            var acquired = false;
            var scanned = 0;
            var current = node.FullPath;
            try
            {
                _gate.Wait(cts.Token);
                acquired = true;

                var stack = new Stack<DiskNode>();
                stack.Push(node);

                while (stack.Count > 0)
                {
                    cts.Token.ThrowIfCancellationRequested();

                    var dir = stack.Pop();
                    if (dir.IsComplete) continue;

                    var children = EnsureLevel(dir, summary, cts.Token);
                    scanned++;
                    current = dir.FullPath;

                    var pending = 0;
                    foreach (var child in children)
                    {
                        if (child.IsComplete) continue;
                        pending++;
                        stack.Push(child);
                    }

                    dir.SetPending(pending);
                    if (pending == 0) CompleteUp(dir, node);

                    Report(node, summary, scanned, current);
                }

                _summaryComplete = node.IsComplete;
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (acquired) _gate.Release();
                Volatile.Write(ref _busy, 0);
                UpdateProgress(node, node.IsComplete, scanned, current);
                cts.Dispose();
            }
        });

        lock (_sync)
        {
            _scanTask = task;
        }

        return task;
    }

    /// <summary>取消当前任务</summary>
    public void Cancel()
    {
        var cts = Interlocked.Exchange(ref _cts, null);
        if (cts == null) return;

        try { cts.Cancel(); } catch (ObjectDisposedException) { }
    }

    /// <summary>清空扫描汇总（回到磁盘层时使用）</summary>
    public void ClearSummary()
    {
        _summary = new DiskScanSummary();
        _summaryRoot = null;
        _summaryComplete = false;
    }

    /// <summary>清空某目录的统计结果，下次进入时重新枚举</summary>
    /// <param name="node">目录节点</param>
    /// <param name="token">取消令牌</param>
    public async Task ResetAsync(DiskNode node, CancellationToken token = default)
    {
        if (node == null) return;

        Cancel();
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            node.ResetStats();
        }
        finally
        {
            _gate.Release();
        }

        UpdateProgress(node, false, 0, node.FullPath);
    }

    /// <summary>等待当前任务结束（测试与退出前使用）</summary>
    /// <returns>任务</returns>
    public Task WaitAsync()
    {
        lock (_sync)
        {
            return _scanTask ?? Task.CompletedTask;
        }
    }

    private IReadOnlyList<DiskNode> EnsureLevel(DiskNode dir, DiskScanSummary summary, CancellationToken token)
    {
        if (dir.IsLoaded)
        {
            AddLoadedFiles(dir, summary, token);
            return dir.Children;
        }

        var scan = Enumerate(dir, summary, false, token);
        ApplyStats(dir, scan);

        var children = new List<DiskNode>(scan.Directories.Count);
        foreach (var entry in scan.Directories)
        {
            children.Add(DiskNode.CreateDirectory(entry.Name, entry.Path, dir));
        }

        dir.SetLevel(null, children);
        return children;
    }

    private void AddLoadedFiles(DiskNode dir, DiskScanSummary summary, CancellationToken token)
    {
        var files = dir.Files;
        if (files.Count > 0)
        {
            foreach (var file in files)
            {
                token.ThrowIfCancellationRequested();
                summary.AddFile(file.FullPath, file.Size);
            }
            return;
        }

        if (dir.OwnSize > 0)
        {
            // 该层之前由扫描建立，未保留文件节点；补一遍枚举只为汇总，不重复累计
            Enumerate(dir, summary, false, token);
        }
    }

    private static void ApplyStats(DiskNode dir, LevelScan scan)
    {
        if (!dir.MarkStats()) return;

        dir.AddStats(scan.Size, scan.FileCount, scan.Categories);
        dir.AddDirectoryCount(scan.Directories.Count);
    }

    private LevelScan Enumerate(DiskNode dir, DiskScanSummary? summary, Boolean materialize, CancellationToken token)
    {
        var result = new LevelScan();
        try
        {
            var enumerable = new FileSystemEnumerable<Entry>(
                dir.FullPath,
                (ref FileSystemEntry entry) => new Entry(
                    entry.FileName.ToString(),
                    entry.ToFullPath(),
                    entry.IsDirectory,
                    entry.IsDirectory ? 0 : entry.Length,
                    entry.Attributes),
                _options);

            foreach (var entry in enumerable)
            {
                token.ThrowIfCancellationRequested();

                if (entry.IsDirectory)
                {
                    // 跳过联接点/符号链接，避免环与重复统计
                    if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
                    {
                        result.Skipped++;
                        continue;
                    }

                    result.Directories.Add(entry);
                    continue;
                }

                var category = FileCategoryHelper.FromExtension(Path.GetExtension(entry.Name));
                result.Size += entry.Size;
                result.FileCount++;
                result.Categories[(Int32)category] += entry.Size;
                summary?.AddFile(entry.Path, entry.Size);

                if (materialize) result.Files.Add(new FileEntry(entry.Name, entry.Path, entry.Size, category));
            }
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            result.Skipped++;
        }

        return result;
    }

    private void Report(DiskNode node, DiskScanSummary summary, Int32 scanned, String current)
    {
        if (node.IsComplete)
        {
            UpdateProgress(node, true, scanned, current);
            return;
        }

        var now = Environment.TickCount64;
        if (now - _lastReport < 100) return;
        _lastReport = now;

        UpdateProgress(node, false, scanned, current);
    }

    private void UpdateProgress(DiskNode node, Boolean complete, Int32 scanned, String current)
    {
        Progress = new ScanProgress(node.Size, node.FileCount, node.DirCount, Summary.Skipped, scanned, current, complete);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static void CompleteUp(DiskNode node, DiskNode root)
    {
        while (true)
        {
            node.MarkComplete();
            if (ReferenceEquals(node, root)) return;

            var parent = node.Parent;
            if (parent == null) return;
            if (!parent.ChildDone()) return;

            node = parent;
        }
    }

    /// <summary>释放扫描器</summary>
    public void Dispose()
    {
        Cancel();
        _gate.Dispose();
    }

    #region 内部类型
    private readonly record struct Entry(String Name, String Path, Boolean IsDirectory, Int64 Size, FileAttributes Attributes);

    private readonly record struct FileEntry(String Name, String Path, Int64 Size, FileCategory Category);

    private sealed class LevelScan
    {
        public Int64 Size;
        public Int64 FileCount;
        public readonly Int64[] Categories = new Int64[FileCategoryHelper.Count];
        public readonly List<Entry> Directories = [];
        public readonly List<FileEntry> Files = [];
        public Int32 Skipped;
    }
    #endregion
}
