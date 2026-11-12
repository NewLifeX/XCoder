using System;
using System.Collections.Generic;
using System.Threading;
using NewLife;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>磁盘节点：目录（含卷与“此电脑”）或当前层的文件</summary>
/// <remarks>
/// 扫描树只长期保留目录节点，文件节点仅在当前显示层物化，离开后释放。
/// 大小与计数允许后台线程用 <see cref="Interlocked"/> 累加，界面线程直接读取。
/// </remarks>
public sealed class DiskNode
{
    #region 属性
    private readonly Int64[] _categories = new Int64[FileCategoryHelper.Count];
    private Int64 _ownSize;
    private Int64 _size;
    private Int64 _fileCount;
    private Int64 _dirCount;
    private Int64 _cachedSize;
    private Int64 _cachedFileCount;
    private Int64 _cachedDirCount;
    private readonly Int64[] _cachedCategories = new Int64[FileCategoryHelper.Count];
    private Int32 _hasCache;
    private Int32 _isLoaded;
    private Int32 _complete;
    private Int32 _hasStats;
    private Int32 _pending;
    private List<DiskNode>? _children;
    private List<DiskNode>? _files;

    /// <summary>名称</summary>
    public String Name { get; }

    /// <summary>完整路径</summary>
    public String FullPath { get; }

    /// <summary>是否为目录</summary>
    public Boolean IsDirectory { get; }

    /// <summary>是否为“此电脑”等虚拟分组</summary>
    public Boolean IsGroup { get; }

    /// <summary>是否为磁盘卷</summary>
    public Boolean IsVolume { get; init; }

    /// <summary>父节点</summary>
    public DiskNode? Parent { get; }

    /// <summary>卷标</summary>
    public String VolumeLabel { get; init; } = "";

    /// <summary>盘符，如 C</summary>
    public String DriveLetter { get; init; } = "";

    private Int64 _totalCapacity;
    private Int64 _usedSize;
    private Int64 _freeSpace;

    /// <summary>卷总容量</summary>
    public Int64 TotalCapacity => Interlocked.Read(ref _totalCapacity);

    /// <summary>卷已用空间</summary>
    public Int64 UsedSize => Interlocked.Read(ref _usedSize);

    /// <summary>卷可用空间</summary>
    public Int64 FreeSpace => Interlocked.Read(ref _freeSpace);

    /// <summary>卷是否就绪</summary>
    public Boolean IsReady { get; init; } = true;

    /// <summary>已统计的聚合大小（字节）</summary>
    public Int64 Size => Interlocked.Read(ref _size);

    /// <summary>直接包含的文件大小（字节）</summary>
    public Int64 OwnSize => Interlocked.Read(ref _ownSize);

    /// <summary>已统计的文件数</summary>
    public Int64 FileCount => Interlocked.Read(ref _fileCount);

    /// <summary>已统计的子目录数</summary>
    public Int64 DirCount => Interlocked.Read(ref _dirCount);

    /// <summary>所在层是否已枚举</summary>
    public Boolean IsLoaded => Volatile.Read(ref _isLoaded) != 0;

    /// <summary>子树是否已统计完成</summary>
    public Boolean IsComplete => Volatile.Read(ref _complete) != 0;

    /// <summary>是否仍在估算（目录且未统计完成）</summary>
    public Boolean IsPending => IsDirectory && !IsComplete;

    /// <summary>是否已有统计结果</summary>
    public Boolean HasStats => Volatile.Read(ref _hasStats) != 0;

    /// <summary>上次扫描缓存的大小（字节）</summary>
    public Int64 CachedSize => Interlocked.Read(ref _cachedSize);

    /// <summary>上次扫描缓存的文件数</summary>
    public Int64 CachedFileCount => Interlocked.Read(ref _cachedFileCount);

    /// <summary>上次扫描缓存的子目录数</summary>
    public Int64 CachedDirCount => Interlocked.Read(ref _cachedDirCount);

    /// <summary>是否存在上次扫描的缓存结果</summary>
    public Boolean HasCache => Volatile.Read(ref _hasCache) != 0;

    /// <summary>是否正在用缓存值等待复核</summary>
    public Boolean IsCachePending => IsPending && HasCache && Size <= 0;

    /// <summary>展示用大小：未完成时取缓存与实时值的较大者，完成后以实时值为准</summary>
    public Int64 DisplaySize
    {
        get
        {
            var size = Size;
            if (!IsDirectory || IsComplete) return size;

            var cached = CachedSize;
            return cached > size ? cached : size;
        }
    }

    /// <summary>展示用文件数：复核期间取缓存值与实时值的较大者</summary>
    public Int64 DisplayFileCount => !IsComplete && HasCache && CachedFileCount > FileCount ? CachedFileCount : FileCount;

    /// <summary>展示用子目录数：复核期间取缓存值与实时值的较大者</summary>
    public Int64 DisplayDirCount => !IsComplete && HasCache && CachedDirCount > DirCount ? CachedDirCount : DirCount;

    /// <summary>子目录</summary>
    public IReadOnlyList<DiskNode> Children => Volatile.Read(ref _children) ?? [];

    /// <summary>当前层的文件（仅在显示层物化）</summary>
    public IReadOnlyList<DiskNode> Files => Volatile.Read(ref _files) ?? [];

    /// <summary>待完成的子目录数，用于自底向上标记完成</summary>
    internal Int32 PendingChildren => Volatile.Read(ref _pending);

    /// <summary>主导文件类型</summary>
    public FileCategory DominantCategory
    {
        get
        {
            var best = FileCategory.Other;
            var max = 0L;
            for (var i = 0; i < _categories.Length; i++)
            {
                var value = Interlocked.Read(ref _categories[i]);
                if (value > max)
                {
                    max = value;
                    best = (FileCategory)i;
                }
            }

            if (max <= 0 && HasCache)
            {
                for (var i = 0; i < _cachedCategories.Length; i++)
                {
                    var value = Interlocked.Read(ref _cachedCategories[i]);
                    if (value > max)
                    {
                        max = value;
                        best = (FileCategory)i;
                    }
                }
            }

            return max > 0 ? best : FileCategory.Other;
        }
    }
    #endregion

    #region 构造
    private DiskNode(String name, String path, DiskNode? parent, Boolean isDirectory, Boolean isGroup)
    {
        Name = name;
        FullPath = path;
        Parent = parent;
        IsDirectory = isDirectory;
        IsGroup = isGroup;
    }

    /// <summary>创建目录节点</summary>
    /// <param name="name">名称</param>
    /// <param name="path">完整路径</param>
    /// <param name="parent">父节点</param>
    /// <param name="isGroup">是否为虚拟分组（“此电脑”），分组不参与扫描</param>
    public static DiskNode CreateDirectory(String name, String path, DiskNode? parent, Boolean isGroup = false) => new(name, path, parent, true, isGroup);

    /// <summary>创建文件节点（仅用于当前显示层）</summary>
    /// <param name="name">名称</param>
    /// <param name="path">完整路径</param>
    /// <param name="size">文件大小</param>
    /// <param name="category">文件类型</param>
    /// <param name="parent">父目录，删除后需要从父级扣减统计</param>
    public static DiskNode CreateFile(String name, String path, Int64 size, FileCategory category, DiskNode? parent = null)
    {
        var node = new DiskNode(name, path, parent, false, false);
        node._ownSize = size;
        node._size = size;
        node._fileCount = 1;
        node._categories[(Int32)category] = size;
        node._isLoaded = 1;
        node._complete = 1;
        node._hasStats = 1;
        return node;
    }

    /// <summary>创建磁盘卷节点</summary>
    /// <param name="drive">驱动器信息</param>
    /// <param name="parent">父节点</param>
    public static DiskNode CreateVolume(FolderDrive drive, DiskNode? parent)
    {
        var letter = drive.Root.Length > 0 ? drive.Root[..1].ToUpperInvariant() : "";
        var name = drive.Label.IsNullOrEmpty() ? drive.Root : $"{drive.Label} ({drive.Root})";
        var used = drive.TotalSize > 0 ? Math.Max(0, drive.TotalSize - drive.FreeSpace) : 0;

        var node = new DiskNode(name, drive.Root, parent, true, false)
        {
            IsVolume = true,
            VolumeLabel = drive.Label,
            DriveLetter = letter,
            IsReady = drive.IsReady,
        };
        node.UpdateVolumeUsage(drive.TotalSize, used, drive.FreeSpace);
        return node;
    }

    /// <summary>更新卷容量与可用空间（清理后刷新）</summary>
    /// <param name="total">总容量</param>
    /// <param name="used">已用空间</param>
    /// <param name="free">可用空间</param>
    internal void UpdateVolumeUsage(Int64 total, Int64 used, Int64 free)
    {
        Interlocked.Exchange(ref _totalCapacity, total);
        Interlocked.Exchange(ref _usedSize, used);
        Interlocked.Exchange(ref _freeSpace, free);
    }
    #endregion

    #region 统计
    /// <summary>累加一批文件的统计并向上传播</summary>
    /// <param name="size">总字节数</param>
    /// <param name="files">文件数</param>
    /// <param name="categories">各分类字节数，可为空</param>
    internal void AddStats(Int64 size, Int64 files, Int64[]? categories)
    {
        if (size == 0 && files == 0) return;

        for (var node = this; node != null; node = node.Parent)
        {
            if (size != 0) Interlocked.Add(ref node._size, size);
            if (files != 0) Interlocked.Add(ref node._fileCount, files);
            if (categories != null)
            {
                for (var i = 0; i < categories.Length; i++)
                {
                    if (categories[i] != 0) Interlocked.Add(ref node._categories[i], categories[i]);
                }
            }

            if (ReferenceEquals(node, this) && size != 0) Interlocked.Add(ref node._ownSize, size);
        }
    }

    /// <summary>累加子目录数并向上传播</summary>
    /// <param name="count">新增子目录数</param>
    internal void AddDirectoryCount(Int32 count)
    {
        if (count == 0) return;

        for (var node = this; node != null; node = node.Parent)
        {
            Interlocked.Add(ref node._dirCount, count);
        }
    }

    /// <summary>取某分类的已统计字节数</summary>
    /// <param name="category">分类</param>
    /// <returns>字节数</returns>
    public Int64 GetCategorySize(FileCategory category) => Interlocked.Read(ref _categories[(Int32)category]);

    /// <summary>写入上次扫描的缓存结果；不改变实时统计，供首次显示使用</summary>
    /// <param name="size">大小（字节）</param>
    /// <param name="files">文件数</param>
    /// <param name="dirs">子目录数</param>
    /// <param name="categories">各分类字节数，可为空</param>
    public void ApplyCacheHint(Int64 size, Int64 files, Int64 dirs, Int64[]? categories)
    {
        Interlocked.Exchange(ref _cachedSize, Math.Max(0, size));
        Interlocked.Exchange(ref _cachedFileCount, Math.Max(0, files));
        Interlocked.Exchange(ref _cachedDirCount, Math.Max(0, dirs));
        for (var i = 0; i < _cachedCategories.Length; i++)
        {
            var value = categories != null && i < categories.Length ? categories[i] : 0;
            Interlocked.Exchange(ref _cachedCategories[i], value);
        }

        Volatile.Write(ref _hasCache, 1);
    }

    /// <summary>读取缓存中的各类别字节数</summary>
    /// <returns>长度等于分类数的数组</returns>
    public Int64[] GetCachedCategorySizes()
    {
        var result = new Int64[_cachedCategories.Length];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Interlocked.Read(ref _cachedCategories[i]);
        }

        return result;
    }

    /// <summary>读取展示用各分类字节数：实时值优先，尚未算出时回退缓存</summary>
    /// <returns>长度等于分类数的数组</returns>
    public Int64[] GetDisplayCategorySizes()
    {
        var real = GetCategorySizes();
        if (HasCache && !IsComplete && CachedSize > Size)
        {
            // 复核尚未达到上次总量时，缓存分类更接近整体构成
            var cached = GetCachedCategorySizes();
            for (var i = 0; i < cached.Length; i++)
            {
                if (cached[i] > 0) return cached;
            }
        }

        for (var i = 0; i < real.Length; i++)
        {
            if (real[i] > 0) return real;
        }

        return HasCache && !IsComplete ? GetCachedCategorySizes() : real;
    }

    /// <summary>读取各类别字节数快照</summary>
    /// <returns>长度等于分类数的数组</returns>
    public Int64[] GetCategorySizes()
    {
        var result = new Int64[_categories.Length];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Interlocked.Read(ref _categories[i]);
        }

        return result;
    }

    /// <summary>标记本层已枚举并入统计</summary>
    /// <param name="files">文件节点，未物化时为 null</param>
    /// <param name="children">子目录节点</param>
    internal void SetLevel(List<DiskNode>? files, List<DiskNode>? children)
    {
        Volatile.Write(ref _files, files);
        Volatile.Write(ref _children, children);
        Volatile.Write(ref _isLoaded, 1);
    }

    /// <summary>标记本层统计已计入，返回是否首次</summary>
    /// <returns>首次标记返回 true</returns>
    internal Boolean MarkStats() => Interlocked.Exchange(ref _hasStats, 1) == 0;

    /// <summary>标记子树完成；实时统计已可信，缓存提示随之失效</summary>
    internal void MarkComplete()
    {
        Volatile.Write(ref _complete, 1);
        Volatile.Write(ref _hasCache, 0);
    }

    /// <summary>设置待完成子目录数</summary>
    /// <param name="count">数量</param>
    internal void SetPending(Int32 count) => Volatile.Write(ref _pending, count);

    /// <summary>子目录完成一个，返回是否全部完成</summary>
    /// <returns>全部完成返回 true</returns>
    internal Boolean ChildDone() => Interlocked.Decrement(ref _pending) <= 0;

    /// <summary>从父节点移除自己，并把已知统计从祖先链上扣减</summary>
    /// <returns>是否找到并移除</returns>
    internal Boolean RemoveFromParent()
    {
        var parent = Parent;
        if (parent == null) return false;

        if (IsDirectory)
        {
            var children = parent._children;
            if (children == null) return false;

            var next = new List<DiskNode>(children.Count);
            var found = false;
            foreach (var child in children)
            {
                if (ReferenceEquals(child, this)) found = true;
                else next.Add(child);
            }

            if (!found) return false;
            Volatile.Write(ref parent._children, next);
        }
        else
        {
            var files = parent._files;
            if (files == null) return false;

            var next = new List<DiskNode>(files.Count);
            var found = false;
            foreach (var file in files)
            {
                if (ReferenceEquals(file, this)) found = true;
                else next.Add(file);
            }

            if (!found) return false;
            Volatile.Write(ref parent._files, next);
        }

        var dirs = IsDirectory ? DirCount + 1 : 0;
        // 目录的直接文件大小只记在目录自身，不会累加到父级 OwnSize；文件才需要扣父级 OwnSize
        var ownSize = IsDirectory ? 0 : OwnSize;
        parent.SubtractStats(Size, FileCount, dirs, GetCategorySizes(), ownSize);
        return true;
    }

    private void SubtractStats(Int64 size, Int64 files, Int64 dirs, Int64[] categories, Int64 ownSize)
    {
        for (var node = this; node != null; node = node.Parent)
        {
            if (size != 0) Interlocked.Add(ref node._size, -size);
            if (files != 0) Interlocked.Add(ref node._fileCount, -files);
            if (dirs != 0) Interlocked.Add(ref node._dirCount, -dirs);
            for (var i = 0; i < categories.Length; i++)
            {
                if (categories[i] != 0) Interlocked.Add(ref node._categories[i], -categories[i]);
            }

            if (ReferenceEquals(node, this) && ownSize != 0) Interlocked.Add(ref node._ownSize, -ownSize);
        }
    }

    /// <summary>清空统计与子节点，用于重新扫描</summary>
    internal void ResetStats()
    {
        var size = Interlocked.Exchange(ref _size, 0);
        var files = Interlocked.Exchange(ref _fileCount, 0);
        var dirs = Interlocked.Exchange(ref _dirCount, 0);
        Interlocked.Exchange(ref _ownSize, 0);
        Volatile.Write(ref _isLoaded, 0);
        Volatile.Write(ref _complete, 0);
        Volatile.Write(ref _hasStats, 0);
        Volatile.Write(ref _pending, 0);
        Volatile.Write(ref _children, (List<DiskNode>?)null);
        Volatile.Write(ref _files, (List<DiskNode>?)null);

        var categories = new Int64[_categories.Length];
        for (var i = 0; i < categories.Length; i++)
        {
            categories[i] = Interlocked.Exchange(ref _categories[i], 0);
        }

        for (var node = Parent; node != null; node = node.Parent)
        {
            if (size != 0) Interlocked.Add(ref node._size, -size);
            if (files != 0) Interlocked.Add(ref node._fileCount, -files);
            if (dirs != 0) Interlocked.Add(ref node._dirCount, -dirs);
            for (var i = 0; i < categories.Length; i++)
            {
                if (categories[i] != 0) Interlocked.Add(ref node._categories[i], -categories[i]);
            }
        }
    }
    #endregion
}
