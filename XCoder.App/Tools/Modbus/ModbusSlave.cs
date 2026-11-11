using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace NewLife.XCoder.Tools.Modbus;

/// <summary>Modbus TCP 从站模拟：维护寄存器表，响应 03/04/06/16</summary>
public sealed class ModbusSlaveService : IDisposable
{
    private readonly TcpListener _listener;
    private CancellationTokenSource? _cts;

    /// <summary>按随机端口创建</summary>
    /// <param name="port">端口，0 表示自动分配</param>
    public ModbusSlaveService(Int32 port = 0)
    {
        _listener = new TcpListener(IPAddress.Loopback, port);
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
    }

    /// <summary>监听端口</summary>
    public Int32 Port { get; }

    /// <summary>站号</summary>
    public Byte Unit { get; set; } = 1;

    /// <summary>寄存器表</summary>
    public UInt16[] Registers { get; } = new UInt16[1000];

    /// <summary>是否运行中</summary>
    public Boolean IsRunning => _cts != null;

    /// <summary>日志</summary>
    public event Action<String>? Log;

    /// <summary>启动监听</summary>
    public void Start()
    {
        if (_cts != null) return;

        _cts = new CancellationTokenSource();
        _ = AcceptLoopAsync(_cts.Token);
    }

    /// <summary>停止监听</summary>
    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    private async Task AcceptLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await _listener.AcceptTcpClientAsync(token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Log?.Invoke("接受连接失败：" + ex.Message);
                break;
            }

            _ = HandleAsync(client, token);
        }
    }

    private async Task HandleAsync(TcpClient client, CancellationToken token)
    {
        using (client)
        {
            try
            {
                var stream = client.GetStream();
                var header = new Byte[7];
                await stream.ReadExactlyAsync(header, token);

                var length = (header[4] << 8) | header[5];
                if (length < 2 || length > 260) return;

                var body = new Byte[length - 1];
                await stream.ReadExactlyAsync(body, token);

                var response = Process(header, body);
                await stream.WriteAsync(response, token);
                await stream.FlushAsync(token);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Log?.Invoke("处理请求失败：" + ex.Message);
            }
        }
    }

    /// <summary>处理单个请求，返回响应报文（供测试直接调用）</summary>
    /// <param name="header">MBAP 头 7 字节</param>
    /// <param name="body">PDU</param>
    public Byte[] Process(ReadOnlySpan<Byte> header, ReadOnlySpan<Byte> body)
    {
        if (body.Length < 5)
            return Build(header, [(Byte)(0x80 | (body.Length > 0 ? body[0] : (Byte)0)), 0x03]);

        var function = (MbFunction)body[0];
        var address = (UInt16)((body[1] << 8) | body[2]);
        var valueOrCount = (UInt16)((body[3] << 8) | body[4]);

        switch (function)
        {
            case MbFunction.ReadHolding:
            case MbFunction.ReadInput:
            {
                if (valueOrCount == 0 || address + valueOrCount > Registers.Length)
                    return Build(header, [(Byte)(0x80 | (Byte)function), 0x02]);

                var pdu = new Byte[2 + valueOrCount * 2];
                pdu[0] = (Byte)function;
                pdu[1] = (Byte)(valueOrCount * 2);
                for (var i = 0; i < valueOrCount; i++)
                {
                    pdu[2 + i * 2] = (Byte)(Registers[address + i] >> 8);
                    pdu[3 + i * 2] = (Byte)Registers[address + i];
                }

                Log?.Invoke($"读 {function} 地址 {address} 数量 {valueOrCount}");
                return Build(header, pdu);
            }

            case MbFunction.WriteSingle:
            {
                if (address >= Registers.Length) return Build(header, [0x86, 0x02]);

                Registers[address] = valueOrCount;
                Log?.Invoke($"写 地址 {address} = {valueOrCount}");
                return Build(header, body[..5].ToArray());
            }

            case MbFunction.WriteMultiple:
            {
                var count = valueOrCount;
                var byteCount = body[5];
                if (count == 0 || address + count > Registers.Length || byteCount != count * 2)
                    return Build(header, [0x90, 0x03]);

                for (var i = 0; i < count; i++)
                {
                    Registers[address + i] = (UInt16)((body[6 + i * 2] << 8) | body[7 + i * 2]);
                }

                Log?.Invoke($"批量写 地址 {address} 数量 {count}");
                return Build(header, body[..5].ToArray());
            }

            default:
                return Build(header, [(Byte)(0x80 | (Byte)function), 0x01]);
        }
    }

    private static Byte[] Build(ReadOnlySpan<Byte> header, Byte[] pdu)
    {
        var frame = new Byte[7 + pdu.Length];
        frame[0] = header[0];
        frame[1] = header[1];
        var length = pdu.Length + 1;
        frame[4] = (Byte)(length >> 8);
        frame[5] = (Byte)length;
        frame[6] = header[6];
        pdu.CopyTo(frame, 7);

        return frame;
    }

    /// <summary>释放</summary>
    public void Dispose()
    {
        Stop();
        _listener.Stop();
    }
}
