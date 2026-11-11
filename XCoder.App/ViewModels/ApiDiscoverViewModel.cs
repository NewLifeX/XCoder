using System.Collections.ObjectModel;
using System.Net;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NewLife;
using NewLife.Log;
using NewLife.Net;
using NewLife.Remoting;
using NewLife.Serialization;
using NewLife.XCoder.Models;
using NewLife.XCoder.Tools.Net;

namespace NewLife.XCoder.ViewModels;

/// <summary>API 服务发现 ViewModel</summary>
public partial class ApiDiscoverViewModel : ObservableObject
{
    #region 属性
    /// <summary>端口</summary>
    [ObservableProperty]
    private Int32 _port = 5500;

    /// <summary>发现的服务列表</summary>
    public ObservableCollection<ApiServiceInfo> Services { get; } = [];

    /// <summary>日志输出</summary>
    [ObservableProperty]
    private String _log = "";

    /// <summary>是否正在扫描</summary>
    [ObservableProperty]
    private Boolean _isScanning;

    /// <summary>目标 IP，留空则向局域网广播</summary>
    [ObservableProperty]
    private String _targetIp = "";
    #endregion

    #region 扫描
    /// <summary>扫描网络中的 API 服务</summary>
    /// <returns>扫描任务</returns>
    [RelayCommand]
    private async Task Scan()
    {
        if (IsScanning) return;

        if (!EndpointParser.IsValidPort(Port))
        {
            AppendLog($"端口无效：{Port}（应为 1~65535）");
            return;
        }

        // 指定目标 IP 时直接点对点探测，否则向局域网广播
        var target = TargetIp?.Trim() ?? "";
        IPAddress? targetIp = null;
        if (!target.IsNullOrEmpty())
        {
            if (!IPAddress.TryParse(target, out targetIp))
            {
                AppendLog($"目标 IP 无效：{target}");
                return;
            }
        }

        IsScanning = true;
        Services.Clear();
        AppendLog(targetIp == null ? $"开始在端口 {Port} 上扫描 API 服务..." : $"开始探测 {targetIp}:{Port} 上的 API 服务...");

        try
        {
            var port = Port;
            var ts = new List<Task>();

            if (targetIp != null)
            {
                var ep = new IPEndPoint(targetIp, port);
                ts.Add(Task.Run(() => DiscoverUdp(targetIp, ep)));
            }
            else
            {
                var ep = new IPEndPoint(IPAddress.Broadcast, port);
                ts.Add(Task.Run(() => DiscoverUdp(null, ep)));

                foreach (var ip in NetHelper.GetIPs())
                {
                    var ep2 = new IPEndPoint(IPAddress.Broadcast, port);
                    ts.Add(Task.Run(() => DiscoverUdp(ip, ep2)));
                }
            }

            await Task.WhenAll(ts);
            AppendLog($"扫描完成，发现 {Services.Count} 个服务");
        }
        catch (Exception ex)
        {
            AppendLog($"扫描出错: {ex.Message}");
        }
        finally
        {
            IsScanning = false;
        }
    }

    private async Task DiscoverUdp(IPAddress? local, IPEndPoint ep)
    {
        try
        {
            var client = new ApiClient($"udp://{ep.Address}:{ep.Port}");
            if (local != null) client.Local = new NetUri { Address = local };
            client.Received += OnReceived;

            await client.InvokeAsync<Object>("Api/Info");
            await Task.Delay(1000);
        }
        catch
        {
        }
    }

    private void OnReceived(Object? sender, ApiReceivedEventArgs e)
    {
        if (e.Message == null || !e.Message.Reply) return;

        var msg = e.ApiMessage;
        var client = sender as ApiClient;
        var enc = client?.Encoder;
        if (enc == null) return;

        try
        {
            var result = enc.DecodeResult(msg.Action, msg.Data, e.Message, typeof(Object));
            var remote = (e.UserState as ReceivedEventArgs)?.Remote;

            if (msg.Action == "Api/Info" && result != null)
            {
                var json = result.ToJson();
                AppendLog($"发现服务: {remote} -> {json}");
                Services.Add(new ApiServiceInfo
                {
                    Name = remote?.Address + "",
                    RemoteIP = remote?.Address + "",
                    Port = remote?.Port ?? 0,
                });
            }
        }
        catch
        {
        }
    }

    /// <summary>清空日志</summary>
    [RelayCommand]
    private void ClearLog()
    {
        Log = "";
    }

    /// <summary>清空服务列表</summary>
    [RelayCommand]
    private void ClearServices()
    {
        Services.Clear();
    }

    private void AppendLog(String msg)
    {
        Log += $"{msg}\r\n";
    }
    #endregion
}
