using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NewLife;
using NewLife.XCoder.Tools.Gps;

namespace NewLife.XCoder.ViewModels;

/// <summary>GPS 辅助工具 ViewModel</summary>
public partial class GpsViewModel : ObservableObject
{
    #region 属性
    /// <summary>HEX 纬度（8字符）</summary>
    [ObservableProperty]
    private String _hexLat = "";

    /// <summary>HEX 经度（8字符）</summary>
    [ObservableProperty]
    private String _hexLong = "";

    /// <summary>HEX 合并输入（16字符）</summary>
    [ObservableProperty]
    private String _hexCombined = "";

    /// <summary>转换后纬度</summary>
    [ObservableProperty]
    private String _latitude = "";

    /// <summary>转换后经度</summary>
    [ObservableProperty]
    private String _longitude = "";

    /// <summary>合并坐标</summary>
    [ObservableProperty]
    private String _latLong = "";

    /// <summary>NMEA 粘贴内容</summary>
    [ObservableProperty]
    private String _nmeaText = "";

    /// <summary>NMEA 解析结果</summary>
    [ObservableProperty]
    private String _nmeaResult = "";
    #endregion

    #region 方法
    /// <summary>分离转换</summary>
    [RelayCommand]
    private void Convert()
    {
        var lat = HexLat?.Trim();
        var lng = HexLong?.Trim();

        if (lat.IsNullOrEmpty() || lng.IsNullOrEmpty()) return;

        var vLat = BitConverter.ToSingle(lat.ToHex(), 0);
        var vLng = BitConverter.ToSingle(lng.ToHex(), 0);

        Latitude = vLat.ToString();
        Longitude = vLng.ToString();
        LatLong = $"{vLat},{vLng}";
    }

    /// <summary>合并转换</summary>
    [RelayCommand]
    private void ConvertCombined()
    {
        var temp = HexCombined?.Trim();
        if (temp.IsNullOrEmpty() || temp.Length < 16) return;

        var lat = temp[..8];
        var lng = temp[8..];

        HexLat = lat;
        HexLong = lng;

        var vLat = BitConverter.ToSingle(lat.ToHex(), 0);
        var vLng = BitConverter.ToSingle(lng.ToHex(), 0);

        Latitude = vLat.ToString();
        Longitude = vLng.ToString();
        LatLong = $"{vLat},{vLng}";
    }

    /// <summary>清空</summary>
    [RelayCommand]
    private void Clear()
    {
        HexLat = "";
        HexLong = "";
        HexCombined = "";
        Latitude = "";
        Longitude = "";
        LatLong = "";
        NmeaText = "";
        NmeaResult = "";
    }

    /// <summary>把 LatLong（十进制度）反算为 16 位十六进制</summary>
    [RelayCommand]
    private void Generate()
    {
        var text = LatLong?.Trim();
        if (text.IsNullOrEmpty()) return;

        var parts = text.Split([',', '，', ' '], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return;

        if (!Single.TryParse(parts[0], out var lat) || !Single.TryParse(parts[1], out var lng)) return;

        HexLat = GpsParser.SingleToHex(lat);
        HexLong = GpsParser.SingleToHex(lng);
        HexCombined = HexLat + HexLong;
    }

    /// <summary>解析粘贴的 NMEA 语句，汇总首个定位与总里程</summary>
    [RelayCommand]
    private void ParseNmea()
    {
        var list = GpsParser.ParseNmeaBatch(NmeaText);
        if (list.Count == 0)
        {
            NmeaResult = "未解析到有效定位（检查校验和与定位状态）";
            return;
        }

        var first = list[0];
        var last = list[^1];
        var total = GpsParser.TotalDistance(list);

        Latitude = first.Latitude.ToString("F6");
        Longitude = first.Longitude.ToString("F6");
        LatLong = $"{first.Latitude:F6},{first.Longitude:F6}";

        var sats = list.Where(e => e.Satellites != null).Select(e => e.Satellites!.Value).DefaultIfEmpty(0).Max();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"有效定位：{list.Count} 条");
        sb.AppendLine($"首点：{first.Latitude:F6}, {first.Longitude:F6}（{first.Source}）");
        sb.AppendLine($"末点：{last.Latitude:F6}, {last.Longitude:F6}（{last.Source}）");
        if (first.Time != null) sb.AppendLine($"时间(UTC)：{first.Time:yyyy-MM-dd HH:mm:ss}");
        if (sats > 0) sb.AppendLine($"卫星数：{sats}");
        if (list.Where(e => e.Altitude != null).Select(e => e.Altitude!.Value).DefaultIfEmpty().Max() is var alt && alt > 0)
            sb.AppendLine($"海拔：{alt:F1} 米");
        sb.AppendLine($"轨迹里程：{total:F1} 米（{total / 1000:F3} 公里）");

        NmeaResult = sb.ToString().TrimEnd();
    }
    #endregion
}
