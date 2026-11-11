using System;
using System.ComponentModel;
using NewLife.XCoder.Tools.Coord;

namespace XCoder.App.Tests;

/// <summary>坐标转换测试</summary>
public class CoordConverterTests
{
    [Fact]
    [DisplayName("北京 WGS84 转 GCJ02 偏移量符合预期")]
    public void Wgs84ToGcj02_Beijing_Offset()
    {
        var (lng, lat) = CoordConverter.Wgs84ToGcj02(116.404, 39.915);

        Assert.InRange(lng, 116.4099, 116.4106);
        Assert.InRange(lat, 39.9158, 39.9166);
    }

    [Fact]
    [DisplayName("WGS84 → GCJ02 → WGS84 往返误差小于 1e-6")]
    public void Gcj02_RoundTrip_IsAccurate()
    {
        var (gcjLng, gcjLat) = CoordConverter.Wgs84ToGcj02(121.4737, 31.2304);
        var (lng, lat) = CoordConverter.Gcj02ToWgs84(gcjLng, gcjLat);

        Assert.Equal(121.4737, lng, 6);
        Assert.Equal(31.2304, lat, 6);
    }

    [Fact]
    [DisplayName("BD09 往返转换误差小于 1e-5")]
    public void Bd09_RoundTrip_IsAccurate()
    {
        var (bdLng, bdLat) = CoordConverter.Gcj02ToBd09(116.404, 39.915);
        var (lng, lat) = CoordConverter.Bd09ToGcj02(bdLng, bdLat);

        Assert.Equal(116.404, lng, 5);
        Assert.Equal(39.915, lat, 5);
    }

    [Fact]
    [DisplayName("境外坐标不做偏移")]
    public void OutOfChina_KeepsOriginal()
    {
        var (lng, lat) = CoordConverter.Convert(-122.4194, 37.7749, "WGS84", "GCJ02");

        Assert.Equal(-122.4194, lng, 6);
        Assert.Equal(37.7749, lat, 6);
    }

    [Fact]
    [DisplayName("同坐标系转换原样返回")]
    public void SameCoordinateSystem_ReturnsSame()
    {
        var (lng, lat) = CoordConverter.Convert(116.404, 39.915, "gcj-02", "GCJ02");

        Assert.Equal(116.404, lng, 6);
        Assert.Equal(39.915, lat, 6);
    }

    [Fact]
    [DisplayName("坐标系统名称标准化")]
    public void Normalize_Names()
    {
        Assert.Equal("WGS84", CoordConverter.Normalize("gps"));
        Assert.Equal("GCJ02", CoordConverter.Normalize("火星"));
        Assert.Equal("BD09", CoordConverter.Normalize("bd09ll"));
        Assert.Equal("WGS84", CoordConverter.Normalize(null));
    }
}
