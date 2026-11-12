using System;
using System.Collections.Generic;
using Avalonia;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>树图项目</summary>
/// <param name="Key">唯一键（通常为完整路径）</param>
/// <param name="Weight">权重（通常为字节数）</param>
public readonly record struct TreemapItem(String Key, Double Weight);

/// <summary>树图方块</summary>
/// <param name="Key">唯一键；合并项为 <see cref="TreemapLayout.OtherKey"/></param>
/// <param name="Bounds">方块矩形</param>
/// <param name="Weight">权重</param>
/// <param name="IsOther">是否为合并的“其他”</param>
/// <param name="Count">合并项数量</param>
public readonly record struct TreemapTile(String Key, Rect Bounds, Double Weight, Boolean IsOther, Int32 Count);

/// <summary>Squarified 树图布局</summary>
/// <remarks>
/// 纯函数实现，便于单元测试：面积与权重成正比、方块互不重叠，
/// 过小的项目聚合为“其他”，避免碎片化与渲染压力。
/// </remarks>
public static class TreemapLayout
{
    /// <summary>合并项键名</summary>
    public const String OtherKey = "$other";

    /// <summary>计算布局</summary>
    /// <param name="items">项目集合</param>
    /// <param name="bounds">容器矩形</param>
    /// <param name="gap">方块间距</param>
    /// <param name="minRatio">单项最小占比，低于该值的项目合并</param>
    /// <param name="maxTiles">最大方块数（不含合并项）</param>
    /// <returns>方块集合，按权重从大到小</returns>
    public static IReadOnlyList<TreemapTile> Arrange(
        IReadOnlyList<TreemapItem> items,
        Rect bounds,
        Double gap = 2,
        Double minRatio = 0.008,
        Int32 maxTiles = 90)
    {
        if (items == null || items.Count == 0) return [];
        if (bounds.Width <= 1 || bounds.Height <= 1) return [];

        var valid = new List<Weighted>(items.Count);
        var total = 0.0;
        for (var i = 0; i < items.Count; i++)
        {
            var weight = items[i].Weight;
            if (Double.IsNaN(weight) || Double.IsInfinity(weight) || weight <= 0) continue;

            valid.Add(new Weighted(items[i].Key, weight, false, 0, i));
            total += weight;
        }

        if (total <= 0) return [];

        valid.Sort(static (a, b) =>
        {
            var result = b.Weight.CompareTo(a.Weight);
            return result != 0 ? result : a.Order.CompareTo(b.Order);
        });

        var limit = Math.Max(1, maxTiles);
        var threshold = minRatio * total;
        var kept = new List<Weighted>(Math.Min(valid.Count, limit));
        var merged = new List<Weighted>();

        foreach (var item in valid)
        {
            if (kept.Count < limit && item.Weight >= threshold)
            {
                kept.Add(item);
            }
            else
            {
                merged.Add(item);
            }
        }

        // 全部低于阈值（例如大量等大的子目录）时，保留前 limit 个，避免只剩一个“其他”
        if (kept.Count == 0 && merged.Count > 0)
        {
            var take = Math.Min(limit, merged.Count);
            kept.AddRange(merged.GetRange(0, take));
            merged.RemoveRange(0, take);
        }

        if (merged.Count > 0)
        {
            var otherWeight = 0.0;
            foreach (var item in merged) otherWeight += item.Weight;

            kept.Add(new Weighted(OtherKey, otherWeight, true, merged.Count, Int32.MaxValue));
        }

        var keptTotal = 0.0;
        foreach (var item in kept) keptTotal += item.Weight;
        if (keptTotal <= 0) return [];

        var scale = bounds.Width * bounds.Height / keptTotal;
        var result = new List<TreemapTile>(kept.Count);
        Squarify(kept, bounds, scale, gap, result);
        return result;
    }

    private static void Squarify(List<Weighted> items, Rect bounds, Double scale, Double gap, List<TreemapTile> output)
    {
        var areas = new Double[items.Count];
        for (var i = 0; i < items.Count; i++)
        {
            areas[i] = items[i].Weight * scale;
        }

        var x = bounds.X;
        var y = bounds.Y;
        var w = bounds.Width;
        var h = bounds.Height;
        var index = 0;

        while (index < items.Count && w > 0.01 && h > 0.01)
        {
            var vertical = w >= h;
            var side = vertical ? h : w;

            var start = index;
            var rowArea = 0.0;
            var best = Double.MaxValue;

            while (index < items.Count)
            {
                var next = rowArea + areas[index];
                var ratio = Worst(areas, start, index, next, side);
                if (ratio <= best + 1e-9)
                {
                    best = ratio;
                    rowArea = next;
                    index++;
                }
                else
                {
                    break;
                }
            }

            // 极端权重下避免空行造成死循环
            if (index == start)
            {
                index++;
                continue;
            }

            var thickness = side > 0 ? rowArea / side : 0;
            if (thickness <= 0)
            {
                index = start + 1;
                continue;
            }

            var offset = 0.0;
            for (var i = start; i < index; i++)
            {
                var length = areas[i] / thickness;
                var rect = vertical
                    ? new Rect(x, y + offset, thickness, length)
                    : new Rect(x + offset, y, length, thickness);
                offset += length;

                var tile = Inset(rect, gap);
                if (tile.Width > 0 && tile.Height > 0)
                {
                    output.Add(new TreemapTile(items[i].Key, tile, items[i].Weight, items[i].IsOther, items[i].Count));
                }
            }

            if (vertical)
            {
                x += thickness;
                w -= thickness;
            }
            else
            {
                y += thickness;
                h -= thickness;
            }
        }
    }

    private static Double Worst(Double[] areas, Int32 start, Int32 end, Double sum, Double side)
    {
        if (sum <= 0 || side <= 0) return Double.MaxValue;

        var result = 0.0;
        for (var i = start; i <= end && i < areas.Length; i++)
        {
            var area = areas[i];
            if (area <= 0) continue;

            var ratio = Math.Max(side * side * area / (sum * sum), sum * sum / (side * side * area));
            if (ratio > result) result = ratio;
        }

        return result;
    }

    private static Rect Inset(Rect rect, Double gap)
    {
        if (gap <= 0) return rect;

        var half = gap / 2;
        return new Rect(
            rect.X + half,
            rect.Y + half,
            Math.Max(0, rect.Width - gap),
            Math.Max(0, rect.Height - gap));
    }

    private readonly record struct Weighted(String Key, Double Weight, Boolean IsOther, Int32 Count, Int32 Order);
}
