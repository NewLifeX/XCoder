using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using NewLife.XCoder.Shell;

// Avalonia 无头会话是进程级单例，测试必须串行执行，否则会互相抢 UI 线程
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace XCoder.App.UiTests;

/// <summary>进程内共享的无头 UI 会话</summary>
/// <remarks>
/// Avalonia 只能初始化一次，因此所有 UI 测试共用一个 <see cref="HeadlessUnitTestSession"/>；
/// 配合关闭 xunit 并行执行，避免多个会话同时启动造成随机失败。
/// </remarks>
internal static class UiSession
{
    private static readonly Lazy<HeadlessUnitTestSession> _session = new(() =>
        HeadlessUnitTestSession.StartNew(typeof(TestAppBuilder)));

    /// <summary>按工具视图类型构造实例，与外壳走同一工厂，不依赖反射</summary>
    /// <param name="tool">工具描述</param>
    /// <returns>工具视图</returns>
    public static Control CreateView(ToolDescriptor tool) =>
        tool.CreateView() ?? throw new InvalidOperationException($"{tool.Key}: 未登记视图工厂");

    /// <summary>在 UI 线程上同步执行</summary>
    /// <param name="action">要执行的动作</param>
    /// <returns>执行完成的任务</returns>
    public static Task Run(Action action) => _session.Value.Dispatch(action, CancellationToken.None);

    /// <summary>在 UI 线程上异步执行</summary>
    /// <param name="action">要执行的异步动作</param>
    /// <returns>执行完成的任务</returns>
    public static Task Run(Func<Task> action) => _session.Value.Dispatch(action, CancellationToken.None);
}
