using System;
using System.ComponentModel;
using System.Threading.Tasks;
using NewLife.Log;
using NewLife.Remoting;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>测试用 RPC 控制器</summary>
public class LoopApi
{
    /// <summary>相加</summary>
    /// <param name="a">加数</param>
    /// <param name="b">被加数</param>
    /// <returns>和</returns>
    public Int32 Add(Int32 a, Int32 b) => a + b;

    /// <summary>回显文本</summary>
    /// <param name="text">文本</param>
    /// <returns>原样返回</returns>
    public String Echo(String text) => text ?? "";
}

/// <summary>API 调试 / 发现的核心链路：本机回环起服务端并真实调用</summary>
/// <remarks>
/// 用 NewLife.Remoting 在本进程内起一个 ApiServer（随机端口），再用 ApiClient 调用，
/// 验证「注册动作 → 客户端 Invoke → 结果回传」这条链路本身可用，不依赖任何外部服务。
/// </remarks>
public class RemotingLoopTests
{
    private static (ApiServer server, Int32 port) StartServer()
    {
        var server = new ApiServer(0) { Log = Logger.Null };
        server.Register<LoopApi>();
        server.Start();

        return (server, server.Port);
    }

    [Fact]
    [DisplayName("本机回环调用远程 Action 能拿到正确结果")]
    public async Task Invoke_ReturnsResult()
    {
        var (server, port) = StartServer();

        try
        {
            Assert.True(port > 0, $"服务端未分配端口：{port}");

            using var client = new ApiClient($"tcp://127.0.0.1:{port}") { Log = Logger.Null };
            var rs = await client.InvokeAsync<Int32>("LoopApi/Add", new { a = 3, b = 4 });

            Assert.Equal(7, rs);
        }
        finally
        {
            server.Dispose();
        }
    }

    [Fact]
    [DisplayName("字符串参数与返回值经回环传输保持原样")]
    public async Task Invoke_String()
    {
        var (server, port) = StartServer();

        try
        {
            using var client = new ApiClient($"tcp://127.0.0.1:{port}") { Log = Logger.Null };
            var rs = await client.InvokeAsync<String>("LoopApi/Echo", "hello");

            Assert.Equal("hello", rs);
        }
        finally
        {
            server.Dispose();
        }
    }

    [Fact]
    [DisplayName("调用不存在的 Action 会抛异常，界面可据此提示")]
    public async Task Invoke_UnknownAction_Throws()
    {
        var (server, port) = StartServer();

        try
        {
            using var client = new ApiClient($"tcp://127.0.0.1:{port}") { Log = Logger.Null };

            await Assert.ThrowsAnyAsync<Exception>(() => client.InvokeAsync<Int32>("LoopApi/NoSuchMethod", null));
        }
        finally
        {
            server.Dispose();
        }
    }
}
