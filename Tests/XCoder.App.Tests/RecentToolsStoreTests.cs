using System;
using System.ComponentModel;
using System.IO;
using NewLife.XCoder.Services;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>最近使用工具测试</summary>
public class RecentToolsStoreTests
{
    private static String UseTempFile()
    {
        var path = Path.Combine(Path.GetTempPath(), "xcoder-recent-" + Guid.NewGuid().ToString("N") + ".tools");
        RecentToolsStore.FilePath = path;

        return path;
    }

    [Fact]
    [DisplayName("首次使用写入一条记录")]
    public void Push_First()
    {
        var path = UseTempFile();
        try
        {
            var list = RecentToolsStore.Push("sql");

            Assert.Single(list);
            Assert.Equal("sql", list[0]);
            Assert.True(File.Exists(path));
        }
        finally
        {
            RecentToolsStore.Clear();
        }
    }

    [Fact]
    [DisplayName("重复使用同一工具会提到最前且不重复")]
    public void Push_Deduplicates()
    {
        var path = UseTempFile();
        try
        {
            RecentToolsStore.Push("sql");
            RecentToolsStore.Push("can");
            var list = RecentToolsStore.Push("sql");

            Assert.Equal(2, list.Count);
            Assert.Equal("sql", list[0]);
            Assert.Equal("can", list[1]);
            Assert.Equal(2, File.ReadAllLines(path).Length);
        }
        finally
        {
            RecentToolsStore.Clear();
        }
    }

    [Fact]
    [DisplayName("超过上限时丢弃最旧记录")]
    public void Push_LimitCount()
    {
        UseTempFile();
        try
        {
            for (var i = 0; i < RecentToolsStore.MaxCount + 4; i++)
            {
                RecentToolsStore.Push("tool" + i);
            }

            var list = RecentToolsStore.Load();

            Assert.Equal(RecentToolsStore.MaxCount, list.Count);
            Assert.Equal("tool" + (RecentToolsStore.MaxCount + 3), list[0]);
        }
        finally
        {
            RecentToolsStore.Clear();
        }
    }

    [Fact]
    [DisplayName("空键不写入，Clrea 后列表为空")]
    public void Push_EmptyKey()
    {
        UseTempFile();
        try
        {
            Assert.Empty(RecentToolsStore.Push(""));
            Assert.Empty(RecentToolsStore.Push(null!));

            RecentToolsStore.Push("sql");
            RecentToolsStore.Clear();

            Assert.Empty(RecentToolsStore.Load());
        }
        finally
        {
            RecentToolsStore.Clear();
        }
    }

    [Theory]
    [DisplayName("解析文本时去空行、去注释、去重、限长")]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("sql\n\n# 注释\ncan", 2)]
    [InlineData("sql\nsql\ncan", 2)]
    public void Parse_Works(String? text, Int32 expected)
    {
        Assert.Equal(expected, RecentToolsStore.Parse(text).Count);
    }
}
