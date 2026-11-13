using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using NewLife.XCoder.Models;
using NewLife.XCoder.Services;
using NewLife.XCoder.ViewModels;
using NewLife.XCoder.Views;
using Xunit;

namespace XCoder.App.UiTests;

/// <summary>API 发现工具页的无头界面测试</summary>
public class ApiDiscoverViewTests
{
    [Fact]
    [DisplayName("服务表列出原版全部字段，表头跟随语言切换，选中行展示原始应答")]
    public async Task ApiDiscover_ShowsAllColumns()
    {
        var old = LocalizationService.Preference;
        try
        {
            await UiSession.Run(() =>
            {
                LocalizationService.Apply("en-US", false);

                var window = new ApiDiscoverWindow();

                try
                {
                    var vm = Assert.IsType<ApiDiscoverViewModel>(window.DataContext);

                    vm.Services.Add(new ApiServiceInfo
                    {
                        Id = 8801,
                        Name = "StarAgent",
                        LocalIP = "192.168.1.5,10.0.1.5",
                        MachineName = "debian",
                        FileVersion = "3.7.2026.1109",
                        OS = "Debian GNU/Linux 13",
                        RemoteIP = "192.168.1.5",
                        Port = 5500,
                        Time = "2026-11-11 23:02:30",
                        Code = "CODE-9527",
                        Server = "http://star.example:8080",
                        RawJson = "{\"Name\":\"StarAgent\"}",
                    });

                    window.Measure(new Size(1280, 820));
                    window.Arrange(new Rect(0, 0, 1280, 820));

                    var grid = window.FindControl<TableView>("ServiceGrid");
                    Assert.NotNull(grid);
                    Assert.Equal(
                        ["ID", "Name", "LocalIP", "MachineName", "FileVersion", "OS", "RemoteIP", "Time", "Code", "Address"],
                        grid!.Columns.Select(e => e.Header + "").ToArray());

                    var headers = window.GetVisualDescendants().OfType<TextBlock>().Select(e => e.Text).Where(e => !String.IsNullOrEmpty(e)).ToArray();
                    Assert.Contains("MachineName", headers);

                    // 表头是普通字符串属性，必须绑定到词表，切换语言后即时刷新
                    LocalizationService.Apply("zh-CN", false);
                    Assert.Equal(
                        ["标识", "名称", "本机 IP", "机器名", "文件版本", "操作系统", "远端 IP", "时间", "编码", "地址"],
                        grid.Columns.Select(e => e.Header + "").ToArray());

                    window.Measure(new Size(1280, 820));
                    window.Arrange(new Rect(0, 0, 1280, 820));
                    headers = window.GetVisualDescendants().OfType<TextBlock>().Select(e => e.Text).Where(e => !String.IsNullOrEmpty(e)).ToArray();
                    Assert.Contains("机器名", headers);
                    Assert.DoesNotContain("MachineName", headers);

                    Assert.Single(grid.ItemsSource!.Cast<Object>());

                    vm.SelectedService = vm.Services[0];

                    // 单元格要真的把字段渲染出来，而不是只有列头
                    var texts = window.GetVisualDescendants().OfType<TextBlock>().Select(e => e.Text).Where(e => !String.IsNullOrEmpty(e)).ToArray();
                    Assert.Contains("StarAgent", texts);
                    Assert.Contains("debian", texts);
                    Assert.Contains("3.7.2026.1109", texts);
                    Assert.Contains("192.168.1.5,10.0.1.5", texts);
                    Assert.Contains("2026/11/11 23:02:30", texts);
                    Assert.Contains("http://star.example:8080", texts);

                    var raw = window.FindControl<TextBox>("RawJsonBox");
                    Assert.NotNull(raw);
                    Assert.Contains("StarAgent", raw!.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }
        finally
        {
            LocalizationService.Apply(old, false);
        }
    }
}