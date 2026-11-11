using System.Net;
using NewLife;

namespace XNet;

/// <summary>API 发现的目标地址解析器</summary>
/// <remarks>
/// 支持单个 IP、CIDR 网段（如 192.168.1.0/24）和 IP 范围（如 192.168.1.1-192.168.1.20），
/// 多项以逗号、分号或空白分隔。解析结果已去重，并限制单次探测数量，避免误输入大网段导致卡顿。
/// </remarks>
public static class ApiTargetParser
{
    /// <summary>单次最多探测的地址数</summary>
    public const Int32 MaxTargets = 1024;

    /// <summary>解析目标地址文本</summary>
    /// <param name="text">用户输入。留空表示不指定目标地址</param>
    /// <returns>目标地址列表；留空时返回空列表</returns>
    /// <exception cref="ArgumentException">格式非法或数量超过 <see cref="MaxTargets"/></exception>
    public static IList<IPAddress> Parse(String? text)
    {
        var list = new List<IPAddress>();
        if (String.IsNullOrWhiteSpace(text)) return list;

        foreach (var item in text.Split([',', ';', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            var value = item.Trim();
            if (value.IsNullOrEmpty()) continue;

            var slash = value.IndexOf('/');
            if (slash > 0)
            {
                list.AddRange(ParseCidr(value[..slash], value[(slash + 1)..]));
                continue;
            }

            var dash = value.IndexOf('-');
            if (dash > 0)
            {
                list.AddRange(ParseRange(value[..dash], value[(dash + 1)..]));
                continue;
            }

            if (!IPAddress.TryParse(value, out var ip) || !ip.IsIPv4()) throw new ArgumentException($"无法识别：{value}");

            list.Add(ip);
        }

        var result = new List<IPAddress>(list.Count);
        var set = new HashSet<String>();
        foreach (var ip in list)
        {
            if (set.Add(ip + "")) result.Add(ip);
        }

        if (result.Count > MaxTargets) throw new ArgumentException($"目标地址过多（{result.Count} 个），一次最多 {MaxTargets} 个");

        return result;
    }

    /// <summary>解析 CIDR 网段</summary>
    /// <param name="address">网段地址</param>
    /// <param name="bitsText">掩码位数</param>
    /// <returns>网段内的可用地址</returns>
    private static List<IPAddress> ParseCidr(String address, String bitsText)
    {
        if (!IPAddress.TryParse(address.Trim(), out var ip) || !ip.IsIPv4()) throw new ArgumentException($"网段地址必须是 IPv4：{address}");
        if (!Int32.TryParse(bitsText.Trim(), out var bits) || bits is < 16 or > 32) throw new ArgumentException($"网段掩码应为 16~32：{address}/{bitsText}");

        var list = new List<IPAddress>();
        if (bits == 32)
        {
            list.Add(ip);

            return list;
        }

        // 输入地址可以带主机位（如 10.0.0.12/24），先按掩码对齐到网络地址再展开
        var mask = bits == 0 ? 0 : UInt32.MaxValue << (32 - bits);
        var network = ToUInt32(ip.GetAddressBytes()) & mask;
        var total = 1u << (32 - bits);
        var first = bits == 31 ? network : network + 1;
        var last = bits == 31 ? network + 1 : network + total - 2;
        for (var value = first; value <= last; value++)
        {
            if (list.Count >= MaxTargets) throw new ArgumentException($"网段地址过多（超过 {MaxTargets} 个），请缩小范围");

            list.Add(ToAddress(value));
        }

        return list;
    }

    /// <summary>解析 IP 范围</summary>
    /// <param name="startText">范围起点</param>
    /// <param name="endText">范围终点</param>
    /// <returns>范围内的地址</returns>
    private static List<IPAddress> ParseRange(String startText, String endText)
    {
        if (!IPAddress.TryParse(startText.Trim(), out var start) || !start.IsIPv4()) throw new ArgumentException($"范围起点必须是 IPv4：{startText}");
        if (!IPAddress.TryParse(endText.Trim(), out var end) || !end.IsIPv4()) throw new ArgumentException($"范围终点必须是 IPv4：{endText}");

        var first = ToUInt32(start.GetAddressBytes());
        var last = ToUInt32(end.GetAddressBytes());
        if (first > last) throw new ArgumentException($"范围起点大于终点：{startText}-{endText}");
        if (last - first + 1 > MaxTargets) throw new ArgumentException($"范围过大（超过 {MaxTargets} 个），请缩小范围");

        var list = new List<IPAddress>();
        for (var value = first; ; value++)
        {
            list.Add(ToAddress(value));
            if (value == last) break;
        }

        return list;
    }

    /// <summary>IPv4 地址转无符号整数</summary>
    /// <param name="bytes">地址字节</param>
    /// <returns>整数形式</returns>
    private static UInt32 ToUInt32(Byte[] bytes) => ((UInt32)bytes[0] << 24) | ((UInt32)bytes[1] << 16) | ((UInt32)bytes[2] << 8) | bytes[3];

    /// <summary>无符号整数转 IPv4 地址</summary>
    /// <param name="value">整数形式</param>
    /// <returns>IPv4 地址</returns>
    private static IPAddress ToAddress(UInt32 value)
    {
        var bytes = new Byte[] { (Byte)(value >> 24), (Byte)(value >> 16), (Byte)(value >> 8), (Byte)value };

        return new IPAddress(bytes);
    }
}
