namespace NewLife.XCoder.Models;

/// <summary>日志类别。颜色由类别直接决定，展示层不再从文本猜关键词</summary>
public enum LogKind
{
    /// <summary>普通信息</summary>
    Info,

    /// <summary>发送</summary>
    Tx,

    /// <summary>接收</summary>
    Rx,

    /// <summary>系统状态</summary>
    System,

    /// <summary>警告</summary>
    Warning,

    /// <summary>错误</summary>
    Error,
}
