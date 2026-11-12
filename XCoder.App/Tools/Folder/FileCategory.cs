using System;
using System.Collections.Generic;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>文件类型分类</summary>
public enum FileCategory
{
    /// <summary>其他</summary>
    Other = 0,

    /// <summary>视频</summary>
    Video = 1,

    /// <summary>图片</summary>
    Image = 2,

    /// <summary>代码与工程</summary>
    Code = 3,

    /// <summary>文档</summary>
    Document = 4,

    /// <summary>压缩包与镜像</summary>
    Archive = 5,

    /// <summary>音频</summary>
    Audio = 6,

    /// <summary>系统与可执行文件</summary>
    System = 7,
}

/// <summary>文件类型分类辅助</summary>
public static class FileCategoryHelper
{
    /// <summary>分类总数</summary>
    public const Int32 Count = 8;

    private static readonly Dictionary<String, FileCategory> _map = Build();

    /// <summary>按扩展名（含点，大小写不敏感）取分类</summary>
    /// <param name="extension">扩展名，如 .mp4；可为空</param>
    /// <returns>文件类型分类</returns>
    public static FileCategory FromExtension(String? extension)
    {
        if (String.IsNullOrEmpty(extension)) return FileCategory.Other;

        return _map.TryGetValue(extension, out var category) ? category : FileCategory.Other;
    }

    /// <summary>取分类中文名称</summary>
    /// <param name="category">分类</param>
    /// <returns>中文名称</returns>
    public static String GetName(FileCategory category) => category switch
    {
        FileCategory.Video => "视频",
        FileCategory.Image => "图片",
        FileCategory.Code => "代码/工程",
        FileCategory.Document => "文档",
        FileCategory.Archive => "压缩/包",
        FileCategory.Audio => "音频",
        FileCategory.System => "系统",
        _ => "其他",
    };

    /// <summary>取分类对应的主题颜色资源键</summary>
    /// <param name="category">分类</param>
    /// <returns>资源键名</returns>
    public static String GetColorKey(FileCategory category) => category switch
    {
        FileCategory.Video => "TileVideoColor",
        FileCategory.Image => "TileImageColor",
        FileCategory.Code => "TileCodeColor",
        FileCategory.Document => "TileDocumentColor",
        FileCategory.Archive => "TileArchiveColor",
        FileCategory.Audio => "TileAudioColor",
        FileCategory.System => "TileSystemColor",
        _ => "TileOtherColor",
    };

    private static Dictionary<String, FileCategory> Build()
    {
        var map = new Dictionary<String, FileCategory>(StringComparer.OrdinalIgnoreCase);

        Add(map, FileCategory.Video,
            ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".flv", ".webm", ".m4v", ".mpg", ".mpeg",
            ".ts", ".m2ts", ".rmvb", ".3gp", ".vob", ".ogv", ".asf");

        Add(map, FileCategory.Image,
            ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tif", ".tiff", ".raw", ".cr2",
            ".nef", ".arw", ".dng", ".heic", ".heif", ".svg", ".ico", ".psd", ".ai", ".eps", ".wmf");

        Add(map, FileCategory.Code,
            ".cs", ".vb", ".fs", ".js", ".mjs", ".cjs", ".ts", ".tsx", ".jsx", ".vue", ".svelte",
            ".java", ".kt", ".kts", ".scala", ".py", ".rb", ".php", ".go", ".rs", ".swift", ".m",
            ".c", ".h", ".cc", ".cpp", ".cxx", ".hpp", ".cshtml", ".razor", ".xaml", ".axaml",
            ".html", ".htm", ".css", ".scss", ".sass", ".less", ".sh", ".bash", ".ps1", ".psm1",
            ".bat", ".cmd", ".sql", ".json", ".jsonc", ".xml", ".yml", ".yaml", ".toml", ".ini",
            ".config", ".props", ".targets", ".sln", ".csproj", ".vbproj", ".fsproj", ".vcxproj",
            ".gradle", ".cmake", ".mk", ".dockerfile", ".proto", ".graphql", ".ipynb");

        Add(map, FileCategory.Document,
            ".doc", ".docx", ".xls", ".xlsx", ".xlsm", ".ppt", ".pptx", ".pdf", ".txt", ".log",
            ".rtf", ".odt", ".ods", ".odp", ".md", ".epub", ".mobi", ".chm", ".csv", ".tsv",
            ".pages", ".numbers", ".key", ".one", ".vsdx");

        Add(map, FileCategory.Archive,
            ".zip", ".rar", ".7z", ".tar", ".gz", ".tgz", ".bz2", ".xz", ".zst", ".iso", ".img",
            ".cab", ".msi", ".msix", ".appx", ".dmg", ".pkg", ".deb", ".rpm", ".apk", ".ipa",
            ".jar", ".war", ".vhd", ".vhdx", ".vmdk", ".vdi", ".bak", ".pak", ".vpk", ".arc",
            ".lz", ".lz4", ".snappy");

        Add(map, FileCategory.Audio,
            ".mp3", ".wav", ".flac", ".aac", ".ogg", ".oga", ".wma", ".m4a", ".ape", ".opus",
            ".aiff", ".aif", ".mid", ".midi", ".amr", ".mka");

        Add(map, FileCategory.System,
            ".dll", ".exe", ".sys", ".drv", ".mui", ".ocx", ".cpl", ".scr", ".com", ".pdb",
            ".lib", ".obj", ".o", ".a", ".so", ".dylib", ".tlb", ".nupkg", ".snupkg",
            ".cat", ".inf", ".manifest", ".etl", ".dmp", ".evtx", ".reg");

        Add(map, FileCategory.Other,
            ".lnk", ".url", ".tmp", ".temp", ".cache", ".lock", ".dat", ".db", ".sqlite",
            ".sqlite3", ".mdb", ".accdb", ".bin", ".hex", ".srec");

        return map;
    }

    private static void Add(Dictionary<String, FileCategory> map, FileCategory category, params String[] extensions)
    {
        foreach (var item in extensions)
        {
            map[item] = category;
        }
    }
}
