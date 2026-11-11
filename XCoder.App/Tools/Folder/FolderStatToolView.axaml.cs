using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using NewLife;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>文件夹统计工具</summary>
public partial class FolderStatToolView : UserControl
{
    private CancellationTokenSource? _cancel;
    private FolderStatResult? _result;
    private Int32 _scanVersion;

    /// <summary>实例化</summary>
    public FolderStatToolView()
    {
        InitializeComponent();

        ScanButton.Click += (_, _) => _ = ScanAsync();
        BrowseButton.Click += (_, _) => _ = BrowseAsync();
        CancelButton.Click += (_, _) => _cancel?.Cancel();
        ExportButton.Click += (_, _) => _ = ExportAsync();
        RefreshDriveButton.Click += (_, _) => LoadDrives();

        LoadDrives();
    }

    private void LoadDrives()
    {
        DrivePanel.Children.Clear();

        var drives = FolderDrive.GetDrives();
        if (drives.Count == 0)
        {
            DrivePanel.Children.Add(new TextBlock { Text = "未发现可用驱动器", Classes = { "dim" } });
            return;
        }

        foreach (var drive in drives)
        {
            var label = drive.Label.IsNullOrEmpty() ? "" : drive.Label + "  ";
            var text = drive.IsReady
                ? $"＋ {drive.Root}  {label}总 {FolderScanner.FormatSize(drive.TotalSize)} / 可用 {FolderScanner.FormatSize(drive.FreeSpace)}"
                : $"＋ {drive.Root}  未就绪";

            var button = new Button
            {
                Content = text,
                Classes = { "secondary" },
                Margin = new Thickness(0, 0, 8, 8),
                IsEnabled = drive.IsReady,
            };
            ToolTip.SetTip(button, "点击立即统计 " + drive.Root);
            button.Click += (_, _) => _ = ScanDriveAsync(drive.Root);
            DrivePanel.Children.Add(button);
        }
    }

    private async Task ScanDriveAsync(String root)
    {
        PathBox.Text = root;
        await ScanAsync();
    }

    private async Task ExportAsync()
    {
        var result = _result;
        if (result == null)
        {
            SetStatus("请先开始统计", true);
            return;
        }

        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "导出统计结果",
            SuggestedFileName = "folder-stat.csv",
            DefaultExtension = "csv",
            FileTypeChoices = [new FilePickerFileType("CSV") { Patterns = ["*.csv"] }],
        });
        if (file == null) return;

        try
        {
            await using var stream = await file.OpenWriteAsync();
            await using var writer = new StreamWriter(stream, new UTF8Encoding(true));
            await writer.WriteAsync(FolderScanner.ToCsv(result));
            SetStatus("已导出：" + file.Name, false);
        }
        catch (Exception ex)
        {
            SetStatus("导出失败：" + ex.Message, true);
        }
    }

    private async Task BrowseAsync()
    {
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        var folders = await top.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "选择要统计的文件夹",
            AllowMultiple = false,
        });
        var folder = folders.FirstOrDefault();
        if (folder == null) return;

        PathBox.Text = folder.Path.LocalPath;
    }

    private async Task ScanAsync()
    {
        var path = PathBox.Text?.Trim();
        if (String.IsNullOrEmpty(path))
        {
            SetStatus("请输入或选择文件夹", true);
            return;
        }

        _cancel?.Cancel();
        _cancel = new CancellationTokenSource();
        var token = _cancel.Token;
        var version = ++_scanVersion;

        SetStatus("正在统计…", false);
        ScanButton.IsEnabled = false;
        CancelButton.IsEnabled = true;

        try
        {
            var result = await Task.Run(() => FolderScanner.Scan(path), token);

            // 连续点击驱动器时，旧任务可能晚于新任务返回，不能覆盖新结果
            if (version != _scanVersion || token.IsCancellationRequested) return;

            _result = result;

            FilesValue.Text = result.TotalFiles.ToString("N0");
            DirsValue.Text = result.TotalDirectories.ToString("N0");
            SizeValue.Text = FolderScanner.FormatSize(result.TotalSize);
            SkippedValue.Text = result.Skipped.ToString("N0");

            var sb = new StringBuilder();
            foreach (var item in result.Extensions)
            {
                sb.AppendLine($"{item.Extension}\t{item.Count:N0}\t{FolderScanner.FormatSize(item.Size)}");
            }
            ExtensionBox.Text = sb.ToString().TrimEnd();

            var files = new StringBuilder();
            foreach (var item in result.LargestFiles)
            {
                files.AppendLine($"{FolderScanner.FormatSize(item.Size)}\t{item.Path}");
            }
            LargestBox.Text = files.ToString().TrimEnd();

            SetStatus($"完成：{result.TotalFiles:N0} 个文件，{FolderScanner.FormatSize(result.TotalSize)}", false);
        }
        catch (OperationCanceledException)
        {
            if (version == _scanVersion) SetStatus("已取消", false);
        }
        catch (Exception ex)
        {
            if (version == _scanVersion) SetStatus("统计失败：" + ex.Message, true);
        }
        finally
        {
            // 只有当前任务才能恢复按钮状态，避免旧任务的 finally 干扰新任务
            if (version == _scanVersion)
            {
                ScanButton.IsEnabled = true;
                CancelButton.IsEnabled = false;
            }
        }
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = text;
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
