using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using NewLife.XCoder.Tools.Folder;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>删除服务测试：只测试永久删除与安全校验，避免污染当前用户的回收站</summary>
public class DeleteServiceTests : IDisposable
{
    private readonly String _root = Path.Combine(Path.GetTempPath(), "xcoder-delete-test-" + Guid.NewGuid().ToString("N"));

    public DeleteServiceTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { if (Directory.Exists(_root)) Directory.Delete(_root, true); } catch { }
    }

    [Fact]
    [DisplayName("拒绝删除磁盘根目录")]
    public void CanDelete_RejectsRoot()
    {
        var root = Path.GetPathRoot(_root)!;
        Assert.False(DeleteService.CanDelete(root, out var reason));
        Assert.NotEmpty(reason);
    }

    [Fact]
    [DisplayName("拒绝删除正在运行的应用目录")]
    public void CanDelete_RejectsAppDirectory()
    {
        Assert.False(DeleteService.CanDelete(AppContext.BaseDirectory, out _));
    }

    [Fact]
    [DisplayName("拒绝删除不存在的路径")]
    public void CanDelete_RejectsMissingPath()
    {
        Assert.False(DeleteService.CanDelete(Path.Combine(_root, "missing"), out _));
    }

    [Fact]
    [DisplayName("允许删除临时目录中的文件")]
    public void CanDelete_AllowsTempFile()
    {
        var file = Path.Combine(_root, "a.txt");
        File.WriteAllText(file, "x");

        Assert.True(DeleteService.CanDelete(file, out var reason), reason);
        _ = DeleteService.CanRecycle(file, out _);
    }

    [Fact]
    [DisplayName("永久删除文件")]
    public async Task Delete_Permanent_File()
    {
        var file = Path.Combine(_root, "a.txt");
        File.WriteAllText(file, "x");

        await DeleteService.DeleteAsync(file, false, DeleteMode.Permanent);

        Assert.False(File.Exists(file));
    }

    [Fact]
    [DisplayName("永久删除目录及其内容")]
    public async Task Delete_Permanent_Directory()
    {
        var dir = Path.Combine(_root, "nested");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "a.txt"), "x");

        await DeleteService.DeleteAsync(dir, true, DeleteMode.Permanent);

        Assert.False(Directory.Exists(dir));
    }
}
