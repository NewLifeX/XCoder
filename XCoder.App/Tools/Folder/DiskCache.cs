using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NewLife;
using NewLife.XCoder.Services;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>目录大小缓存：按卷保存的紧凑快照，供进入目录时立即显示</summary>
/// <remarks>
/// 缓存只保存目录聚合值，不保存文件条目；文件在进入目录时即时枚举，成本很低。
/// 采用带魔数与版本号的二进制格式，先写临时文件再原子替换，避免进程中断留下半截文件。
/// 不使用 CsvFile：CSV 缺少版本与原子写语义，十万级目录的体积与解析成本也明显更高；
/// CSV 继续只用于用户导出。缓存是“上次扫描结果”，进入目录后仍会在后台重新统计并覆盖，因此不需要文件监控。
/// </remarks>
public sealed class DiskCache
{
    private const Byte Magic0 = (Byte)'X';
    private const Byte Magic1 = (Byte)'C';
    private const Byte Magic2 = (Byte)'D';
    private const Byte Magic3 = (Byte)'X';
    private const Int32 Version = 1;
    private const Int32 MaxEntries = 10_000_000;

    private static readonly StringComparison _comparison = OperatingSystem.IsLinux()
        ? StringComparison.Ordinal
        : StringComparison.OrdinalIgnoreCase;

    private static readonly StringComparer _comparer = OperatingSystem.IsLinux()
        ? StringComparer.Ordinal
        : StringComparer.OrdinalIgnoreCase;

    private readonly Object _lock = new();
    private readonly Dictionary<String, CachedDirectory> _entries;

    /// <summary>缓存根路径（通常是卷根或用户选择的目录）</summary>
    public String Root { get; }

    /// <summary>缓存文件完整路径</summary>
    public String FilePath { get; }

    /// <summary>缓存条目数</summary>
    public Int32 Count
    {
        get { lock (_lock) return _entries.Count; }
    }

    /// <summary>默认缓存目录</summary>
    public static String DefaultDirectory => Path.Combine(AppPaths.CacheDirectory, "folder-index");

    /// <summary>实例化缓存</summary>
    /// <param name="root">缓存根路径</param>
    /// <param name="filePath">缓存文件路径</param>
    public DiskCache(String root, String filePath)
    {
        Root = Normalize(root);
        FilePath = filePath;
        _entries = new Dictionary<String, CachedDirectory>(_comparer);
    }

    /// <summary>加载指定根的缓存；文件不存在或损坏时返回空缓存</summary>
    /// <param name="root">缓存根路径</param>
    /// <param name="directory">缓存目录，为空时使用默认目录</param>
    /// <returns>缓存实例</returns>
    public static DiskCache Load(String root, String? directory = null)
    {
        var cache = new DiskCache(root, GetFilePath(root, directory));
        cache.Read();
        return cache;
    }

    /// <summary>读取一条缓存</summary>
    /// <param name="path">目录完整路径</param>
    /// <param name="entry">缓存条目</param>
    /// <returns>是否存在</returns>
    public Boolean TryGet(String path, out CachedDirectory entry)
    {
        lock (_lock)
        {
            if (_entries.TryGetValue(Normalize(path), out var value))
            {
                entry = value;
                return true;
            }
        }

        entry = null!;
        return false;
    }

    /// <summary>写入一条缓存</summary>
    /// <param name="entry">缓存条目</param>
    public void Set(CachedDirectory entry)
    {
        if (entry == null || entry.Path.IsNullOrEmpty()) return;

        var path = Normalize(entry.Path);
        lock (_lock)
        {
            _entries[path] = entry with { Path = path };
        }
    }

    /// <summary>写入一条缓存</summary>
    /// <param name="path">目录完整路径</param>
    /// <param name="size">大小（字节）</param>
    /// <param name="files">文件数</param>
    /// <param name="dirs">子目录数</param>
    /// <param name="categories">各分类字节数，可为空</param>
    /// <param name="complete">子树是否统计完成</param>
    public void Set(String path, Int64 size, Int64 files, Int64 dirs, Int64[]? categories, Boolean complete)
        => Set(new CachedDirectory(path, size, files, dirs, categories ?? [], complete));

    /// <summary>删除某目录及其全部后代缓存</summary>
    /// <param name="path">目录完整路径</param>
    public void RemoveSubtree(String path)
    {
        if (path.IsNullOrEmpty()) return;

        var key = Normalize(path);
        lock (_lock)
        {
            var remove = _entries.Keys.Where(k => IsSameOrChild(k, key)).ToList();
            foreach (var item in remove)
            {
                _entries.Remove(item);
            }
        }
    }

    /// <summary>把增量同步到祖先目录，保持缓存聚合值一致</summary>
    /// <param name="path">发生变化的目录完整路径</param>
    /// <param name="sizeDelta">大小增量</param>
    /// <param name="fileDelta">文件数增量</param>
    /// <param name="dirDelta">目录数增量</param>
    /// <param name="categoryDeltas">各分类增量，可为空</param>
    public void AdjustAncestors(String path, Int64 sizeDelta, Int64 fileDelta, Int64 dirDelta, Int64[]? categoryDeltas)
    {
        if (path.IsNullOrEmpty()) return;

        var key = Normalize(path);
        var root = Root;
        var parent = Path.GetDirectoryName(key);
        lock (_lock)
        {
            while (!parent.IsNullOrEmpty() && IsSameOrChild(parent!, root))
            {
                if (_entries.TryGetValue(parent!, out var entry))
                {
                    var categories = entry.Categories;
                    if (categoryDeltas != null && categoryDeltas.Length > 0)
                    {
                        categories = (Int64[])entry.Categories.Clone();
                        for (var i = 0; i < categories.Length && i < categoryDeltas.Length; i++)
                        {
                            categories[i] = Math.Max(0, categories[i] + categoryDeltas[i]);
                        }
                    }

                    _entries[parent!] = entry with
                    {
                        Size = Math.Max(0, entry.Size + sizeDelta),
                        FileCount = Math.Max(0, entry.FileCount + fileDelta),
                        DirCount = Math.Max(0, entry.DirCount + dirDelta),
                        Categories = categories,
                    };
                }

                if (String.Equals(parent, root, _comparison)) break;
                parent = Path.GetDirectoryName(parent!);
            }
        }
    }

    /// <summary>保存缓存；先写临时文件再原子替换</summary>
    public void Save()
    {
        List<CachedDirectory> snapshot;
        lock (_lock)
        {
            snapshot = _entries.Values.ToList();
        }

        var dir = Path.GetDirectoryName(FilePath);
        if (!dir.IsNullOrEmpty()) Directory.CreateDirectory(dir!);

        var items = new List<(CachedDirectory Entry, String Relative)>(snapshot.Count);
        foreach (var entry in snapshot)
        {
            var relative = RelativePath(entry.Path);
            if (relative != null) items.Add((entry, relative));
        }

        var temp = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 64 * 1024))
            using (var writer = new BinaryWriter(stream, new UTF8Encoding(false)))
            {
                writer.Write(Magic0);
                writer.Write(Magic1);
                writer.Write(Magic2);
                writer.Write(Magic3);
                writer.Write(Version);
                writer.Write(Root);
                writer.Write(DateTime.UtcNow.Ticks);
                writer.Write(items.Count);

                foreach (var item in items.OrderBy(e => e.Entry.Path, StringComparer.Ordinal))
                {
                    var entry = item.Entry;
                    writer.Write(item.Relative);
                    writer.Write(entry.Size);
                    writer.Write(entry.FileCount);
                    writer.Write(entry.DirCount);
                    writer.Write((Byte)(entry.Complete ? 1 : 0));
                    for (var i = 0; i < FileCategoryHelper.Count; i++)
                    {
                        writer.Write(entry.Categories != null && i < entry.Categories.Length ? entry.Categories[i] : 0);
                    }
                }
            }

            File.Move(temp, FilePath, true);
        }
        catch
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            throw;
        }
    }

    /// <summary>读取缓存文件；失败时保留空集合并返回 false</summary>
    /// <returns>是否成功读取到至少一条记录或空快照</returns>
    public Boolean Read()
    {
        if (FilePath.IsNullOrEmpty() || !File.Exists(FilePath)) return false;

        Dictionary<String, CachedDirectory>? loaded = null;
        try
        {
            using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = new BinaryReader(stream, Encoding.UTF8);
            if (reader.ReadByte() != Magic0 || reader.ReadByte() != Magic1 ||
                reader.ReadByte() != Magic2 || reader.ReadByte() != Magic3) return false;
            if (reader.ReadInt32() != Version) return false;

            var root = Normalize(reader.ReadString());
            if (!String.Equals(root, Root, _comparison)) return false;

            _ = reader.ReadInt64();
            var count = reader.ReadInt32();
            if (count < 0 || count > MaxEntries) return false;

            loaded = new Dictionary<String, CachedDirectory>(count, _comparer);
            for (var i = 0; i < count; i++)
            {
                var relative = reader.ReadString();
                var size = reader.ReadInt64();
                var files = reader.ReadInt64();
                var dirs = reader.ReadInt64();
                var complete = reader.ReadByte() != 0;
                var categories = new Int64[FileCategoryHelper.Count];
                for (var j = 0; j < categories.Length; j++)
                {
                    categories[j] = reader.ReadInt64();
                }

                var path = relative is "." or "" ? root : Normalize(Path.Combine(root, relative));
                loaded[path] = new CachedDirectory(path, size, files, dirs, categories, complete);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or EndOfStreamException or InvalidDataException or ArgumentException or NotSupportedException)
        {
            return false;
        }

        if (loaded == null) return false;

        lock (_lock)
        {
            _entries.Clear();
            foreach (var item in loaded)
            {
                _entries[item.Key] = item.Value;
            }
        }

        return true;
    }

    /// <summary>计算某根的缓存文件路径</summary>
    /// <param name="root">缓存根路径</param>
    /// <param name="directory">缓存目录，为空时使用默认目录</param>
    /// <returns>缓存文件完整路径</returns>
    public static String GetFilePath(String root, String? directory = null)
    {
        var normalized = Normalize(root);
        var trimmed = normalized.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var name = Path.GetFileName(trimmed);
        if (name.IsNullOrEmpty()) name = trimmed.Replace(":", "").Replace(Path.DirectorySeparatorChar.ToString(), "").Replace(Path.AltDirectorySeparatorChar.ToString(), "");
        if (name.IsNullOrEmpty()) name = "root";

        var safe = new StringBuilder(name.Length);
        foreach (var ch in name)
        {
            safe.Append(Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch);
        }

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)))[..8];
        return Path.Combine(directory ?? DefaultDirectory, $"{safe}-{hash}.xcdx");
    }

    /// <summary>判断路径是否位于某根之下（含根本身）</summary>
    /// <param name="root">根路径</param>
    /// <param name="path">待判断路径</param>
    /// <returns>是否位于根之下</returns>
    public static Boolean IsUnder(String root, String path)
    {
        if (root.IsNullOrEmpty() || path.IsNullOrEmpty()) return false;

        try
        {
            return IsSameOrChild(Normalize(path), Normalize(root));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
        {
            return false;
        }
    }

    /// <summary>规范化路径：去掉末尾分隔符（根路径除外）</summary>
    /// <param name="path">原始路径</param>
    /// <returns>规范化路径</returns>
    public static String Normalize(String path)
    {
        if (path.IsNullOrEmpty()) return "";

        var full = Path.GetFullPath(path);
        var root = Path.GetPathRoot(full) ?? "";
        if (full.Length > root.Length)
            full = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        return full;
    }

    private String? RelativePath(String path)
    {
        if (String.Equals(path, Root, _comparison)) return ".";

        var relative = Path.GetRelativePath(Root, path);
        if (relative is "." or "") return ".";
        if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative)) return null;

        return relative;
    }

    private static Boolean IsSameOrChild(String path, String parent)
    {
        if (String.Equals(path, parent, _comparison)) return true;

        var prefix = parent.EndsWith(Path.DirectorySeparatorChar) || parent.EndsWith(Path.AltDirectorySeparatorChar)
            ? parent
            : parent + Path.DirectorySeparatorChar;
        return path.StartsWith(prefix, _comparison);
    }
}

/// <summary>缓存中的目录聚合值</summary>
/// <param name="Path">目录完整路径</param>
/// <param name="Size">聚合大小（字节）</param>
/// <param name="FileCount">文件数</param>
/// <param name="DirCount">后代目录数</param>
/// <param name="Categories">各分类字节数</param>
/// <param name="Complete">子树是否统计完成</param>
public sealed record CachedDirectory(
    String Path,
    Int64 Size,
    Int64 FileCount,
    Int64 DirCount,
    Int64[] Categories,
    Boolean Complete);
