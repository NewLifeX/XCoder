using System.ComponentModel;
using System.Net;
using System.Net.NetworkInformation;
using NewLife;
using NewLife.Data;
using NewLife.Log;
using NewLife.Net;
using NewLife.Remoting;
using NewLife.Security;
using Stardust.Models;
using XCoder;
using XCoder.Common;

namespace XNet;

[Category("网络通信")]
[DisplayName("ApiServer搜索")]
public partial class FrmApiDiscover : Form, IXForm
{
    private ControlConfig _config;
    private Int32 _port;

    #region 窗体
    public FrmApiDiscover()
    {
        InitializeComponent();
    }

    private void FrmMain_Load(Object sender, EventArgs e)
    {
        _config = new ControlConfig { Control = this, FileName = "ApiDiscover.json" };
        _config.Load();
    }
    #endregion

    #region 核心操作
    /// <summary>应答等待时间（毫秒）</summary>
    private const Int32 ResponseTimeout = 1_500;

    private async void btnConnect_Click(Object sender, EventArgs e)
    {
        _config.Save();

        var btn = sender as Button;
        if (btn != null) btn.Enabled = false;
        var port = (Int32)numPort.Value;
        _port = port;

        IList<IPAddress> targets;
        try
        {
            targets = ApiTargetParser.Parse(txtIP.Text);
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(ex.Message, "远程地址", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (btn != null) btn.Enabled = true;

            return;
        }

        // 勾选广播、或没有填写远程地址时，向局域网广播；填写了远程地址时同时点对点探测
        var broadcast = chkUdp.Checked || targets.Count == 0;
        var locals = GetLocalIPv4Addresses();

        BeginScan();

        using var cts = new CancellationTokenSource();
        try
        {
            var ts = new List<Task>();

            if (broadcast)
            {
                // 受限广播覆盖默认网卡，各网卡的定向广播覆盖多网段
                ts.Add(ProbeAsync(null, new IPEndPoint(IPAddress.Broadcast, port), null, cts.Token));
                foreach (var item in locals)
                {
                    ts.Add(ProbeAsync(item.Address, new IPEndPoint(IPAddress.Broadcast, port), item.Address, cts.Token));

                    var directed = GetDirectedBroadcast(item.Address, item.Mask);
                    if (directed != null) ts.Add(ProbeAsync(item.Address, new IPEndPoint(directed, port), item.Address, cts.Token));
                }
            }

            if (targets.Count > 0)
            {
                // 按本机网卡分组，让应答回到对应网段的套接字上；跨网段目标交给系统路由
                foreach (var group in GroupTargets(targets, locals))
                {
                    foreach (var ip in group.Targets)
                        ts.Add(ProbeAsync(group.Local, new IPEndPoint(ip, port), group.Local, cts.Token));
                }
            }

            XTrace.WriteLine("API 发现：广播={0}，目标={1}，本机地址={2}", broadcast, targets.Count, locals.Select(e => e.Address + "").Join());
            await Task.WhenAll(ts);
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }
        finally
        {
            cts.Cancel();
            if (btn != null) btn.Enabled = true;
        }
    }

    private async Task ProbeAsync(IPAddress local, IPEndPoint ep, IPAddress probeLocal, CancellationToken token)
    {
        XTrace.WriteLine("DiscoverUdp: {0} -> {1}", local, ep);

        ApiClient client = null;
        try
        {
            client = new ApiClient($"udp://{ep.Address}:{ep.Port}")
            {
                Timeout = 3000,
                Log = Logger.Null,
                EncoderLog = Logger.Null,
            };
            if (local != null) client.Local = new NetUri { Address = local };
            client.Received += (s, e) => Client_Received(s, e, probeLocal, ep.Port);

            _ = InvokeAsync(client, token);

            await Task.Delay(ResponseTimeout, token);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            // 单个地址探测失败不应中断整轮扫描，也不要弹窗轰炸用户
            XTrace.WriteLine("API 发现失败 {0}：{1}", ep, ex.Message);
        }
        finally
        {
            try { client?.Dispose(); } catch { }
        }

        // 早期直接用 UdpClient 手工组帧并循环接收的实现，保留供排障对照：
        //client.InvokeOneWay("Info");

        //// 构建请求
        //var enc = new JsonEncoder();
        //var msg = enc.CreateRequest("Api/Info", null);
        //var req = msg.ToPacket().ReadBytes();

        //var udp = new UdpClient(ep.AddressFamily)
        //{
        //    EnableBroadcast = true
        //};

        //if (local != null) udp.Client.Bind(new IPEndPoint(local, Rand.Next(1000, 60000)));

        //// 发送
        //udp.Send(req, req.Length, ep);

        //// 多次接收
        //while (true)
        //{
        //    try
        //    {
        //        var source = new CancellationTokenSource(3_000);
        //        var rs = await udp.ReceiveAsync(source.Token);
        //        if (rs.Buffer != null)
        //        {
        //            msg = new DefaultMessage();
        //            msg.Read(rs.Buffer);

        //            if (enc.Decode(msg, out var action, out var code, out var data) && code == 0)
        //            {
        //                // 解码结果
        //                var result = enc.DecodeResult(action, data, msg);
        //                XTrace.WriteLine("Receive[{0}] {1}", udp.Client.LocalEndPoint, result.ToJson());

        //                if (enc.Convert(result, typeof(ApiItem)) is ApiItem ai)
        //                {
        //                    ai.RemoteIP = rs.RemoteEndPoint.Address + "";

        //                    Invoke(() => ShowItem(ai));
        //                }
        //            }
        //        }
        //    }
        //    catch (OperationCanceledException)
        //    {
        //        break;
        //    }
        //}
    }

    private static async Task InvokeAsync(ApiClient client, CancellationToken token)
    {
        try
        {
            // 不等待返回值：广播与多目标场景会有多台设备分别应答，统一在 Received 事件里收集
            await client.InvokeAsync<Object>("Api/Info", null, token);
        }
        catch
        {
        }
    }

    private void Client_Received(Object sender, ApiReceivedEventArgs e, IPAddress probeLocal, Int32 port)
    {
        try
        {
            if (e.Message == null || !e.Message.Reply) return;

            var msg = e.ApiMessage;
            if (msg == null || msg.Action != "Api/Info" || msg.Data == null) return;

            XTrace.WriteLine("Received [{0}]: {1}", msg.Action, msg.Data.ToStr());

            var client = sender as ApiClient;
            if (client?.Encoder == null) return;

            // 解码结果。属性名与服务端字段保持一致，NewLife.JsonReader 反序列化时忽略大小写，兼容 PascalCase 与 camelCase
            if (client.Encoder.DecodeResult(msg.Action, msg.Data, e.Message, typeof(ApiItem)) is not ApiItem ai) return;

            // 广播会被本机 ApiServer 收到并回一个空包，不能让它污染列表
            if (ai.Name.IsNullOrEmpty() && ai.MachineName.IsNullOrEmpty() && ai.LocalIP.IsNullOrEmpty() && ai.FileVersion.IsNullOrEmpty() && ai.OS.IsNullOrEmpty())
            {
                XTrace.WriteLine("忽略空应答：{0}", msg.Data.ToStr());

                return;
            }

            // 广播会话会把任意来源的回应归到同一个会话上，旧版 NewLife.Core 的事件远程地址只能是广播地址，
            // 此时退化为应答里设备自报的本机 IP（优先与工具同网段），否则所有设备都会显示成同一个广播地址
            var remote = (e.UserState as ReceivedEventArgs)?.Remote;
            var address = remote?.Address;
            if (address == null || address.IsAny() || Equals(address, IPAddress.Broadcast)) address = GetDeviceAddress(ai.LocalIP, probeLocal);

            ai.RemoteIP = address + "";
            if (ai.LocalIP.IsNullOrEmpty()) ai.LocalIP = ai.RemoteIP;

            Invoke(() => ShowItem(ai));

            if (ai.Name == "StarAgent" && address != null)
            {
                var port2 = remote?.Port ?? port;

                Task.Run(async () =>
                {
                    try
                    {
                        using var client2 = new ApiClient($"udp://{new IPEndPoint(address, port2)}")
                        {
                            Timeout = 3000,
                            Log = Logger.Null,
                            EncoderLog = Logger.Null,
                        };
                        var rs = await client2.InvokeAsync<AgentInfo>("Info");
                        if (rs != null)
                        {
                            ai.Code = rs.Code;
                            ai.Address = rs.Server;

                            // 取回编码后回填当前行，否则要等下一次搜索才能看到
                            Invoke(() => ShowItem(ai));
                        }
                    }
                    catch
                    {
                        // 补充信息失败不影响已经发现的服务
                    }
                });
            }
        }
        catch (Exception ex)
        {
            // 单条应答解析失败不应中断整轮扫描
            XTrace.WriteLine("解析 Api/Info 应答失败：{0}", ex.Message);
        }
    }

    /// <summary>获取本机可用的 IPv4 地址与子网掩码</summary>
    /// <returns>地址列表</returns>
    private static IList<(IPAddress Address, IPAddress Mask)> GetLocalIPv4Addresses()
    {
        var list = new List<(IPAddress Address, IPAddress Mask)>();
        var hash = new HashSet<String>();
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel or NetworkInterfaceType.Unknown) continue;

                foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                {
                    var ip = ua.Address;
                    if (!ip.IsIPv4() || ip.IsAny() || IPAddress.IsLoopback(ip)) continue;
                    if (!hash.Add(ip + "")) continue;

                    list.Add((ip, ua.IPv4Mask));
                }
            }
        }
        catch (Exception ex)
        {
            XTrace.WriteLine("枚举本机网卡失败：{0}", ex.Message);
        }

        return list;
    }

    /// <summary>计算定向广播地址</summary>
    /// <param name="address">本机地址</param>
    /// <param name="mask">子网掩码</param>
    /// <returns>定向广播地址；无法计算时返回 null</returns>
    private static IPAddress GetDirectedBroadcast(IPAddress address, IPAddress mask)
    {
        if (address == null || !address.IsIPv4()) return null;

        var a = address.GetAddressBytes();
        var m = mask != null && mask.IsIPv4() ? mask.GetAddressBytes() : new Byte[] { 255, 255, 255, 0 };
        if (m.Length != 4) m = new Byte[] { 255, 255, 255, 0 };

        var b = new Byte[4];
        for (var i = 0; i < 4; i++) b[i] = (Byte)(a[i] | ~m[i]);

        var broadcast = new IPAddress(b);
        if (Equals(broadcast, address) || Equals(broadcast, IPAddress.Broadcast)) return null;

        return broadcast;
    }

    /// <summary>按本机网卡分组目标地址</summary>
    /// <param name="targets">目标地址</param>
    /// <param name="locals">本机地址</param>
    /// <returns>分组结果，Local 为 null 的组交给系统路由</returns>
    private static IList<(IPAddress Local, List<IPAddress> Targets)> GroupTargets(IList<IPAddress> targets, IList<(IPAddress Address, IPAddress Mask)> locals)
    {
        var groups = new Dictionary<String, (IPAddress Local, List<IPAddress> Targets)>();
        foreach (var ip in targets)
        {
            var local = locals.FirstOrDefault(e => InSubnet(ip, e.Address, e.Mask));
            var key = local.Address + "";
            if (!groups.TryGetValue(key, out var group))
            {
                group = (local.Address, []);
                groups[key] = group;
            }
            group.Targets.Add(ip);
        }

        return groups.Values.ToList();
    }

    /// <summary>判断地址是否属于指定网段</summary>
    /// <param name="address">地址</param>
    /// <param name="local">网段内地址</param>
    /// <param name="mask">子网掩码</param>
    /// <returns>是否同网段</returns>
    private static Boolean InSubnet(IPAddress address, IPAddress local, IPAddress mask)
    {
        if (address == null || local == null || !address.IsIPv4() || !local.IsIPv4()) return false;

        var a = address.GetAddressBytes();
        var b = local.GetAddressBytes();
        var m = mask != null && mask.IsIPv4() ? mask.GetAddressBytes() : null;
        if (m == null || m.Length != 4) return a[0] == b[0] && a[1] == b[1] && a[2] == b[2];

        for (var i = 0; i < 4; i++)
        {
            if ((a[i] & m[i]) != (b[i] & m[i])) return false;
        }

        return true;
    }

    /// <summary>从设备上报的本机地址列表里挑一个可达地址，优先与本次探测网卡同网段</summary>
    /// <param name="localIPs">设备上报的本机IP列表，逗号分隔</param>
    /// <param name="probeLocal">本次探测使用的本机地址</param>
    /// <returns>设备地址，无法解析时返回 null</returns>
    private static IPAddress GetDeviceAddress(String localIPs, IPAddress probeLocal)
    {
        if (localIPs.IsNullOrEmpty()) return null;

        var ips = localIPs.Split(',', ';', ' ').Select(e => e.Trim()).Where(e => IPAddress.TryParse(e, out var ip) && ip.IsIPv4()).ToList();
        if (ips.Count == 0) return null;

        // 优先选择与本次探测网卡同网段的地址，其次与工具任一网卡同网段
        var locals = new List<IPAddress>();
        if (probeLocal != null) locals.Add(probeLocal);
        locals.AddRange(NetHelper.GetIPs().Where(e => e.IsIPv4() && !IPAddress.IsLoopback(e)));

        foreach (var item in ips)
        {
            var ip = IPAddress.Parse(item);
            foreach (var local in locals)
            {
                if (SameSubnet(ip, local)) return ip;
            }
        }

        return IPAddress.Parse(ips[0]);
    }

    /// <summary>判断两个地址是否同一网段</summary>
    /// <param name="left">地址</param>
    /// <param name="right">地址</param>
    /// <returns>是否同网段</returns>
    /// <remarks>拿不到网卡掩码，按常见的 /24 判断，仅用于多个候选地址之间挑一个</remarks>
    private static Boolean SameSubnet(IPAddress left, IPAddress right)
    {
        if (!left.IsIPv4() || !right.IsIPv4()) return false;

        var a = left.GetAddressBytes();
        var b = right.GetAddressBytes();

        return a[0] == b[0] && a[1] == b[1] && a[2] == b[2];
    }
    #endregion

    #region 显示
    private IDictionary<String, ApiItem> _data;

    /// <summary>开始新一轮扫描，清空上一轮结果</summary>
    private void BeginScan()
    {
        _data = new Dictionary<String, ApiItem>();

        dgv.DataSource = null;
    }

    void ShowItem(ApiItem ai)
    {
        _data ??= new Dictionary<String, ApiItem>();

        // 远程地址与机器名参与去重，避免不同设备因为名称、自报地址或进程号相同而被合并
        var key = $"{ai.Name}|{ai.MachineName}|{ai.LocalIP}|{ai.RemoteIP}|{ai.Id}";

        // 补充编码后回填时键可能变化，先移除同一对象的旧记录，避免出现重复行
        var oldKey = _data.Where(e => ReferenceEquals(e.Value, ai)).Select(e => e.Key).FirstOrDefault();
        if (oldKey != null && oldKey != key) _data.Remove(oldKey);

        if (_data.TryGetValue(key, out var old))
        {
            old.Time = ai.Time;
            old.Code = ai.Code;
            old.Address = ai.Address;
            old.MachineName = ai.MachineName;
            old.LocalIP = ai.LocalIP;
            old.RemoteIP = ai.RemoteIP;
            old.FileVersion = ai.FileVersion;
            old.OS = ai.OS;

            dgv.Refresh();
        }
        else
        {
            _data.Add(key, ai);

            dgv.DataSource = null;
            dgv.DataSource = _data.Values.ToArray();
        }
    }

    class ApiItem
    {
        public Int32 Id { get; set; }

        public String Name { get; set; }

        public String LocalIP { get; set; }

        public String MachineName { get; set; }

        public String FileVersion { get; set; }

        public String OS { get; set; }

        public String RemoteIP { get; set; }

        public DateTime Time { get; set; }

        public String Code { get; set; }

        public String Address { get; set; }
    }
    #endregion
}
