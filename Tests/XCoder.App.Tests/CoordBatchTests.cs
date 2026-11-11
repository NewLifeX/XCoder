using System;
using System.ComponentModel;
using NewLife.XCoder.Tools.Coord;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>坐标批量转换测试</summary>
public class CoordBatchTests
{
    [Fact]
    [DisplayName("解析正常行并记录行号与名称")]
    public void Parse_Works()
    {
        const String text = """
            # 注释行
            116.404,39.915,天安门
            121.4737,31.2304

            """;

        CoordBatch.Parse(text, out var points, out var failed);

        Assert.Equal(2, points.Count);
        Assert.Empty(failed);
        Assert.Equal(2, points[0].Index);
        Assert.Equal("天安门", points[0].Name);
        Assert.Equal(4, points[1].Index);
        Assert.Equal(121.4737, points[1].Lng, 4);
    }

    [Fact]
    [DisplayName("解析失败的行号被收集且不中断整批")]
    public void Parse_FailedLines()
    {
        const String text = """
            116.404,39.915
            abc,def
            121.4737
            """;

        CoordBatch.Parse(text, out var points, out var failed);

        Assert.Single(points);
        Assert.Equal(2, failed.Count);
        Assert.Contains(2, failed);
        Assert.Contains(3, failed);
    }

    [Theory]
    [DisplayName("空文本解析出空集合")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_Empty(String? text)
    {
        CoordBatch.Parse(text, out var points, out var failed);

        Assert.Empty(points);
        Assert.Empty(failed);
    }

    [Fact]
    [DisplayName("批量转换保持顺序并可输出 CSV")]
    public void Convert_And_ToCsv()
    {
        const String text = "116.404,39.915,天安门\n121.4737,31.2304,上海";

        CoordBatch.Parse(text, out var points, out _);
        var rows = CoordBatch.Convert(points, "WGS84", "GCJ02");
        var csv = CoordBatch.ToCsv(rows, "WGS84", "GCJ02");

        Assert.Equal(2, rows.Count);
        Assert.NotEqual(points[0].Lng, rows[0].Lng);
        Assert.Contains("新经度(GCJ02)", csv);
        Assert.Contains("天安门", csv);
        Assert.Equal(3, csv.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Fact]
    [DisplayName("同坐标系转换保持原值，空集合输出空文本")]
    public void Convert_SameSystem_And_Empty()
    {
        CoordBatch.Parse("116.404,39.915", out var points, out _);
        var rows = CoordBatch.Convert(points, "WGS84", "WGS84");

        Assert.Single(rows);
        Assert.Equal(116.404, rows[0].Lng, 6);
        Assert.Equal("", CoordBatch.ToCsv([], "WGS84", "GCJ02"));
        Assert.Empty(CoordBatch.Convert(null!, "WGS84", "GCJ02"));
    }

    [Fact]
    [DisplayName("名称含逗号时 CSV 加引号转义")]
    public void ToCsv_EscapesName()
    {
        CoordBatch.Parse("116.404,39.915,\"甲,乙\"", out var points, out _);
        var rows = CoordBatch.Convert(points, "WGS84", "GCJ02");
        var csv = CoordBatch.ToCsv(rows, "WGS84", "GCJ02");

        Assert.Contains("\"\"甲,乙\"\"", csv);
    }
}
