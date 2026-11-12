using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>磁盘扫描器：按层加载、单作业并行统计、可取消</summary>
/// <remarks>
/// 关键点：
/// 1. 每次目录枚举只读一遍（<see cref="FileSystemEnumerable{TResult}"/> 一次拿到名称/大小/属性）；
/// 2. 只长期保留目录节点，文件节点仅在显示层物化；
/// 3. 同一目录只处理一次，不同目录由有限工作线程并行枚举；扫描作业通过 <see cref="SemaphoreSlim"/> 串行；
/// 4. 大小与计数用原子累加，界面线程随时可读；进度按 100ms 合并上报；
/// 5. 每次扫描结束把目录聚合值写入按卷缓存，下次进入先显示缓存再后台复核。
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

    private static readonly StringComparer _pathComparer = OperatingSystem.IsLinux()
        ? StringComparer.Ordinal
        : StringComparer.OrdinalIgnoreCase;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Object _sync = new();
    private CancellationTokenSource? _cts;
    private Task? _scanTask;
    private readonly Object _cacheLock = new();
    private DiskScanSummary _summary = new();
    private DiskNode? _summaryRoot;
    private volatile Boolean _summaryComplete;
    private DiskCache? _cache;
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

    /// <summary>缓存目录；为空时使用默认目录（测试可覆盖）</summary>
    public String? CacheDirectory { get; set; }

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
        lock (_cacheLock) _cache = null;
        return root;
    }

    /// <summary>重新读取卷容量与可用空间（清理回收站/临时目录后调用）</summary>
    public void RefreshDriveUsage()
    {
        if (Root == null) return;

        foreach (var volume in Root.Children)
        {
            if (!volume.IsVolume) continue;

            try
            {
                var drive = new DriveInfo(volume.FullPath);
                if (!drive.IsReady) continue;

                var total = drive.TotalSize;
                var free = drive.AvailableFreeSpace;
                volume.UpdateVolumeUsage(total, Math.Max(0, total - free), free);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException) { }
        }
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
            // 枚举与缓存读取放到后台线程，避免大目录首次进入时卡住界面
            await Task.Run(() =>
            {
                if (!dir.IsReady) return;

                // 每次进入都重新枚举当前层，保证新增/删除的条目立即出现；
                // 已有子目录按路径复用，保留已统计的大小，缓存随后由 ApplyCacheAsync 补齐。
                var scan = Enumerate(dir, null, true, token);

                // 只统计一次；已经扫描过的目录只补文件节点，不重复累计
                ApplyStats(dir, scan);

                var existing = new Dictionary<String, DiskNode>(_pathComparer);
                foreach (var child in dir.Children) existing[child.FullPath] = child;

                var children = new List<DiskNode>(scan.Directories.Count);
                foreach (var entry in scan.Directories)
                {
                    if (!existing.TryGetValue(entry.Path, out var child))
                        child = DiskNode.CreateDirectory(entry.Name, entry.Path, dir);
                    children.Add(child);
                }

                var files = scan.Files.Count > 0
                    ? scan.Files.Select(e => DiskNode.CreateFile(e.Name, e.Path, e.Size, e.Category, dir)).ToList()
                    : null;

                dir.SetLevel(files, children);
                if (children.Count == 0 && files is not { Count: > 0 }) dir.MarkComplete();
            }, token).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>读取并套用当前层的缓存提示，不阻塞界面</summary>
    /// <param name="dir">目录节点</param>
    /// <param name="token">取消令牌</param>
    /// <returns>任务</returns>
    /// <remarks>只写缓存提示，不改变实时统计；缓存缺失或损坏时保持实时值。</remarks>
    public async Task ApplyCacheAsync(DiskNode dir, CancellationToken token = default)
    {
        if (dir == null) throw new ArgumentNullException(nameof(dir));
        if (dir.IsGroup || !dir.IsDirectory) return;

        await Task.Run(() =>
        {
            token.ThrowIfCancellationRequested();
            var cache = GetCache(dir);
            if (cache == null) return;

            ApplyCache(cache, dir, dir.Children.ToList());
        }, token).ConfigureAwait(false);
    }

    /// <summary>扫描子树</summary>
    /// <param name="node">扫描根</param>
    /// <param name="workers">并行工作线程数，0 表示按磁盘类型自动选择</param>
    /// <returns>扫描任务</returns>
    public Task ScanAsync(DiskNode node, Int32 workers = 0)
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

        var workerCount = workers > 0 ? workers : GetWorkerCount(node);
        var task = Task.Run(() => ScanCore(node, summary, workerCount, cts));

        lock (_sync)
        {
            _scanTask = task;
        }

        return task;
    }

    private void ScanCore(DiskNode root, DiskScanSummary summary, Int32 workerCount, CancellationTokenSource cts)
    {
        var token = cts.Token;
        var acquired = false;
        var scanned = 0;
        var current = root.FullPath;
        DiskCache? cache = null;
        try
        {
            _gate.Wait(token);
            acquired = true;

            // 兼容直接调用 ScanAsync 的场景：扫描线程补一次缓存提示，界面早已显示框架
            cache = GetCache(root);
            if (cache != null) ApplyCache(cache, root, root.Children.ToList());

            using var queue = new BlockingCollection<DiskNode>(new ConcurrentQueue<DiskNode>());
            using var countdown = new CountdownEvent(1);
            queue.Add(root);

            void Process(DiskNode dir)
            {
                var added = 0;
                var enqueued = 0;
                try
                {
                    if (dir.IsComplete) return;

                    var children = EnsureLevel(dir, summary, token);
                    var next = new List<DiskNode>(children.Count);
                    var pending = 0;
                    foreach (var child in children)
                    {
                        if (child.IsComplete) continue;
                        pending++;
                        next.Add(child);
                    }

                    dir.SetPending(pending);
                    if (pending == 0) CompleteUp(dir, root);

                    // 先登记子任务再入队：子项可能立刻完成并回减父级计数
                    if (next.Count > 0)
                    {
                        countdown.AddCount(next.Count);
                        added = next.Count;
                        foreach (var child in next)
                        {
                            queue.Add(child);
                            enqueued++;
                        }
                    }

                    var count = Interlocked.Increment(ref scanned);
                    current = dir.FullPath;
                    Report(root, summary, count, current);
                }
                catch (OperationCanceledException) { throw; }
                catch
                {
                    summary.AddSkipped(1);
                }
                finally
                {
                    // 入队中途异常时，释放尚未入队的计数，避免等待永不结束
                    if (added > enqueued)
                    {
                        try { countdown.Signal(added - enqueued); } catch (InvalidOperationException) { }
                    }

                    if (countdown.Signal()) queue.CompleteAdding();
                }
            }

            var tasks = new Task[workerCount];
            for (var i = 0; i < tasks.Length; i++)
            {
                tasks[i] = Task.Run(() =>
                {
                    try
                    {
                        foreach (var dir in queue.GetConsumingEnumerable(token))
                        {
                            Process(dir);
                        }
                    }
                    catch (OperationCanceledException) { }
                });
            }

            Task.WaitAll(tasks);
            _summaryComplete = root.IsComplete;
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (acquired) _gate.Release();
            if (acquired) SaveCache(root, cache);
            Volatile.Write(ref _busy, 0);
            UpdateProgress(root, root.IsComplete, scanned, current);
            cts.Dispose();
        }
    }

    private static Int32 GetWorkerCount(DiskNode node)
    {
        if (node.IsVolume)
        {
            try
            {
                var drive = new DriveInfo(node.FullPath);
                if (drive.DriveType is DriveType.Network or DriveType.CDRom or DriveType.NoRootDirectory) return 1;
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException) { }
        }

        return Math.Clamp(Environment.ProcessorCount / 2, 2, 4);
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

    /// <summary>从统计树中移除已删除的节点，并同步缓存与祖先大小</summary>
    /// <param name="node">已从磁盘删除的节点</param>
    /// <returns>是否成功移除</returns>
    public Boolean RemoveNode(DiskNode node)
    {
        if (node == null || node.Parent == null) return false;

        var cache = GetCache(node);
        var size = node.Size;
        var files = node.FileCount;
        var dirs = node.IsDirectory ? node.DirCount + 1 : 0;
        var categories = node.GetCategorySizes();
        if (!node.RemoveFromParent()) return false;
        if (!node.IsDirectory) node.Parent?.RemoveTopFile(node.Name);

        if (cache != null)
        {
            var deltas = new Int64[categories.Length];
            for (var i = 0; i < deltas.Length; i++) deltas[i] = -categories[i];
            cache.RemoveSubtree(node.FullPath);
            cache.AdjustAncestors(node.FullPath, -size, -files, -dirs, deltas);
            // 大缓存的写入放到后台，删除完成后界面立即返回
            _ = Task.Run(() =>
            {
                try { cache.Save(); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException) { }
            });
        }

        return true;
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

    private DiskCache? GetCache(DiskNode node)
    {
        var root = node;
        while (root.Parent != null && !root.IsVolume)
        {
            if (root.Parent.IsGroup) break;
            root = root.Parent;
        }

        if (root.IsGroup) return null;

        var path = DiskCache.Normalize(root.FullPath);
        lock (_cacheLock)
        {
            if (_cache != null && String.Equals(_cache.Root, path, StringComparison.Ordinal)) return _cache;

            _cache = DiskCache.Load(path, CacheDirectory);
            return _cache;
        }
    }

    private static void ApplyCache(DiskCache? cache, DiskNode dir, List<DiskNode> children)
    {
        if (cache == null) return;

        if (!dir.IsComplete && cache.TryGet(dir.FullPath, out var self))
            dir.ApplyCacheHint(self.Size, self.FileCount, self.DirCount, self.Categories);

        foreach (var child in children)
        {
            if (child.IsComplete) continue;
            if (cache.TryGet(child.FullPath, out var entry))
                child.ApplyCacheHint(entry.Size, entry.FileCount, entry.DirCount, entry.Categories);
        }
    }

    private static void SaveCache(DiskNode root, DiskCache? cache)
    {
        if (cache == null || !DiskCache.IsUnder(cache.Root, root.FullPath)) return;

        cache.TryGet(root.FullPath, out var old);
        var oldSize = old?.Size ?? 0;
        var oldFiles = old?.FileCount ?? 0;
        var oldDirs = old?.DirCount ?? 0;
        var oldCategories = old?.Categories ?? [];

        var stack = new Stack<DiskNode>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var dir = stack.Pop();
            if (!dir.IsGroup && (dir.IsVolume || dir.HasStats || dir.IsLoaded))
            {
                cache.Set(dir.FullPath, dir.Size, dir.FileCount, dir.DirCount, dir.GetCategorySizes(), dir.IsComplete);
            }

            foreach (var child in dir.Children) stack.Push(child);
        }

        if (root.IsComplete)
        {
            var categories = root.GetCategorySizes();
            var deltas = new Int64[categories.Length];
            for (var i = 0; i < deltas.Length; i++)
            {
                deltas[i] = categories[i] - (i < oldCategories.Length ? oldCategories[i] : 0);
            }

            cache.AdjustAncestors(root.FullPath, root.Size - oldSize, root.FileCount - oldFiles, root.DirCount - oldDirs, deltas);
        }

        try { cache.Save(); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException) { }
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
        dir.ResetTopFiles();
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
                dir.AddTopFile(entry.Name, entry.Size);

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
