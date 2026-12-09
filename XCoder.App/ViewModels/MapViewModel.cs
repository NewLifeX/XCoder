using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NewLife;
using NewLife.Data;
using NewLife.Log;
using NewLife.Map;
using NewLife.Model;
using NewLife.Reflection;
using NewLife.Serialization;
using NewLife.XCoder.Tools.Map;

namespace NewLife.XCoder.ViewModels;

/// <summary>地图接口 ViewModel</summary>
public partial class MapViewModel : ObservableObject
{
    #region 属性
    /// <summary>地图类型列表</summary>
    public ObservableCollection<String> MapTypes { get; } = [];

    /// <summary>选中的地图类型</summary>
    [ObservableProperty]
    private String _selectedMap = "";

    /// <summary>方法列表</summary>
    public ObservableCollection<String> Methods { get; } = [];

    /// <summary>选中的方法</summary>
    [ObservableProperty]
    private String _selectedMethod = "";

    /// <summary>坐标类型</summary>
    public ObservableCollection<String> CoordTypes { get; } = ["wgs84", "gcj02", "bd09ll"];

    /// <summary>选中的坐标类型</summary>
    [ObservableProperty]
    private String _selectedCoordType = "wgs84";

    /// <summary>地址</summary>
    [ObservableProperty]
    private String _address = "";

    /// <summary>城市</summary>
    [ObservableProperty]
    private String _city = "";

    /// <summary>经纬度</summary>
    [ObservableProperty]
    private String _location = "";

    /// <summary>经纬度2</summary>
    [ObservableProperty]
    private String _location2 = "";

    /// <summary>结果日志</summary>
    [ObservableProperty]
    private String _resultLog = "";

    /// <summary>待保存的接口 Key 输入</summary>
    [ObservableProperty]
    private String _appKeyInput = "";

    /// <summary>格式化地址</summary>
    [ObservableProperty]
    private Boolean _formatAddress;

    private Dictionary<String, NewLife.Map.Map> _cache = [];

    /// <summary>地图服务商工厂。显式登记而非扫描程序集子类，裁剪/AOT 下不会因类型被移除而丢失</summary>
    /// <remarks>只登记工具界面支持的服务商；天地图/Nominatim 等未适配的服务商不在此列</remarks>
    public static readonly Dictionary<String, Func<NewLife.Map.Map>> Providers = new(StringComparer.Ordinal)
    {
        [nameof(BaiduMap)] = static () => new BaiduMap(),
        [nameof(AMap)] = static () => new AMap(),
        [nameof(WeMap)] = static () => new WeMap(),
    };

    public static readonly Dictionary<String, String[]> ProviderMethods = new(StringComparer.Ordinal)
    {
        [nameof(BaiduMap)] = ["GetGeoAsync", "GetReverseGeoAsync", "GetDistanceAsync", "ConvertAsync"],
        [nameof(AMap)] = ["GetGeoAsync", "GetReverseGeoAsync", "GetDistanceAsync", "ConvertAsync"],
        [nameof(WeMap)] = ["GetGeoAsync", "GetReverseGeoAsync", "GetDistanceAsync", "ConvertAsync"],
    };
    #endregion

    #region 构造
    /// <summary>实例化地图接口 ViewModel</summary>
    public MapViewModel()
    {
        LoadMaps();
    }

    private void LoadMaps()
    {
        MapTypes.Clear();
        foreach (var item in Providers.Keys)
        {
            MapTypes.Add(item);
        }
        if (MapTypes.Count > 0) SelectedMap = MapTypes[0];
    }

    partial void OnSelectedMapChanged(String value)
    {
        Methods.Clear();
        if (value.IsNullOrEmpty()) return;

        if (!ProviderMethods.TryGetValue(value, out var methods)) return;

        foreach (var m in methods)
        {
            Methods.Add(m);
        }
        if (Methods.Count > 0) SelectedMethod = Methods[0];
    }
    #endregion

    #region 调用
    /// <summary>调用地图接口</summary>
    [RelayCommand]
    private async void Invoke()
    {
        var typeName = SelectedMap;
        var methodName = SelectedMethod;
        if (typeName.IsNullOrEmpty() || methodName.IsNullOrEmpty()) return;

        if (!Providers.ContainsKey(typeName)) return;

        try
        {
            if (!_cache.TryGetValue(typeName, out var map))
            {
                map = Providers[typeName]();
                if (map != null) map.Log = XTrace.Log;
                if (map != null) _cache[typeName] = map;
            }

            if (map == null) return;

            // Key 优先取用户配置（本机加密保存），缺失时回落到内置默认
            var appKey = MapKeyStore.Get(typeName);
            if (map is BaiduMap bmap)
                bmap.AppKey = appKey;
            else if (map is AMap amap)
                amap.AppKey = appKey;
            else if (map is WeMap wmap)
                wmap.AppKey = appKey;

            if (appKey.IsNullOrEmpty()) ResultLog = $"未配置 {typeName} 的接口 Key，请先在下方填写并保存";
            else if (MapKeyStore.IsBuiltIn(typeName)) ResultLog = $"使用内置默认 Key（{MapKeyStore.Mask(appKey)}），可在下方替换为自己的 Key";

            var im = map as IMap;
            var addr = Address;
            var city = City;
            if (!GeoPoint.TryParse(Location, out var point) || !GeoPoint.TryParse(Location2, out var point2))
            {
                ResultLog = "经纬度格式非法，应为 \"经度,纬度\"，如：116.4,39.9";
                return;
            }

            Object? result = null;

            if (methodName == nameof(im.GetGeoAsync))
            {
                result = await im.GetGeoAsync(addr, city, SelectedCoordType, FormatAddress);
            }
            else if (methodName == nameof(im.GetReverseGeoAsync))
            {
                result = await im.GetReverseGeoAsync(point, SelectedCoordType);
            }
            else if (methodName == nameof(im.GetDistanceAsync))
            {
                result = await im.GetDistanceAsync(point, point2, SelectedCoordType);
            }
            else if (map is BaiduMap bd)
            {
                if (methodName == nameof(bd.PlaceSearchAsync))
                    result = await bd.PlaceSearchAsync(addr, null, city, SelectedCoordType, FormatAddress);
                else if (methodName == nameof(bd.ConvertAsync))
                    result = await bd.ConvertAsync(new[] { point }, SelectedCoordType, "bd09ll");
                else if (methodName == nameof(bd.IpLocationAsync))
                    result = await bd.IpLocationAsync(addr, SelectedCoordType);
            }
            else if (map is AMap am && methodName == nameof(am.GetAreaAsync))
            {
                result = (await am.GetAreaAsync(city))?.ToArray();
            }
            else
            {
                var ps = new Dictionary<String, Object>();
                if (methodName.Contains("address", StringComparison.OrdinalIgnoreCase)) ps["address"] = addr;
                if (methodName.Contains("city", StringComparison.OrdinalIgnoreCase)) ps["city"] = city;
                if (methodName.Contains("point", StringComparison.OrdinalIgnoreCase)) ps["point"] = point;

                // 兜底分支按方法名反射调用，服务商方法名来自静态表；裁剪下需保留公开方法
                var method = map.GetType().GetMethod(methodName);
                if (method == null) return;

                var task = map.InvokeWithParams(method, ps) as Task;
                if (task != null)
                {
                    await task;
                    result = task.GetValue("Result");
                }
            }

            ResultLog = result?.ToJson(true) ?? "无结果";
        }
        catch (Exception ex)
        {
            ex = ex.GetTrue();
            ResultLog = ex.ToString();
        }
    }

    /// <summary>清空日志</summary>
    [RelayCommand]
    private void ClearLog()
    {
        ResultLog = "";
    }

    /// <summary>保存当前服务商的接口 Key（本机加密保存）</summary>
    [RelayCommand]
    private void SaveKey()
    {
        var provider = SelectedMap;
        if (provider.IsNullOrEmpty())
        {
            ResultLog = "请先选择地图类型";
            return;
        }

        var key = AppKeyInput?.Trim();
        if (key.IsNullOrEmpty())
        {
            ResultLog = "Key 不能为空，如需恢复内置默认请点「清除」";
            return;
        }

        MapKeyStore.Set(provider, key);
        AppKeyInput = "";
        ResultLog = $"已保存 {provider} 的 Key（{MapKeyStore.Mask(key)}）";
    }

    /// <summary>清除当前服务商的 Key，回到内置默认</summary>
    [RelayCommand]
    private void ClearKey()
    {
        var provider = SelectedMap;
        if (provider.IsNullOrEmpty())
        {
            ResultLog = "请先选择地图类型";
            return;
        }

        MapKeyStore.Set(provider, null);
        AppKeyInput = "";
        ResultLog = MapKeyStore.IsBuiltIn(provider)
            ? $"已清除 {provider} 的自定义 Key，当前使用内置默认"
            : $"已清除 {provider} 的 Key，当前未配置";
    }
    #endregion
}
