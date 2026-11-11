using System;
using System.ComponentModel;
using System.IO;
using NewLife.XCoder.Tools.Folder;

namespace XCoder.App.Tests;

/// <summary>文件夹统计测试</summary>
public class FolderScannerTests
{
    [Fact]
    [DisplayName("统计文件数、目录数与总大小")]
    public void Scan_TempTree_CountsCorrectly()
    {
        var root = CreateTempTree();
        try
        {
            var result = FolderScanner.Scan(root);

            Assert.Equal(3, result.TotalFiles);
            Assert.Equal(2, result.TotalDirectories);
            Assert.Equal(175, result.TotalSize);
            Assert.Equal(root, result.Root);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    [DisplayName("扩展名按大小排序并包含无扩展名分组")]
    public void Scan_Extensions_Sorted()
    {
        var root = CreateTempTree();
        try
        {
            var result = FolderScanner.Scan(root);

            Assert.NotEmpty(result.Extensions);
            Assert.Equal(".txt", result.Extensions[0].Extension);
            Assert.Equal(100, result.Extensions[0].Size);

            for (var i = 1; i < result.Extensions.Count; i++)
            {
                Assert.True(result.Extensions[i - 1].Size >= result.Extensions[i].Size);
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    [DisplayName("最大文件按大小倒序且数量受 top 限制")]
    public void Scan_LargestFiles_Limited()
    {
        var root = CreateTempTree();
        try
        {
            var result = FolderScanner.Scan(root, 2);

            Assert.Equal(2, result.LargestFiles.Count);
            Assert.Equal(100, result.LargestFiles[0].Size);
            Assert.EndsWith("a.txt", result.LargestFiles[0].Path);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    [DisplayName("路径不存在时抛出 DirectoryNotFoundException")]
    public void Scan_MissingPath_Throws()
    {
        var path = Path.Combine(Path.GetTempPath(), "xcoder-not-exists-" + Guid.NewGuid().ToString("N"));

        Assert.Throws<DirectoryNotFoundException>(() => FolderScanner.Scan(path));
    }

    [Fact]
    [DisplayName("空路径抛出 ArgumentException")]
    public void Scan_EmptyPath_Throws()
    {
        Assert.Throws<ArgumentException>(() => FolderScanner.Scan("   "));
    }

    [Theory]
    [DisplayName("字节数格式化")]
    [InlineData(0, "0 B")]
    [InlineData(512, "512 B")]
    [InlineData(1024, "1.00 KB")]
    [InlineData(1048576, "1.00 MB")]
    public void FormatSize_Works(Int64 size, String expected)
    {
        Assert.Equal(expected, FolderScanner.FormatSize(size));
    }

    [Fact]
    [DisplayName("导出 CSV 含概览、扩展名与最大文件三段")]
    public void ToCsv_ContainsSections()
    {
        var root = CreateTempTree();
        try
        {
            var result = FolderScanner.Scan(root);
            var csv = FolderScanner.ToCsv(result);

            Assert.Contains("概览,值", csv);
            Assert.Contains("扩展名,数量,字节数,大小", csv);
            Assert.Contains("文件,字节数,大小", csv);
            Assert.Contains(".txt", csv);
            Assert.Contains("1.00 MB", FolderScanner.ToCsv(new FolderStatResult(root, 0, 0, 1024 * 1024, [], [], 0)));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    [DisplayName("CSV 对含逗号与引号的路径做转义")]
    public void ToCsv_EscapesSpecialChars()
    {
        var result = new FolderStatResult("C:\\a,b", 1, 0, 10,
            [new ExtensionStat(".txt", 1, 10)],
            [new FileStat("C:\\a,\"b\".txt", 10)], 0);

        var csv = FolderScanner.ToCsv(result);

        Assert.Contains("\"C:\\a,b\"", csv);
        Assert.Contains("\"\"b\"\"", csv);
    }

    [Fact]
    [DisplayName("导出空结果抛出参数异常")]
    public void ToCsv_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => FolderScanner.ToCsv(null!));
    }

    private static String CreateTempTree()
    {
        var root = Path.Combine(Path.GetTempPath(), "xcoder-folder-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(Path.Combine(root, "sub"));
        Directory.CreateDirectory(Path.Combine(root, "empty"));

        File.WriteAllBytes(Path.Combine(root, "a.txt"), new Byte[100]);
        File.WriteAllBytes(Path.Combine(root, "b.log"), new Byte[50]);
        File.WriteAllBytes(Path.Combine(root, "sub", "c.bin"), new Byte[25]);

        return root;
    }
}
