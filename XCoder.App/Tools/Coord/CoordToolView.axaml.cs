using System;
using System.Globalization;
using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;
using NewLife.XCoder.Services;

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
        CoordBatch.Parse(BatchInput.Text, out var points, out var failedLines);

        if (points.Count == 0)
        {
            BatchOutput.Text = "";
            BatchStatus.Text = failedLines.Count == 0
                ? LocalizationService.T("Enter coordinates")
                : LocalizationService.Format("All lines failed to parse ({0} lines)", failedLines.Count);
            BatchStatus.Classes.Set("error", true);
            BatchStatus.Classes.Set("ok", false);
            return;
        }

        var rows = CoordBatch.Convert(points, From, To);
        BatchOutput.Text = CoordBatch.ToCsv(rows, CoordConverter.Normalize(From), CoordConverter.Normalize(To)).TrimEnd();

        var text = failedLines.Count == 0
            ? $"成功 {rows.Count} 条"
            : $"成功 {rows.Count} 条，失败 {failedLines.Count} 行（行号 {String.Join('、', failedLines)}）";
        BatchStatus.Text = text;
        BatchStatus.Classes.Set("error", failedLines.Count > 0);
        BatchStatus.Classes.Set("ok", failedLines.Count == 0);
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
