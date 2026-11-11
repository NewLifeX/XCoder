using System;
using System.ComponentModel;
using System.Threading;
using NewLife.XCoder.Services;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>单实例服务测试</summary>
public class SingleInstanceServiceTests
{
    private static (String Mutex, String Pipe) NewNames()
    {
        var id = Guid.NewGuid().ToString("N");

        return ("NLTEST-MUTEX-" + id, "NLTEST-PIPE-" + id);
    }

    [Fact]
    [DisplayName("首个实例占位成功，第二个实例可唤醒它")]
    public void FirstAndSecond()
    {
        var (mutexName, pipeName) = NewNames();

        using var first = new SingleInstanceService(mutexName, pipeName);
        Assert.True(first.IsFirst);

        using var signaled = new ManualResetEventSlim(false);
        first.ActivateRequested += () => signaled.Set();
        first.StartServer();

        using var second = new SingleInstanceService(mutexName, pipeName);
        Assert.False(second.IsFirst);

        Assert.True(second.NotifyExisting());
        Assert.True(signaled.Wait(3000), "3 秒内未收到激活请求");
    }

    [Fact]
    [DisplayName("没有监听者时通知失败但不抛异常")]
    public void Notify_WithoutServer()
    {
        var (mutexName, pipeName) = NewNames();

        using var service = new SingleInstanceService(mutexName, pipeName);
        Assert.True(service.IsFirst);

        // 未 StartServer，直接通知应返回 false
        Assert.False(service.NotifyExisting(300));
    }

    [Fact]
    [DisplayName("首实例释放后，新实例重新成为首实例")]
    public void Released_Mutex_NewFirst()
    {
        var (mutexName, pipeName) = NewNames();

        var first = new SingleInstanceService(mutexName, pipeName);
        Assert.True(first.IsFirst);
        first.Dispose();

        using var again = new SingleInstanceService(mutexName, pipeName);
        Assert.True(again.IsFirst);
    }
}
