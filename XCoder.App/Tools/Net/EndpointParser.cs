using System;
using NewLife;

namespace NewLife.XCoder.Tools.Net;

/// <summary>解析后的服务端地址</summary>
/// <param name="Scheme">协议，如 tcp / udp / ws / http，未指定时为空</param>
/// <param name="Host">主机名或 IP</param>
/// <param name="Port">端口（已填默认值）</param>
/// <param name="User">地址中携带的用户名（user@host 形式），没有则为空</param>
public sealed record ServerEndpoint(String Scheme, String Host, Int32 Port, String User = "")
{
    /// <summary>转成可传给客户端构造函数的地址串</summary>
    /// <returns>如 tcp://192.168.1.10:1883</returns>
    public override String ToString()
    {
        var prefix = Scheme.IsNullOrEmpty() ? "" : Scheme + "://";

        return $"{prefix}{Host}:{Port}";
    }
}

/// <summary>服务端地址解析（SSH / MQTT / API 等共用）</summary>
/// <remarks>
/// 支持的写法：<c>host</c>、<c>host:port</c>、<c>scheme://host:port</c>、<c>user@host:port</c>、
/// <c>scheme://user@host:port</c>、<c>[::1]:22</c>（IPv6 加方括号）。
/// 端口缺失时用调用方给的默认端口；端口非法（非数字、越界）直接报错，避免连到错误端口。
/// </remarks>
public static class EndpointParser
{
    /// <summary>解析地址</summary>
    /// <param name="text">用户输入</param>
    /// <param name="defaultPort">未指定端口时使用</param>
    /// <param name="defaultScheme">未指定协议时使用，可为空</param>
    /// <returns>解析结果</returns>
    /// <exception cref="ArgumentException">内容为空、协议非法或端口越界</exception>
    public static ServerEndpoint Parse(String? text, Int32 defaultPort = 0, String defaultScheme = "")
    {
        if (text.IsNullOrWhiteSpace()) throw new ArgumentException("地址不能为空", nameof(text));

        var value = text!.Trim();
        var scheme = "";

        var index = value.IndexOf("://", StringComparison.Ordinal);
        if (index > 0)
        {
            scheme = value[..index].ToLowerInvariant();
            value = value[(index + 3)..];
        }
        else if (scheme.IsNullOrEmpty())
        {
            scheme = defaultScheme ?? "";
        }

        if (scheme.Length > 0 && !IsValidScheme(scheme))
            throw new ArgumentException($"不支持的协议：{scheme}", nameof(text));

        // 去掉路径部分（如 tcp://host:1883/api）
        var slash = value.IndexOf('/');
        if (slash >= 0) value = value[..slash];

        var user = "";
        var at = value.LastIndexOf('@');
        if (at > 0)
        {
            user = value[..at];
            value = value[(at + 1)..];
        }

        var host = value;
        var port = 0;

        if (value.StartsWith("[", StringComparison.Ordinal))
        {
            // IPv6：[::1]:22
            var end = value.IndexOf(']');
            if (end < 0) throw new ArgumentException($"IPv6 地址缺少右方括号：{text}", nameof(text));

            host = value[1..end];
            var rest = value[(end + 1)..];
            if (rest.StartsWith(":", StringComparison.Ordinal)) port = ParsePort(rest[1..], text);
        }
        else
        {
            var colon = value.LastIndexOf(':');
            // 只有一个冒号才当端口分隔符，避免把裸 IPv6 当 host:port
            if (colon > 0 && value.IndexOf(':') == colon)
            {
                host = value[..colon];
                port = ParsePort(value[(colon + 1)..], text);
            }
        }

        if (host.IsNullOrWhiteSpace()) throw new ArgumentException($"地址缺少主机部分：{text}", nameof(text));

        if (port == 0) port = defaultPort;
        if (port <= 0 || port > 65535) throw new ArgumentException($"端口超出范围：{port}", nameof(text));

        return new ServerEndpoint(scheme, host, port, user);
    }

    /// <summary>端口是否合法（1~65535）</summary>
    /// <param name="port">端口</param>
    /// <returns>合法返回 true</returns>
    public static Boolean IsValidPort(Int32 port) => port is > 0 and <= 65535;

    private static Int32 ParsePort(String text, String? source)
    {
        if (text.IsNullOrEmpty()) return 0;
        if (!Int32.TryParse(text, out var port)) throw new ArgumentException($"端口不是数字：{source}", nameof(source));
        if (port <= 0 || port > 65535) throw new ArgumentException($"端口超出范围：{port}", nameof(source));

        return port;
    }

    private static Boolean IsValidScheme(String scheme)
    {
        foreach (var c in scheme)
        {
            if (c is >= 'a' and <= 'z' or >= '0' and <= '9' or '+' or '-' or '.') continue;

            return false;
        }

        return scheme.Length > 0;
    }
}
