using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using NewLife;
using NewLife.XCoder.Services;
using NewLife.XCoder.ViewModels;

namespace NewLife.XCoder.Views;

/// <summary>API 服务发现窗口</summary>
public partial class ApiDiscoverWindow : Window
{
    /// <summary>实例化 API 服务发现窗口</summary>
    public ApiDiscoverWindow()
    {
        InitializeComponent();
        DataContext = new ApiDiscoverViewModel();

        CopyAddressButton.Click += (_, _) => _ = CopyAsync(ViewModel?.SelectedService?.EndPoint);
        CopyJsonButton.Click += (_, _) => _ = CopyAsync(ViewModel?.SelectedService?.RawJson);
        OpenApiDebugButton.Click += (_, _) => OpenInApiDebug();
        ExportButton.Click += (_, _) => _ = ExportAsync();
    }

    private ApiDiscoverViewModel? ViewModel => DataContext as ApiDiscoverViewModel;

    /// <summary>取内容所在顶层。外壳会搬运窗口内容，窗口自身不再是可视根</summary>
    private TopLevel? Top => TopLevel.GetTopLevel(RootPanel) ?? this;

    private async Task CopyAsync(String? text)
    {
        if (text.IsNullOrEmpty())
        {
            ViewModel?.Report("请先选择一个服务");

            return;
        }

        var clipboard = Top?.Clipboard;
        if (clipboard == null) return;

        await clipboard.SetTextAsync(text);

        ViewModel?.Report("已复制：" + text);
    }

    private async Task ExportAsync()
    {
        var vm = ViewModel;
        if (vm == null) return;
        if (vm.Services.Count == 0)
        {
            vm.Report("没有可导出的服务");

            return;
        }

        var top = Top;
        if (top == null) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = LocalizationService.T("Export discovery results"),
            SuggestedFileName = "api-discover.csv",
            DefaultExtension = "csv",
            FileTypeChoices = [new FilePickerFileType("CSV") { Patterns = ["*.csv"] }],
        });
        if (file == null) return;

        try
        {
            await using var stream = await file.OpenWriteAsync();
            await using var writer = new StreamWriter(stream, new UTF8Encoding(true));
            await writer.WriteAsync(ApiDiscoverViewModel.ToCsv(vm.Services));

            vm.Report("已导出：" + file.Name);
        }
        catch (Exception ex)
        {
            vm.Report("导出失败：" + ex.Message);
        }
    }

    private void OpenInApiDebug()
    {
        var vm = ViewModel;
        var item = vm?.SelectedService;
        if (item == null)
        {
            vm?.Report("请先选择一个服务");

            return;
        }

        var address = $"udp://{item.RemoteIP}:{item.Port}";
        if (ApiDebugLaunch.Open(address, true)) return;

        // 独立窗口运行时没有外壳，退化为复制地址
        _ = CopyAsync(address);
    }
}
