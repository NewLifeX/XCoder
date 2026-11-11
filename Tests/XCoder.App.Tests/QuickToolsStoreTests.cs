using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using NewLife.XCoder.Services;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>快捷入口存取</summary>
public class QuickToolsStoreTests : IDisposable
{
    private readonly String _dir;
    private readonly String _old;

    public QuickToolsStoreTests()
    {
        _old = QuickToolsStore.FilePath;
        _dir = Path.Combine(Path.GetTempPath(), "xcoder-quick-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        QuickToolsStore.FilePath = Path.Combine(_dir, "quick.tools");
    }

    public void Dispose()
    {
        QuickToolsStore.FilePath = _old;
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    [Fact]
    [DisplayName("没有配置文件时回落到默认快捷入口")]
    public void Load_NoFile_ReturnsDefault()
    {
        var keys = QuickToolsStore.Load();

        Assert.Equal(QuickToolsStore.DefaultKeys.Count, keys.Count);
        Assert.Contains("sql", keys);
    }

    [Fact]
    [DisplayName("保存后能原样读回，且忽略注释与空行")]
    public void SaveAndLoad_RoundTrip()
    {
        QuickToolsStore.Save(["sql", "can", "md5"]);

        Assert.Equal(["sql", "can", "md5"], QuickToolsStore.Load());

        File.AppendAllText(QuickToolsStore.FilePath, "# 注释行\n\n");

        Assert.Equal(3, QuickToolsStore.Load().Count);
    }

    [Fact]
    [DisplayName("重复与空格输入被去重限长")]
    public void Save_DedupAndLimit()
    {
        var saved = QuickToolsStore.Save([" sql ", "sql", "", "can", "a1", "a2", "a3", "a4", "a5", "a6", "a7", "a8"]);

        Assert.Equal("sql", saved[0]);
        Assert.Equal(QuickToolsStore.MaxCount, saved.Count);
        Assert.Single(saved.Where(e => e == "sql"));
        Assert.DoesNotContain("", saved);
    }

    [Fact]
    [DisplayName("恢复默认会删掉自定义配置")]
    public void Reset_RemovesFile()
    {
        QuickToolsStore.Save(["can"]);
        Assert.True(File.Exists(QuickToolsStore.FilePath));

        QuickToolsStore.Reset();

        Assert.False(File.Exists(QuickToolsStore.FilePath));
        Assert.Equal(QuickToolsStore.DefaultKeys.Count, QuickToolsStore.Load().Count);
    }

    [Fact]
    [DisplayName("逗号/中文逗号/空格混排都能拆分")]
    public void Split_MixedSeparators()
    {
        var keys = QuickToolsStore.Split("sql，can md5;folder、gps");

        Assert.Equal(["sql", "can", "md5", "folder", "gps"], keys);
    }

    [Fact]
    [DisplayName("损坏内容不抛异常，返回空清单")]
    public void Parse_Null_ReturnsEmpty()
    {
        Assert.Empty(QuickToolsStore.Parse(null));
        Assert.Empty(QuickToolsStore.Parse("   "));
    }
}
