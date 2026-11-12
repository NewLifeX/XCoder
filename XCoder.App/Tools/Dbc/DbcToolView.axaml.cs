using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace NewLife.XCoder.Tools.Dbc;

/// <summary>CAN DBC 查看器</summary>
public partial class DbcToolView : UserControl
{
    private IReadOnlyList<DbcMessage> _messages = [];

    /// <summary>实例化</summary>
    public DbcToolView()
    {
        InitializeComponent();

        BrowseButton.Click += (_, _) => _ = BrowseAsync();
        ParseButton.Click += (_, _) => ParseFile();
        MessageList.SelectionChanged += (_, _) => ShowSignals();
        DecodeButton.Click += (_, _) => Decode();
    }

    private async Task BrowseAsync()
    {
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "选择 DBC 文件",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("DBC") { Patterns = ["*.dbc"] }],
        });
        var file = files.FirstOrDefault();
        if (file == null) return;

        PathBox.Text = file.Path.LocalPath;
        ParseFile();
    }

    private void ParseFile()
    {
        try
        {
            var path = PathBox.Text?.Trim();
            if (String.IsNullOrEmpty(path))
            {
                SetStatus("请选择 DBC 文件", true);
                return;
            }

            _messages = DbcParser.Parse(File.ReadAllText(path));
            MessageList.ItemsSource = _messages
                .Select(e => $"0x{e.Id:X3}  {e.Name}  ({e.Dlc} 字节)")
                .ToList();

            SetStatus($"解析完成：{_messages.Count} 个报文", false);
            MessageList.SelectedIndex = _messages.Count > 0 ? 0 : -1;
        }
        catch (Exception ex)
        {
            _messages = [];
            MessageList.ItemsSource = null;
            SignalBox.Text = "";
            SetStatus("解析失败：" + ex.Message, true);
        }
    }

    private DbcMessage? Selected => MessageList.SelectedIndex >= 0 && MessageList.SelectedIndex < _messages.Count
        ? _messages[MessageList.SelectedIndex]
        : null;

    private void ShowSignals()
    {
        var message = Selected;
        if (message == null)
        {
            MessageTitle.Text = "选择左侧报文查看信号";
            SignalBox.Text = "";
            return;
        }

        MessageTitle.Text = $"0x{message.Id:X3} {message.Name} · {message.Dlc} 字节 · 发送 {message.Sender} · {message.Signals.Count} 个信号";

        var sb = new StringBuilder();
        sb.AppendLine("信号\t起始\t长度\t字节序\t类型\t系数\t偏移\t范围\t单位");
        foreach (var signal in message.Signals)
        {
            sb.AppendLine($"{signal.Name}\t{signal.Start}\t{signal.Length}\t{(signal.LittleEndian ? "Intel" : "Motorola")}\t{(signal.Signed ? "有符号" : "无符号")}\t{signal.Factor}\t{signal.Offset}\t[{signal.Minimum},{signal.Maximum}]\t{signal.Unit}");
        }
        SignalBox.Text = sb.ToString().TrimEnd();
    }

    private void Decode()
    {
        var message = Selected;
        if (message == null)
        {
            SetStatus("请先选择报文", true);
            return;
        }

        try
        {
            var data = DbcParser.ParseHex(PayloadBox.Text ?? "");
            if (data.Length < message.Dlc)
            {
                SetStatus($"报文数据不足 {message.Dlc} 字节", true);
                return;
            }

            var sb = new StringBuilder();
            foreach (var signal in message.Signals)
            {
                var raw = DbcParser.DecodeRaw(signal, data);
                var value = DbcParser.DecodePhysical(signal, data);
                sb.AppendLine($"{signal.Name}\t原始 {raw}\t物理 {value:G6} {signal.Unit}".TrimEnd());
            }

            DecodeBox.Text = sb.ToString().TrimEnd();
            SetStatus("解码完成", false);
        }
        catch (Exception ex)
        {
            DecodeBox.Text = "";
            SetStatus("解码失败：" + ex.Message, true);
        }
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = NewLife.XCoder.Services.LocalizationService.Translate(text);
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
