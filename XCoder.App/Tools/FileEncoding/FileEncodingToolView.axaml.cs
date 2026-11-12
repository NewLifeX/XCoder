using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using NewLife.XCoder.Services;

namespace NewLife.XCoder.Tools.FileEncoding;

/// <summary>文件编码工具</summary>
public partial class FileEncodingToolView : UserControl
{
    /// <summary>实例化</summary>
    public FileEncodingToolView()
    {
        InitializeComponent();

        BrowseButton.Click += (_, _) => _ = BrowseAsync();
        DetectButton.Click += (_, _) => Detect();
        ConvertButton.Click += (_, _) => Convert();
    }

    private async Task BrowseAsync()
    {
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = LocalizationService.T("Select the file whose encoding to process"),
            AllowMultiple = false,
        });
        var file = files.FirstOrDefault();
        if (file == null) return;

        PathBox.Text = file.Path.LocalPath;
        Detect();
    }

    private void Detect()
    {
        try
        {
            var result = FileEncodingService.Detect(PathBox.Text ?? "");
            EncodingValue.Text = result.EncodingName;
            BomValue.Text = result.HasBom ? LocalizationService.T("Yes") : LocalizationService.T("No");
            SizeValue.Text = Folder.FolderScanner.FormatSize(result.Length);
            PreviewBox.Text = result.Preview;
            SetStatus("探测完成", false);
        }
        catch (Exception ex)
        {
            PreviewBox.Text = "";
            SetStatus("探测失败：" + ex.Message, true);
        }
    }

    private void Convert()
    {
        try
        {
            var target = (TargetBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "utf-8";
            var result = FileEncodingService.Convert(PathBox.Text ?? "", target, AddBomBox.IsChecked == true);

            var backup = String.IsNullOrEmpty(result.BackupPath) ? "" : $"，备份 {Path.GetFileName(result.BackupPath)}";
            SetStatus($"已转换为 {result.TargetEncoding}（{result.Length} 字节{backup}）", false);
            Detect();
        }
        catch (Exception ex)
        {
            SetStatus("转换失败：" + ex.Message, true);
        }
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = NewLife.XCoder.Services.LocalizationService.Translate(text);
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
