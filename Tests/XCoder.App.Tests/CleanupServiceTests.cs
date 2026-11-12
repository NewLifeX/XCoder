using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NewLife.XCoder.Tools.Folder;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>磁盘清理服务测试：只清理临时测试目录，不触碰真实回收站</summary>
public class CleanupServiceTests : IDisposable
{
    private readonly String _root = Path.Combine(Path.GetTempPath(), "xcoder-cleanup-test-" + Guid.NewGuid().ToString("N"));

    public CleanupServiceTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { if (Directory.Exists(_root)) Directory.Delete(_root, true); } catch { }
    }

    [Fact]
    [DisplayName("可清理项包含回收站与临时目录")]
    public void CreateTargets_ContainsRecycleAndTemp()
    {
        var targets = CleanupService.CreateTargets();

        Assert.Contains(targets, e => e.Kind == CleanupKind.RecycleBin);
        Assert.Contains(targets, e => e.Kind == CleanupKind.Temp);
        Assert.All(targets, e => Assert.False(String.IsNullOrWhiteSpace(e.Name)));
    }

    [Fact]
    [DisplayName("临时目录统计后清理内容但保留目录")]
    public async Task MeasureAndClearTemp_RemovesContents()
    {
        var sub = Path.Combine(_root, "sub");
        Directory.CreateDirectory(sub);
        File.WriteAllBytes(Path.Combine(_root, "a.bin"), new Byte[100]);
        File.WriteAllBytes(Path.Combine(sub, "b.bin"), new Byte[50]);

        var target = new CleanupTarget
        {
            Key = "temp:test",
            Name = "临时测试",
            Path = _root,
            Kind = CleanupKind.Temp,
        };

        await CleanupService.MeasureAsync(target);

        Assert.True(target.Measured);
        Assert.Equal(150, target.Size);
        Assert.Equal(2, target.Files);
        Assert.True(target.CanClear);

        var result = await CleanupService.ClearAsync(target);

        Assert.Equal(150, result.FreedSize);
        Assert.Equal(0, result.Failed);
        Assert.True(Directory.Exists(_root));
        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
        Assert.Equal(0, target.Size);
        Assert.False(target.CanClear);
    }

    [Fact]
    [DisplayName("不存在的临时目录按空处理")]
    public async Task Measure_MissingDirectory()
    {
        var target = new CleanupTarget
        {
            Key = "temp:missing",
            Name = "不存在的目录",
            Path = Path.Combine(_root, "missing"),
            Kind = CleanupKind.Temp,
        };

        await CleanupService.MeasureAsync(target);

        Assert.True(target.Measured);
        Assert.Equal(0, target.Size);
        Assert.False(target.CanClear);
        Assert.NotEmpty(target.Hint);
    }
}
