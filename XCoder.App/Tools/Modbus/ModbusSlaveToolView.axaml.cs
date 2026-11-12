using System;
using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace NewLife.XCoder.Tools.Modbus;

/// <summary>Modbus TCP 从站模拟工具</summary>
public partial class ModbusSlaveToolView : UserControl
{
    private ModbusSlaveService? _slave;

    /// <summary>实例化</summary>
    public ModbusSlaveToolView()
    {
        InitializeComponent();

        StartButton.Click += (_, _) => Start();
        StopButton.Click += (_, _) => Stop();
        RefreshButton.Click += (_, _) => RefreshRegisters();
    }

    private void Start()
    {
        try
        {
            Stop();

            var port = Int32.TryParse(PortBox.Text?.Trim(), out var value) ? value : 0;
            _slave = new ModbusSlaveService(port);
            _slave.Log += text => Append(text);
            _slave.Start();

            PortBox.Text = _slave.Port.ToString();
            SetStatus($"监听中 · 127.0.0.1:{_slave.Port}", false);
            StartButton.IsEnabled = false;
            StopButton.IsEnabled = true;
            RefreshRegisters();
        }
        catch (Exception ex)
        {
            SetStatus("启动失败：" + ex.Message, true);
        }
    }

    private void Stop()
    {
        if (_slave == null) return;

        _slave.Dispose();
        _slave = null;
        SetStatus("已停止", false);
        StartButton.IsEnabled = true;
        StopButton.IsEnabled = false;
    }

    private void RefreshRegisters()
    {
        if (_slave == null) return;

        var sb = new StringBuilder();
        for (var i = 0; i < 32; i++) sb.AppendLine($"[{i}]\t{_slave.Registers[i]}");

        RegisterBox.Text = sb.ToString().TrimEnd();
    }

    private void Append(String text)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {text}";
        LogBox.Text = String.IsNullOrEmpty(LogBox.Text) ? line : LogBox.Text + Environment.NewLine + line;
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = NewLife.XCoder.Services.LocalizationService.Translate(text);
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
