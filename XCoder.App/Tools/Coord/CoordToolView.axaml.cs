using System;
using System.Globalization;
using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace NewLife.XCoder.Tools.Coord;

/// <summary>坐标转换工具</summary>
public partial class CoordToolView : UserControl
{
    /// <summary>实例化</summary>
    public CoordToolView()
    {
        InitializeComponent();

        ConvertButton.Click += OnConvert;
        BatchButton.Click += OnBatch;
    }

    private String From => (FromBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "WGS84";
    private String To => (ToBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "GCJ02";

    private void OnConvert(Object? sender, RoutedEventArgs e)
    {
        if (!TryParse(LngBox.Text, out var lng) || !TryParse(LatBox.Text, out var lat))
        {
            SetResult("请输入有效的经纬度数字", true);
            return;
        }

        var (x, y) = CoordConverter.Convert(lng, lat, From, To);
        SetResult($"结果：{x:F6}, {y:F6}（{CoordConverter.Normalize(From)} → {CoordConverter.Normalize(To)}）", false);
    }

    private void OnBatch(Object? sender, RoutedEventArgs e)
    {
        var text = BatchInput.Text ?? "";
        var lines = text.Replace("\r\n", "\n").Split('\n');
        var sb = new StringBuilder();
        var ok = 0;
        var fail = 0;

        foreach (var line in lines)
        {
            var item = line.Trim();
            if (item.Length == 0) continue;

            var parts = item.Split([',', '，', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || !TryParse(parts[0], out var lng) || !TryParse(parts[1], out var lat))
            {
                sb.AppendLine("解析失败：" + item);
                fail++;
                continue;
            }

            var (x, y) = CoordConverter.Convert(lng, lat, From, To);
            sb.AppendLine($"{x:F6},{y:F6}");
            ok++;
        }

        BatchOutput.Text = sb.ToString().TrimEnd();
        BatchStatus.Text = $"成功 {ok} 条，失败 {fail} 条";
        BatchStatus.Classes.Set("error", fail > 0);
        BatchStatus.Classes.Set("ok", fail == 0 && ok > 0);
    }

    private void SetResult(String text, Boolean error)
    {
        ResultText.Text = text;
        ResultText.Classes.Set("error", error);
        ResultText.Classes.Set("ok", !error);
    }

    private static Boolean TryParse(String? text, out Double value)
        => Double.TryParse(text?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
}
