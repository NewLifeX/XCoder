using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using NewLife.XCoder.Tools.Folder;
using Xunit;

namespace XCoder.App.UiTests;

/// <summary>磁盘树图的布局行为</summary>
public class FolderTreemapTests
{
    [Fact]
    [DisplayName("有缓存的目录按真实大小参与布局")]
    public async Task CachedItems_UseRealProportions()
    {
        var root = Path.Combine(Path.GetTempPath(), "xcoder-cache-layout-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        var parent = DiskNode.CreateDirectory("root", root, null);
        var big = DiskNode.CreateDirectory("big", Path.Combine(root, "big"), parent);
        var small = DiskNode.CreateDirectory("small", Path.Combine(root, "small"), parent);
        big.ApplyCacheHint(800 * 1024, 10, 2, null);
        small.ApplyCacheHint(200 * 1024, 2, 1, null);

        try
        {
            await UiSession.Run(() =>
            {
                var map = new TreemapControl();
                var window = new Window { Width = 800, Height = 500, Content = map };
                window.Show();
                try
                {
                    map.SetLevel(parent, [big, small]);
                    Assert.Equal(2, map.Tiles.Count);

                    var bigTile = map.Tiles.First(e => e.Key.EndsWith("big", StringComparison.Ordinal));
                    var smallTile = map.Tiles.First(e => e.Key.EndsWith("small", StringComparison.Ordinal));
                    var total = bigTile.Bounds.Width * bigTile.Bounds.Height + smallTile.Bounds.Width * smallTile.Bounds.Height;
                    var share = bigTile.Bounds.Width * bigTile.Bounds.Height / total;
                    Assert.InRange(share, 0.7, 0.9);
                }
                finally
                {
                    window.Close();
                }
            });
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    [DisplayName("单个已知大项不会挤掉待统计目录")]
    public async Task PendingItems_StayVisible()
    {
        var root = Path.Combine(Path.GetTempPath(), "xcoder-treemap-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            for (var i = 0; i < 20; i++)
            {
                Directory.CreateDirectory(Path.Combine(root, "dir" + i));
            }
            using (var stream = File.Create(Path.Combine(root, "big.bin")))
            {
                stream.SetLength(200L * 1024 * 1024);
            }

            await UiSession.Run(() =>
            {
                using var scanner = new DiskScanner();
                var tree = scanner.BuildTree([new FolderDrive(root, "", 0, 0, true)]);
                var volume = tree.Children[0];
                scanner.LoadLevelAsync(volume).GetAwaiter().GetResult();

                var map = new TreemapControl();
                var window = new Window { Width = 900, Height = 600, Content = map };
                window.Show();
                try
                {
                    var items = volume.Children.Concat(volume.Files).ToList();
                    map.SetLevel(volume, items);

                    Assert.Equal(21, map.Tiles.Count);
                    var area = map.Bounds.Width * map.Bounds.Height;
                    var largest = map.Tiles.Max(e => e.Bounds.Width * e.Bounds.Height) / area;
                    Assert.True(largest < 0.8, $"最大方块占 {largest:P0}，待统计目录被挤掉");
                }
                finally
                {
                    window.Close();
                }
            });
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
