using System;
using System.ComponentModel;
using NewLife.XCoder.ViewModels;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>地图工具的显式服务商登记</summary>
public class MapViewModelTests
{
    [Fact]
    [DisplayName("地图类型来自显式登记，不扫描程序集子类")]
    public void LoadMaps_UsesRegistry()
    {
        var vm = new MapViewModel();

        Assert.Equal([.. MapViewModel.Providers.Keys], vm.MapTypes);
        Assert.Contains(nameof(NewLife.Map.BaiduMap), vm.MapTypes);
    }

    [Fact]
    [DisplayName("切换服务商会刷新可调用方法，未登记的服务商不下发方法")]
    public void SelectedMap_RefreshMethods()
    {
        var vm = new MapViewModel
        {
            SelectedMap = nameof(NewLife.Map.AMap),
        };
        Assert.NotEmpty(vm.Methods);

        vm.SelectedMap = "NoSuchMap";

        Assert.Empty(vm.Methods);
    }

    [Fact]
    [DisplayName("服务商工厂能创建实例，且方法表覆盖基础地理编码")]
    public void Providers_BuildAndDeclareMethods()
    {
        foreach (var (name, factory) in MapViewModel.Providers)
        {
            Assert.NotNull(factory());
            Assert.Contains(nameof(NewLife.Map.IMap.GetGeoAsync), MapViewModel.ProviderMethods[name]);
        }
    }
}
