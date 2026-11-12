using System;
using System.Collections.ObjectModel;
using Avalonia.Threading;
using NewLife.XCoder.Models;

namespace NewLife.XCoder;

/// <summary>日志集合缓冲</summary>
/// <remarks>统一限制日志条数；<see cref="Post"/> 把集合变更切到 UI 线程，避免后台接收线程直接改动绑定集合。</remarks>
public static class LogBuffer
{
    /// <summary>默认最多保留的日志条数</summary>
    public const Int32 MaxEntries = 2000;

    /// <summary>追加日志。消息为 __CLEAR__ 时清空集合。调用方需保证在 UI 线程执行</summary>
    /// <param name="entries">日志集合</param>
    /// <param name="message">日志消息</param>
    /// <param name="kind">日志类别</param>
    public static void Append(ObservableCollection<LogEntry> entries, String message, LogKind kind)
    {
        if (message == "__CLEAR__")
        {
            entries.Clear();
            return;
        }

        entries.Add(new LogEntry(DateTime.Now, kind, message));
        while (entries.Count > MaxEntries) entries.RemoveAt(0);
    }

    /// <summary>追加日志；不在 UI 线程时自动投递。消息为 __CLEAR__ 时清空集合</summary>
    /// <param name="entries">日志集合</param>
    /// <param name="message">日志消息</param>
    /// <param name="kind">日志类别</param>
    public static void Post(ObservableCollection<LogEntry> entries, String message, LogKind kind)
    {
        if (Dispatcher.UIThread.CheckAccess())
            Append(entries, message, kind);
        else
            Dispatcher.UIThread.Post(() => Append(entries, message, kind));
    }

}
