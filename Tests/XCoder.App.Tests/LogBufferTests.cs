using System.Collections.ObjectModel;
using System.ComponentModel;
using NewLife.XCoder;
using NewLife.XCoder.Models;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>日志集合缓冲测试</summary>
public class LogBufferTests
{
    [Fact]
    [DisplayName("日志缓冲最多保留 2000 条并丢弃最旧记录")]
    public void Append_TrimsOldestEntries()
    {
        var entries = new ObservableCollection<LogEntry>();

        for (var i = 0; i < LogBuffer.MaxEntries + 2; i++)
            LogBuffer.Append(entries, $"line {i}", LogKind.Info);

        Assert.Equal(LogBuffer.MaxEntries, entries.Count);
        Assert.Equal("line 2", entries[0].Message);
        Assert.Equal($"line {LogBuffer.MaxEntries + 1}", entries[^1].Message);
    }

    [Fact]
    [DisplayName("清空标记会清空日志集合")]
    public void Append_ClearMarker_ClearsEntries()
    {
        var entries = new ObservableCollection<LogEntry> { new(System.DateTime.Now, LogKind.Info, "old") };

        LogBuffer.Append(entries, "__CLEAR__", LogKind.Info);

        Assert.Empty(entries);
    }
}
