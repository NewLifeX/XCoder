using System;
using System.Globalization;
using System.Text;
using NewLife;

namespace NewLife.XCoder.Tools.Net;

/// <summary>网络调试的报文与统计格式化</summary>
/// <remarks>
/// 把「界面输入 → 字节数组」和「收到的字节 → 一行日志」这两件与 UI 无关的事集中在这里，
/// 便于单独测试：HEX 输入容忍空格、换行与 0x 前缀，非法字符明确报错而不是静默截断。
/// </remarks>
public static class NetDebugFormatter
{
    /// <summary>把界面输入转换为待发送字节</summary>
    /// <param name="text">用户输入内容</param>
    /// <param name="hex">是否按十六进制解析</param>
    /// <returns>字节数组</returns>
    /// <exception cref="ArgumentException">HEX 模式下有非法字符或奇数个十六进制位</exception>
    public static Byte[] BuildPayload(String? text, Boolean hex)
    {
        if (text.IsNullOrEmpty()) return [];

        if (!hex)
        {
            // 统一换行：界面输入 \n，实际发送按 \r\n
            var normal = text!.Replace("\r\n", "\n").Replace("\n", "\r\n");
            return normal.GetBytes();
        }

        return ParseHex(text!);
    }

    /// <summary>解析十六进制文本（容忍空格、逗号、换行、0x 前缀、-）</summary>
    /// <param name="text">如 "0x48 65,6C 6C 6F"</param>
    /// <returns>字节数组</returns>
    /// <exception cref="ArgumentException">含非法字符或有效十六进制位为奇数</exception>
    public static Byte[] ParseHex(String? text)
    {
        if (text.IsNullOrEmpty()) return [];

        var sb = new StringBuilder(text!.Length);
        foreach (var c in text)
        {
            if (c is ' ' or '\r' or '\n' or '\t' or ',' or '-' or ':') continue;
            if (c == 'x' || c == 'X')
            {
                // 只允许出现在 0 之后，用于剥离 0x 前缀
                if (sb.Length > 0 && sb[^1] == '0')
                {
                    sb.Length--;
                    continue;
                }

                throw new ArgumentException($"非法十六进制字符 [x]：{text}", nameof(text));
            }

            if (c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F')
            {
                sb.Append(c);
                continue;
            }

            throw new ArgumentException($"非法十六进制字符 [{c}]：{text}", nameof(text));
        }

        if (sb.Length == 0) return [];
        if (sb.Length % 2 != 0) throw new ArgumentException($"十六进制位数为奇数（{sb.Length}）：{text}", nameof(text));

        var bytes = new Byte[sb.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
            bytes[i] = Byte.Parse(sb.ToString(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        return bytes;
    }

    /// <summary>把字节数组转成空格分隔的十六进制文本</summary>
    /// <param name="data">数据</param>
    /// <returns>如 "48 65 6C"</returns>
    public static String ToHexText(Byte[]? data)
    {
        if (data == null || data.Length == 0) return "";

        var sb = new StringBuilder(data.Length * 3);
        foreach (var b in data)
        {
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(b.ToString("X2"));
        }

        return sb.ToString();
    }

    /// <summary>把收到的字节格式化为一行日志</summary>
    /// <param name="data">收到的数据</param>
    /// <param name="asHex">是否显示十六进制</param>
    /// <param name="showText">是否追加可见文本</param>
    /// <param name="time">时间，传空则用当前时间</param>
    /// <returns>形如 "10:21:33.123 收[5] 48 65 6C 6C 6F | Hello"</returns>
    public static String FormatReceive(Byte[]? data, Boolean asHex = true, Boolean showText = true, DateTime? time = null)
    {
        if (data == null || data.Length == 0) return "";

        var stamp = (time ?? DateTime.Now).ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
        var sb = new StringBuilder();
        sb.Append(stamp).Append(" 收[").Append(data.Length).Append("] ");

        if (asHex)
            sb.Append(ToHexText(data));
        else
            sb.Append(ToVisibleText(data));

        if (asHex && showText)
        {
            var visible = ToVisibleText(data);
            if (!visible.IsNullOrEmpty()) sb.Append(" | ").Append(visible);
        }

        return sb.ToString();
    }

    /// <summary>把字节转为可见文本，不可见字符用「.」代替</summary>
    /// <param name="data">数据</param>
    /// <returns>可见文本</returns>
    public static String ToVisibleText(Byte[]? data)
    {
        if (data == null || data.Length == 0) return "";

        var sb = new StringBuilder(data.Length);
        foreach (var b in data)
        {
            if (b == (Byte)'\r') continue;
            if (b == (Byte)'\n') sb.Append("\\n");
            else if (b is >= 0x20 and < 0x7F) sb.Append((Char)b);
            else sb.Append('.');
        }

        return sb.ToString();
    }

    /// <summary>格式化收发统计</summary>
    /// <param name="sent">已发送字节</param>
    /// <param name="received">已接收字节</param>
    /// <param name="sessions">当前连接数</param>
    /// <returns>统计文本</returns>
    public static String FormatStat(Int64 sent, Int64 received, Int32 sessions)
        => $"发送 {FormatSize(sent)} / 接收 {FormatSize(received)} / 连接 {sessions}";

    /// <summary>把字节数格式化为易读单位</summary>
    /// <param name="bytes">字节数</param>
    /// <returns>如 "1.5 KB"</returns>
    public static String FormatSize(Int64 bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024d:F1} KB";
        if (bytes < 1024L * 1024 * 1024) return $"{bytes / 1024d / 1024:F1} MB";

        return $"{bytes / 1024d / 1024 / 1024:F2} GB";
    }
}
