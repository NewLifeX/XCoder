using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>文件夹统计工具</summary>
public partial class FolderStatToolView : UserControl
{
    private CancellationTokenSource? _cancel;

    /// <summary>实例化</summary>
    public FolderStatToolView()
    {
        InitializeComponent();

        ScanButton.Click += (_, _) => _ = ScanAsync();
        BrowseButton.Click += (_, _) => _ = BrowseAsync();
        CancelButton.Click += (_, _) => _cancel?.Cancel();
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

        SetStatus("正在统计…", false);
        ScanButton.IsEnabled = false;
        CancelButton.IsEnabled = true;

        try
        {
            var result = await Task.Run(() => FolderScanner.Scan(path), token);

            if (token.IsCancellationRequested)
            {
                SetStatus("已取消", false);
                return;
            }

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
            SetStatus("已取消", false);
        }
        catch (Exception ex)
        {
            SetStatus("统计失败：" + ex.Message, true);
        }
        finally
        {
            ScanButton.IsEnabled = true;
            CancelButton.IsEnabled = false;
        }
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = text;
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
