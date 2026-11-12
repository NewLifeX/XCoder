using System;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace NewLife.XCoder.Tools.Modbus;

/// <summary>Modbus TCP 主站工具</summary>
public partial class ModbusMasterToolView : UserControl
{
    /// <summary>实例化</summary>
    public ModbusMasterToolView()
    {
        InitializeComponent();

        ReadButton.Click += (_, _) => _ = ReadAsync();
        WriteButton.Click += (_, _) => _ = WriteAsync();
        WriteBatchButton.Click += (_, _) => _ = WriteBatchAsync();

        foreach (var item in ModbusTemplates.All)
        {
            TemplateBox.Items.Add(item.Name);
        }
        TemplateBox.SelectionChanged += (_, _) =>
        {
            var template = ModbusTemplates.Find(TemplateBox.SelectedItem as String);
            if (template == null) return;

            UnitBox.Text = template.Unit.ToString();
            AddressBox.Text = template.Address.ToString();
            CountBox.Text = template.Count.ToString();
            SetStatus($"已套用模板：{template.Name}（{template.Note}）", false);
        };
    }

    private async Task WriteBatchAsync()
    {
        var values = new System.Collections.Generic.List<UInt16>();
        foreach (var item in (ValueBox.Text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!UInt16.TryParse(item.Trim(), out var value))
            {
                SetStatus("写入值格式应为逗号分隔的整数", true);
                return;
            }
            values.Add(value);
        }

        if (values.Count == 0)
        {
            SetStatus("请填写批量写入值，如 11,22,33", true);
            return;
        }

        try
        {
            var response = await ModbusMasterService.WriteMultipleAsync(
                HostBox.Text ?? "127.0.0.1",
                ParseInt(PortBox.Text, 502),
                (Byte)ParseInt(UnitBox.Text, 1),
                (UInt16)ParseInt(AddressBox.Text, 0),
                [.. values]);

            if (response.IsError)
            {
                Append($"异常响应：异常码 {response.ErrorCode}");
                SetStatus("设备返回异常", true);
                return;
            }

            Append($"批量写入成功：地址 {AddressBox.Text} 起 {values.Count} 个寄存器");
            SetStatus($"已写 {values.Count} 个寄存器", false);
        }
        catch (Exception ex)
        {
            Append("批量写入失败：" + ex.Message);
            SetStatus("批量写入失败：" + ex.Message, true);
        }
    }

    private async Task ReadAsync()
    {
        try
        {
            var function = FunctionBox.SelectedIndex == 1 ? MbFunction.ReadInput : MbFunction.ReadHolding;
            var response = await ModbusMasterService.ReadAsync(
                HostBox.Text ?? "127.0.0.1",
                ParseInt(PortBox.Text, 502),
                (Byte)ParseInt(UnitBox.Text, 1),
                (UInt16)ParseInt(AddressBox.Text, 0),
                (UInt16)ParseInt(CountBox.Text, 1),
                function);

            if (response.IsError)
            {
                Append($"异常响应：功能码 {(Int32)response.Function}，异常码 {response.ErrorCode}");
                SetStatus("设备返回异常", true);
                return;
            }

            var sb = new StringBuilder();
            for (var i = 0; i < response.Values.Count; i++)
            {
                sb.AppendLine($"{ParseInt(AddressBox.Text, 0) + i}\t{response.Values[i]}");
            }
            Append("读取成功：" + Environment.NewLine + sb.ToString().TrimEnd());
            SetStatus($"读取 {response.Values.Count} 个寄存器", false);
        }
        catch (Exception ex)
        {
            Append("读取失败：" + ex.Message);
            SetStatus("读取失败：" + ex.Message, true);
        }
    }

    private async Task WriteAsync()
    {
        try
        {
            var response = await ModbusMasterService.WriteSingleAsync(
                HostBox.Text ?? "127.0.0.1",
                ParseInt(PortBox.Text, 502),
                (Byte)ParseInt(UnitBox.Text, 1),
                (UInt16)ParseInt(AddressBox.Text, 0),
                (UInt16)ParseInt(ValueBox.Text, 0));

            if (response.IsError)
            {
                Append($"异常响应：异常码 {response.ErrorCode}");
                SetStatus("设备返回异常", true);
                return;
            }

            Append($"写入成功：地址 {AddressBox.Text} = {ValueBox.Text}");
            SetStatus("写入完成", false);
        }
        catch (Exception ex)
        {
            Append("写入失败：" + ex.Message);
            SetStatus("写入失败：" + ex.Message, true);
        }
    }

    private void Append(String text)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {text}";
        LogBox.Text = String.IsNullOrEmpty(LogBox.Text) ? line : LogBox.Text + Environment.NewLine + line;
    }

    private static Int32 ParseInt(String? text, Int32 fallback) => Int32.TryParse(text?.Trim(), out var value) ? value : fallback;

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = NewLife.XCoder.Services.LocalizationService.Translate(text);
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
