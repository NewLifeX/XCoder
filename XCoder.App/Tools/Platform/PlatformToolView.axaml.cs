using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using NewLife;
using NewLife.XCoder.Services;

namespace NewLife.XCoder.Tools.Platform;

/// <summary>平台诊断工具：能力声明、设备枚举与网卡配置命令生成</summary>
public partial class PlatformToolView : UserControl
{
    private readonly List<ProbeItem> _adapters = [];
    private NetConfigPlan? _plan;

    /// <summary>实例化</summary>
    public PlatformToolView()
    {
        InitializeComponent();

        PlatformText.Text = $"{PlatformCapabilities.PlatformName} · {Environment.OSVersion}";
        CapabilityBox.Text = FormatCapabilities();

        var serial = SerialPermissionProbe.Check();
        SerialText.Text = (serial.CanOpenSerial ? "串口：✔ " : "串口：✘ ") + serial.Reason;
        SerialText.Classes.Set("error", !serial.CanOpenSerial);
        SerialText.Classes.Set("ok", serial.CanOpenSerial);

        UsbButton.Click += (_, _) => _ = ListAsync("USB", DeviceProbeService.ListUsbAsync);
        AudioButton.Click += (_, _) => _ = ListAsync("声卡", DeviceProbeService.ListAudioAsync);
        AdapterButton.Click += (_, _) => _ = ListAdaptersAsync();
        PlanButton.Click += (_, _) => BuildPlan(false);
        DhcpButton.Click += (_, _) => BuildPlan(true);
        CopyButton.Click += (_, _) => _ = CopyAsync();
        ApplyButton.Click += (_, _) => _ = ApplyAsync();
    }

    private static String FormatCapabilities()
    {
        var sb = new StringBuilder();
        foreach (var item in PlatformCapabilities.Current)
        {
            var flag = item.Supported ? "✔" : "✘";
            sb.AppendLine($"{flag} {item.Key,-16} {item.Title}{(item.Reason.IsNullOrEmpty() ? "" : "  — " + item.Reason)}");
        }

        return sb.ToString().TrimEnd();
    }

    private async Task ListAsync(String title, Func<Task<IReadOnlyList<ProbeItem>>> action)
    {
        SetStatus($"正在枚举{title}…", false);
        var items = await action();

        DeviceBox.Text = items.Count == 0
            ? $"未发现{title}设备（可能缺少命令或无设备）。"
            : Format(items);

        SetStatus($"{title}：{items.Count} 项", false);
    }

    private async Task ListAdaptersAsync()
    {
        SetStatus("正在枚举网卡…", false);
        _adapters.Clear();
        _adapters.AddRange(await DeviceProbeService.ListAdaptersAsync());

        DeviceBox.Text = _adapters.Count == 0 ? "未发现网卡。" : Format(_adapters);

        AdapterBox.Items.Clear();
        foreach (var item in _adapters)
        {
            AdapterBox.Items.Add(item.Name);
        }
        if (_adapters.Count > 0) AdapterBox.SelectedIndex = 0;

        SetStatus($"网卡：{_adapters.Count} 项", false);
    }

    private static String Format(IReadOnlyList<ProbeItem> items)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < items.Count; i++)
        {
            sb.AppendLine($"{i + 1,3}. {items[i].Name}  {items[i].Detail}");
        }

        return sb.ToString().TrimEnd();
    }

    private void BuildPlan(Boolean dhcp)
    {
        var adapter = AdapterBox.SelectedItem as String ?? AdapterBox.Text;
        if (adapter.IsNullOrEmpty())
        {
            SetStatus("请先枚举网卡并选择", true);
            return;
        }

        try
        {
            _plan = dhcp
                ? NetworkConfigService.BuildDhcp(adapter!)
                : NetworkConfigService.BuildStatic(adapter!, IpBox.Text ?? "", MaskBox.Text ?? "", GatewayBox.Text);

            PlanBox.Text = NetworkConfigService.Format(_plan);
            SetStatus("已生成命令，确认后可复制或执行", false);
        }
        catch (Exception ex)
        {
            _plan = null;
            PlanBox.Text = "";
            SetStatus("生成失败：" + ex.Message, true);
        }
    }

    private async Task CopyAsync()
    {
        var text = PlanBox.Text;
        if (text.IsNullOrEmpty())
        {
            SetStatus("没有可复制的命令", true);
            return;
        }

        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard == null)
        {
            SetStatus("当前环境无法访问剪贴板", true);
            return;
        }

        await clipboard.SetTextAsync(text);
        SetStatus("已复制到剪贴板", false);
    }

    private async Task ApplyAsync()
    {
        var plan = _plan;
        if (plan == null)
        {
            SetStatus("请先生成命令", true);
            return;
        }

        ApplyButton.IsEnabled = false;
        try
        {
            var text = await NetworkConfigService.ApplyAsync(plan);
            PlanBox.Text = PlanBox.Text + Environment.NewLine + Environment.NewLine + text;
            SetStatus("执行完成（如提示权限不足，请复制命令到管理员终端执行）", false);
        }
        catch (Exception ex)
        {
            SetStatus("执行失败：" + ex.Message, true);
        }
        finally
        {
            ApplyButton.IsEnabled = true;
        }
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = NewLife.XCoder.Services.LocalizationService.Translate(text);
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
