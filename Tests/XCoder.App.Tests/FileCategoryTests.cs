using System;
using System.ComponentModel;
using NewLife.XCoder.Tools.Folder;

namespace XCoder.App.Tests;

/// <summary>文件分类测试</summary>
public class FileCategoryTests
{
    [Theory]
    [DisplayName("扩展名大小写不敏感地映射到分类")]
    [InlineData(".MP4", FileCategory.Video)]
    [InlineData(".mkv", FileCategory.Video)]
    [InlineData(".JPG", FileCategory.Image)]
    [InlineData(".png", FileCategory.Image)]
    [InlineData(".CS", FileCategory.Code)]
    [InlineData(".ts", FileCategory.Code)]
    [InlineData(".pdf", FileCategory.Document)]
    [InlineData(".docx", FileCategory.Document)]
    [InlineData(".7z", FileCategory.Archive)]
    [InlineData(".iso", FileCategory.Archive)]
    [InlineData(".flac", FileCategory.Audio)]
    [InlineData(".exe", FileCategory.System)]
    [InlineData(".dll", FileCategory.System)]
    [InlineData(".bin", FileCategory.Other)]
    [InlineData(".unknown-ext", FileCategory.Other)]
    [InlineData("", FileCategory.Other)]
    public void FromExtension_Maps(String extension, FileCategory expected)
    {
        Assert.Equal(expected, FileCategoryHelper.FromExtension(extension));
    }

    [Fact]
    [DisplayName("空扩展名归入其他")]
    public void FromExtension_Null_ReturnsOther()
    {
        Assert.Equal(FileCategory.Other, FileCategoryHelper.FromExtension(null));
    }

    [Fact]
    [DisplayName("每个分类都有名称与颜色键")]
    public void Categories_HaveNameAndColor()
    {
        for (var i = 0; i < FileCategoryHelper.Count; i++)
        {
            var category = (FileCategory)i;
            Assert.False(String.IsNullOrEmpty(FileCategoryHelper.GetName(category)));
            Assert.StartsWith("Tile", FileCategoryHelper.GetColorKey(category));
        }
    }
}
