using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Sockets;

namespace NewLife.XCoder.Tools.Modbus;

/// <summary>Modbus 功能码</summary>
public enum MbFunction : Byte
{
    /// <summary>读线圈（可读写布尔量）</summary>
    ReadCoils = 1,

    /// <summary>读离散输入（只读布尔量）</summary>
    ReadDiscrete = 2,

    /// <summary>读保持寄存器</summary>
    ReadHolding = 3,

    /// <summary>读输入寄存器</summary>
    ReadInput = 4,

    /// <summary>写单个线圈</summary>
    WriteCoil = 5,

    /// <summary>写单个寄存器</summary>
    WriteSingle = 6,

    /// <summary>写多个寄存器</summary>
    WriteMultiple = 16,
}

/// <summary>Modbus 响应</summary>
/// <param name="Unit">站号</param>
/// <param name="Function">功能码</param>
/// <param name="Values">寄存器值</param>
/// <param name="IsError">是否异常响应</param>
/// <param name="ErrorCode">异常码</param>
public sealed record MbResponse(Byte Unit, MbFunction Function, IReadOnlyList<UInt16> Values, Boolean IsError, Byte ErrorCode);

/// <summary>Modbus TCP 报文构建与解析（MBAP + PDU）</summary>
public static class MbFrame
{
    /// <summary>构建请求报文</summary>
    /// <param name="unit">站号</param>
    /// <param name="function">功能码</param>
    /// <param name="address">起始地址</param>
    /// <param name="valueOrCount">写入值或寄存器数量</param>
    /// <param name="values">批量写入的寄存器值</param>
    public static Byte[] BuildRequest(Byte unit, MbFunction function, UInt16 address, UInt16 valueOrCount, UInt16[]? values = null)
    {
        var pdu = new List<Byte> { (Byte)function, (Byte)(address >> 8), (Byte)address };

        switch (function)
        {
            case MbFunction.ReadCoils:
            case MbFunction.ReadDiscrete:
                pdu.Add((Byte)(valueOrCount >> 8));
                pdu.Add((Byte)valueOrCount);
                break;

            case MbFunction.ReadHolding:
            case MbFunction.ReadInput:
                pdu.Add((Byte)(valueOrCount >> 8));
                pdu.Add((Byte)valueOrCount);
                break;

            case MbFunction.WriteCoil:
                // 线圈写入用固定字：0xFF00 置位，0x0000 复位
                pdu.Add((Byte)(valueOrCount >> 8));
                pdu.Add((Byte)valueOrCount);
                break;

            case MbFunction.WriteSingle:
                pdu.Add((Byte)(valueOrCount >> 8));
                pdu.Add((Byte)valueOrCount);
                break;

            case MbFunction.WriteMultiple:
                var list = values ?? [];
                pdu.Add((Byte)(list.Length >> 8));
                pdu.Add((Byte)list.Length);
                pdu.Add((Byte)(list.Length * 2));
                foreach (var item in list)
                {
                    pdu.Add((Byte)(item >> 8));
                    pdu.Add((Byte)item);
                }
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(function), "不支持的功能码");
        }

        var frame = new Byte[7 + pdu.Count];
        frame[0] = 0;
        frame[1] = 1;
        frame[4] = (Byte)((pdu.Count + 1) >> 8);
        frame[5] = (Byte)(pdu.Count + 1);
        frame[6] = unit;
        pdu.CopyTo(frame, 7);

        return frame;
    }

    /// <summary>解析响应报文</summary>
    /// <param name="frame">完整 MBAP + PDU 报文</param>
    public static MbResponse ParseResponse(ReadOnlySpan<Byte> frame)
    {
        if (frame.Length < 9) throw new ArgumentException("响应报文长度不足", nameof(frame));

        var unit = frame[6];
        var code = frame[7];
        if ((code & 0x80) != 0)
            return new MbResponse(unit, (MbFunction)(code & 0x7F), Array.Empty<UInt16>(), true, frame[8]);

        var function = (MbFunction)code;
        var values = new List<UInt16>();

        switch (function)
        {
            case MbFunction.ReadCoils:
            case MbFunction.ReadDiscrete:
                var bytes = frame[8];
                if (frame.Length < 9 + bytes) throw new ArgumentException("线圈数据长度不足", nameof(frame));
                for (var i = 0; i < bytes; i++)
                {
                    var value = frame[9 + i];
                    for (var bit = 0; bit < 8; bit++)
                    {
                        values.Add((UInt16)((value >> bit) & 1));
                    }
                }
                break;

            case MbFunction.ReadHolding:
            case MbFunction.ReadInput:
                var count = frame[8];
                if (frame.Length < 9 + count) throw new ArgumentException("寄存器数据长度不足", nameof(frame));
                for (var i = 0; i + 1 < count; i += 2)
                {
                    values.Add((UInt16)((frame[9 + i] << 8) | frame[10 + i]));
                }
                break;


            case MbFunction.WriteCoil:
            case MbFunction.WriteSingle:
                if (frame.Length < 12) throw new ArgumentException("写响应长度不足", nameof(frame));
                values.Add((UInt16)((frame[10] << 8) | frame[11]));
                break;

            case MbFunction.WriteMultiple:
                if (frame.Length < 12) throw new ArgumentException("写响应长度不足", nameof(frame));
                // 协议应答为「起始地址 + 寄存器数量」，两个值都保留便于界面展示
                values.Add((UInt16)((frame[8] << 8) | frame[9]));
                values.Add((UInt16)((frame[10] << 8) | frame[11]));
                break;

            default:
                throw new ArgumentException("未知功能码：" + code, nameof(frame));
        }

        return new MbResponse(unit, function, values, false, 0);
    }

    /// <summary>格式化为十六进制文本（每字节两位，空格分隔）</summary>
    /// <param name="data">报文</param>
    public static String ToHex(ReadOnlySpan<Byte> data)
    {
        var hex = Convert.ToHexString(data);
        var sb = new System.Text.StringBuilder(hex.Length + hex.Length / 2);
        for (var i = 0; i < hex.Length; i += 2)
        {
            if (i > 0) sb.Append(' ');
            sb.Append(hex, i, 2);
        }

        return sb.ToString();
    }
}

/// <summary>Modbus TCP 主站：建立短连接执行单次读写</summary>
public static class ModbusMasterService
{
    /// <summary>读寄存器</summary>
    /// <param name="host">地址</param>
    /// <param name="port">端口</param>
    /// <param name="unit">站号</param>
    /// <param name="address">起始地址</param>
    /// <param name="count">数量</param>
    /// <param name="function">功能码</param>
    /// <param name="timeout">超时（毫秒）</param>
    /// <param name="token">取消</param>
    public static async Task<MbResponse> ReadAsync(String host, Int32 port, Byte unit, UInt16 address, UInt16 count,
        MbFunction function = MbFunction.ReadHolding, Int32 timeout = 3000, CancellationToken token = default)
    {
        var request = MbFrame.BuildRequest(unit, function, address, count);

        return await ExecuteAsync(host, port, request, timeout, token);
    }

    /// <summary>读线圈（布尔量）</summary>
    /// <param name="host">地址</param>
    /// <param name="port">端口</param>
    /// <param name="unit">站号</param>
    /// <param name="address">起始地址</param>
    /// <param name="count">数量</param>
    /// <param name="readOnlyInput">true 读离散输入（02），false 读线圈（01）</param>
    /// <param name="timeout">超时（毫秒）</param>
    /// <param name="token">取消</param>
    public static async Task<MbResponse> ReadCoilsAsync(String host, Int32 port, Byte unit, UInt16 address, UInt16 count,
        Boolean readOnlyInput = false, Int32 timeout = 3000, CancellationToken token = default)
    {
        var function = readOnlyInput ? MbFunction.ReadDiscrete : MbFunction.ReadCoils;
        var request = MbFrame.BuildRequest(unit, function, address, count);

        return await ExecuteAsync(host, port, request, timeout, token);
    }

    /// <summary>写单个线圈（布尔量）</summary>
    /// <param name="host">地址</param>
    /// <param name="port">端口</param>
    /// <param name="unit">站号</param>
    /// <param name="address">地址</param>
    /// <param name="value">true 置位，false 复位</param>
    /// <param name="timeout">超时（毫秒）</param>
    /// <param name="token">取消</param>
    public static async Task<MbResponse> WriteCoilAsync(String host, Int32 port, Byte unit, UInt16 address, Boolean value,
        Int32 timeout = 3000, CancellationToken token = default)
    {
        // 协议规定线圈写入用 0xFF00 表示 ON，0x0000 表示 OFF
        var raw = value ? (UInt16)0xFF00 : (UInt16)0x0000;
        var request = MbFrame.BuildRequest(unit, MbFunction.WriteCoil, address, raw);

        return await ExecuteAsync(host, port, request, timeout, token);
    }

    /// <summary>写单个寄存器</summary>
    /// <param name="host">地址</param>
    /// <param name="port">端口</param>
    /// <param name="unit">站号</param>
    /// <param name="address">地址</param>
    /// <param name="value">值</param>
    /// <param name="timeout">超时（毫秒）</param>
    /// <param name="token">取消</param>
    public static async Task<MbResponse> WriteSingleAsync(String host, Int32 port, Byte unit, UInt16 address, UInt16 value,
        Int32 timeout = 3000, CancellationToken token = default)
    {
        var request = MbFrame.BuildRequest(unit, MbFunction.WriteSingle, address, value);

        return await ExecuteAsync(host, port, request, timeout, token);
    }

    /// <summary>批量写多个寄存器（功能码 16）</summary>
    /// <param name="host">地址</param>
    /// <param name="port">端口</param>
    /// <param name="unit">站号</param>
    /// <param name="address">起始地址</param>
    /// <param name="values">寄存器值数组</param>
    /// <param name="timeout">超时（毫秒）</param>
    /// <param name="token">取消</param>
    /// <returns>从站应答，异常时 <see cref="MbResponse.IsError"/> 为 true</returns>
    public static async Task<MbResponse> WriteMultipleAsync(String host, Int32 port, Byte unit, UInt16 address, UInt16[] values,
        Int32 timeout = 3000, CancellationToken token = default)
    {
        if (values == null) throw new ArgumentNullException(nameof(values));
        if (values.Length == 0) throw new ArgumentException("寄存器数量不能为空", nameof(values));
        if (values.Length > 123) throw new ArgumentException("单次最多写 123 个寄存器", nameof(values));

        var request = MbFrame.BuildRequest(unit, MbFunction.WriteMultiple, address, (UInt16)values.Length, values);

        return await ExecuteAsync(host, port, request, timeout, token);
    }

    private static async Task<MbResponse> ExecuteAsync(String host, Int32 port, Byte[] request, Int32 timeout, CancellationToken token)
    {
        using var client = new TcpClient();
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(token);
        cts.CancelAfter(timeout);

        await client.ConnectAsync(host, port, cts.Token);
        var stream = client.GetStream();

        await stream.WriteAsync(request, cts.Token);
        await stream.FlushAsync(cts.Token);

        // MBAP 前 6 字节含长度，先读 7 字节头再按长度读剩余
        var header = new Byte[7];
        await stream.ReadExactlyAsync(header, cts.Token);
        var length = (header[4] << 8) | header[5];
        if (length < 2 || length > 260) throw new InvalidOperationException("响应长度异常：" + length);

        var body = new Byte[length - 1];
        await stream.ReadExactlyAsync(body, cts.Token);

        var frame = new Byte[7 + body.Length];
        header.CopyTo(frame, 0);
        body.CopyTo(frame, 7);

        return MbFrame.ParseResponse(frame);
    }
}
