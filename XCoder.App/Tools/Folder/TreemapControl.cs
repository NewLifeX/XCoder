using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using NewLife.XCoder.Services;

namespace NewLife.XCoder.Tools.Folder;

/// <summary>磁盘树图控件：面积=体量，可下钻、可随扫描结果“撑大”</summary>
/// <remarks>
/// 自绘而非 ItemsControl：方块可达上百个且持续运动，自绘 + 手工插值可稳定 60fps。
/// 颜色全部来自主题令牌；方块文本按目标宽度截断，动画过程中不重复测量。
/// </remarks>
public sealed class TreemapControl : Control
{
    #region 常量
    private const Double PlaceholderSize = 1024 * 1024;
    private const Double TileRadius = 14;
    private const Double GrowSeconds = 0.24;
    private const Double EnterSeconds = 0.28;
    private const Double ExitSeconds = 0.18;

    /// <summary>待统计目录共同保留的展示份额，避免单个已知大项把其他条目挤没</summary>
    private const Double PendingShare = 0.32;
    private static readonly Cursor _handCursor = new(StandardCursorType.Hand);
    private static readonly Geometry _folderGeometry = Geometry.Parse("M2,5.5 L6.2,5.5 L7.6,7 L13,7 L13,12.5 L2,12.5 Z");
    private static readonly Geometry _fileGeometry = Geometry.Parse("M4,2 L9.5,2 L12.5,5 L12.5,12.5 L4,12.5 Z M9.5,2 L9.5,5 L12.5,5");
    #endregion

    #region 字段
    private readonly List<TileVisual> _tiles = [];
    private readonly List<TreemapTile> _layout = [];
    private readonly Dictionary<String, IBrush> _brushes = new(StringComparer.Ordinal);
    private readonly Dictionary<FileCategory, IBrush> _categoryFills = [];
    private readonly DispatcherTimer _pulseTimer;
    private FontFamily _fontFamily = FontFamily.Default;
    private IReadOnlyList<DiskNode> _items = [];
    private DiskNode? _parent;
    private DiskNode? _hover;
    private DiskNode? _selected;
    private Point _pointer;
    private Size _layoutSize;
    private Double _parentSize;
    private Double _otherSize;
    private Boolean _frameScheduled;
    private ThemeVariant? _theme;
    private IBrush? _veil;
    private IBrush? _volumeFill;
    private IBrush? _tooltipShadow;
    private IBrush? _badgeFill;
    private IBrush? _watermark;
    private IBrush? _hoverFill;
    private IBrush? _fileVeil;
    private IBrush? _iconFill;
    private IPen? _iconPen;
    private IPen? _borderPen;
    private IPen? _accentPen;
    private IPen? _knobPen;
    private IPen? _hatchPen;
    private IPen? _cachePen;
    private IPen? _tooltipPen;
    private Double _pulse;
    private String _lastClickKey = "";
    private Int64 _lastClickTime;
    private String _tooltipKey = "";
    private FormattedText[]? _tooltipLines;
    #endregion

    #region 事件
    /// <summary>进入目录（单击目录/磁盘方块）</summary>
    public event EventHandler<NodeEventArgs>? NodeActivated;

    /// <summary>选中方块</summary>
    public event EventHandler<NodeEventArgs>? NodeSelected;

    /// <summary>双击文件</summary>
    public event EventHandler<NodeEventArgs>? FileActivated;

    /// <summary>右键方块</summary>
    public event EventHandler<NodeEventArgs>? NodeContextRequested;
    #endregion

    #region 属性
    /// <summary>当前层父节点；父节点为“此电脑”时按磁盘卷绘制</summary>
    public DiskNode? ParentNode => _parent;

    /// <summary>当前显示的项目</summary>
    public IReadOnlyList<DiskNode> Items => _items;

    /// <summary>当前选中的节点</summary>
    public DiskNode? SelectedNode => _selected;

    /// <summary>最近一次布局结果（测试用）</summary>
    public IReadOnlyList<TreemapTile> Tiles => _layout;
    #endregion

    #region 构造
    /// <summary>实例化树图控件</summary>
    public TreemapControl()
    {
        ClipToBounds = true;
        Focusable = true;
        ActualThemeVariantChanged += (s, e) =>
        {
            _theme = null;
            _tooltipKey = "";
            InvalidateVisual();
        };

        _pulseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(140) };
        _pulseTimer.Tick += (s, e) =>
        {
            _pulse = (_pulse + 0.14) % 1;
            InvalidateVisual();
        };
        AttachedToVisualTree += (s, e) => UpdatePulseTimer();
        DetachedFromVisualTree += (s, e) => _pulseTimer.Stop();
    }
    #endregion

    #region 层级
    /// <summary>设置当前层</summary>
    /// <param name="parent">父节点</param>
    /// <param name="items">子项</param>
    /// <param name="origin">新层的动画起点（下钻时传被点击方块的矩形）</param>
    public void SetLevel(DiskNode? parent, IReadOnlyList<DiskNode> items, Rect? origin = null)
    {
        _parent = parent;
        _items = items ?? [];
        _hover = null;
        _tooltipKey = "";
        if (_selected != null && !_items.Contains(_selected)) _selected = null;

        Rebuild(origin);
    }

    /// <summary>数据变化后重排（尺寸变化会平滑过渡）</summary>
    public void Refresh()
    {
        if (_layoutSize.Width <= 1 || _layoutSize.Height <= 1) return;

        Rebuild(null);
    }

    /// <summary>取某节点当前方块矩形</summary>
    /// <param name="node">节点</param>
    /// <returns>矩形；不存在时返回 null</returns>
    public Rect? GetTileBounds(DiskNode node)
    {
        foreach (var item in _tiles)
        {
            if (!item.Removed && ReferenceEquals(item.Node, node)) return item.Current;
        }

        return null;
    }

    /// <summary>命中测试</summary>
    /// <param name="point">控件坐标</param>
    /// <returns>命中的节点</returns>
    public DiskNode? HitTest(Point point)
    {
        for (var i = _tiles.Count - 1; i >= 0; i--)
        {
            var item = _tiles[i];
            if (!item.Removed && item.Current.Contains(point)) return item.Node;
        }

        return null;
    }

    /// <summary>取节点显示权重</summary>
    /// <param name="node">节点</param>
    /// <returns>字节数（未测目录按 1MB 占位）</returns>
    public static Double DisplaySize(DiskNode node)
    {
        if (node == null) return 0;
        if (node.IsVolume) return node.TotalCapacity;

        var size = node.Size;
        if (!node.IsDirectory) return size;
        if (node.IsComplete) return size;

        // 有缓存时直接采用真实缓存值，随复核进度取实时值与缓存值的较大者，
        // 避免方块先从缓存大小塌缩再重新长大；完成后以实时值为准。
        var cached = node.CachedSize;
        if (cached > size) return cached;
        if (node.HasCache) return size;
        if (node.IsPending) return PlaceholderSize;

        return size;
    }

    /// <summary>布局时同步计算方块，保证首帧与无头测试都能拿到结果</summary>
    /// <param name="finalSize">最终尺寸</param>
    /// <returns>实际尺寸</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        Rebuild(null, finalSize);
        return size;
    }

    private void Rebuild(Rect? origin, Size? size = null)
    {
        var target = size ?? Bounds.Size;
        if (target.Width <= 1 || target.Height <= 1)
        {
            _layoutSize = target;
            return;
        }

        _layoutSize = target;
        var layout = ComputeLayout(target);
        _layout.Clear();
        _layout.AddRange(layout);

        var byKey = new Dictionary<String, DiskNode>(StringComparer.Ordinal);
        foreach (var node in _items) byKey[node.FullPath] = node;

        var now = Now;
        var old = new Dictionary<String, TileVisual>(StringComparer.Ordinal);
        foreach (var item in _tiles) old[item.Node.FullPath] = item;

        var next = new List<TileVisual>(layout.Count);
        foreach (var tile in layout)
        {
            // 零碎项目合并成的“其他”没有对应节点，补一个虚拟节点参与渲染与命中测试
            if (tile.IsOther && !byKey.ContainsKey(TreemapLayout.OtherKey))
                byKey[TreemapLayout.OtherKey] = DiskNode.CreateOther(
                    LocalizationService.Format("Other {0} items", tile.Count), (Int64)_otherSize, tile.Count);

            if (!byKey.TryGetValue(tile.Key, out var node)) continue;

            if (old.Remove(tile.Key, out var visual))
            {
                visual.Node = node;
                visual.From = visual.Current;
                visual.To = tile.Bounds;
                visual.Start = now;
                visual.Duration = GrowSeconds;
                visual.OpacityFrom = visual.Opacity;
                visual.OpacityTo = 1;
                visual.Removed = false;
                next.Add(visual);
            }
            else
            {
                var from = origin ?? tile.Bounds;
                next.Add(new TileVisual
                {
                    Node = node,
                    From = from,
                    To = tile.Bounds,
                    Current = from,
                    Start = now,
                    Duration = origin.HasValue ? EnterSeconds : 0,
                    OpacityFrom = origin.HasValue ? 0 : 1,
                    OpacityTo = 1,
                    Opacity = origin.HasValue ? 0 : 1,
                });
            }
        }

        // “其他”节点每次重建都会换实例，悬停对象需要指向新实例
        if (_hover is { IsOther: true } && byKey.TryGetValue(TreemapLayout.OtherKey, out var hoverOther)) _hover = hoverOther;

        // 旧的全部淡出
        foreach (var visual in old.Values)
        {
            visual.Removed = true;
            visual.From = visual.Current;
            visual.To = visual.Current;
            visual.Start = now;
            visual.Duration = ExitSeconds;
            visual.OpacityFrom = visual.Opacity;
            visual.OpacityTo = 0;
            next.Add(visual);
        }

        _tiles.Clear();
        _tiles.AddRange(next);

        var top = TopLevel.GetTopLevel(this);
        if (top == null)
        {
            foreach (var item in _tiles)
            {
                item.Current = item.To;
                item.Opacity = item.OpacityTo;
            }
        }
        else
        {
            RequestFrame();
        }

        UpdatePulseTimer();
        InvalidateVisual();
    }

    private void UpdatePulseTimer()
    {
        var pulse = false;
        foreach (var node in _items)
        {
            if (node.IsDirectory && node.IsPending && !node.IsCachePending)
            {
                pulse = true;
                break;
            }
        }

        if (pulse)
        {
            if (!_pulseTimer.IsEnabled) _pulseTimer.Start();
        }
        else
        {
            _pulseTimer.Stop();
        }
    }

    private List<TreemapTile> ComputeLayout(Size size)
    {
        var isVolume = _parent is { IsGroup: true };
        var items = new List<TreemapItem>(_items.Count);
        _parentSize = 0;

        if (isVolume)
        {
            foreach (var node in _items)
            {
                _parentSize += node.TotalCapacity;
                if (node.TotalCapacity > 0) items.Add(new TreemapItem(node.FullPath, node.TotalCapacity));
            }
        }
        else
        {
            var pending = new List<DiskNode>();
            var knownTotal = 0.0;
            foreach (var node in _items)
            {
                _parentSize += DisplaySize(node);
                if (node.IsDirectory && node.IsPending && node.Size <= 0 && !node.HasCache)
                    pending.Add(node);
                else
                    knownTotal += Math.Max(0, DisplaySize(node));
            }

            // 待统计目录先占一块固定的展示份额（组内均分），使它们从第一帧起就可见；
            // 有缓存的目录按真实值参与布局，不进入待统计均分。
            var reserve = pending.Count > 0 && knownTotal > 0;
            foreach (var node in _items)
            {
                Double weight;
                if (reserve && node.IsDirectory && node.IsPending && node.Size <= 0 && !node.HasCache)
                    weight = PendingShare / pending.Count;
                else if (reserve)
                    weight = DisplaySize(node) / knownTotal * (1 - PendingShare);
                else
                    weight = DisplaySize(node);

                if (weight > 0) items.Add(new TreemapItem(node.FullPath, weight));
            }
        }

        var tiles = TreemapLayout.Arrange(
            items,
            new Rect(0, 0, size.Width, size.Height),
            gap: 3,
            minRatio: 0.003,
            maxTiles: 96).ToList();

        // 布局权重在“待统计目录按份额占位”时并不等于字节数，合并项按真实展示大小另算
        _otherSize = 0;
        if (tiles.Exists(static e => e.IsOther))
        {
            var kept = new HashSet<String>(tiles.Where(e => !e.IsOther).Select(e => e.Key), StringComparer.Ordinal);
            foreach (var node in _items)
            {
                if (kept.Contains(node.FullPath)) continue;

                var display = DisplaySize(node);
                if (display > 0) _otherSize += display;
            }
        }

        return tiles;
    }
    #endregion

    #region 动画
    private static Double Now => Stopwatch.GetTimestamp() / (Double)Stopwatch.Frequency;

    private void RequestFrame()
    {
        if (_frameScheduled) return;

        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        _frameScheduled = true;
        top.RequestAnimationFrame(_ =>
        {
            _frameScheduled = false;
            Tick();
        });
    }

    private void Tick()
    {
        var now = Now;
        var active = false;

        for (var i = _tiles.Count - 1; i >= 0; i--)
        {
            var item = _tiles[i];
            var progress = item.Duration <= 0 ? 1 : Math.Clamp((now - item.Start) / item.Duration, 0, 1);
            var eased = 1 - Math.Pow(1 - progress, 3);

            item.Current = Lerp(item.From, item.To, eased);
            item.Opacity = item.OpacityFrom + (item.OpacityTo - item.OpacityFrom) * eased;

            if (progress < 1)
            {
                active = true;
            }
            else if (item.Removed)
            {
                _tiles.RemoveAt(i);
            }
        }

        InvalidateVisual();
        if (active) RequestFrame();
    }

    private static Rect Lerp(Rect from, Rect to, Double t) => new(
        from.X + (to.X - from.X) * t,
        from.Y + (to.Y - from.Y) * t,
        Math.Max(0, from.Width + (to.Width - from.Width) * t),
        Math.Max(0, from.Height + (to.Height - from.Height) * t));
    #endregion

    #region 渲染
    /// <summary>绘制</summary>
    /// <param name="context">绘图上下文</param>
    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (Bounds.Width < 2 || Bounds.Height < 2) return;
        if (_layoutSize != Bounds.Size) Rebuild(null);

        EnsureTheme();

        if (_layout.Count == 0)
        {
            var message = _parent is { IsGroup: true } ? "未发现可用磁盘" : "这里没有可显示的文件或目录";
            var text = NewText(message, 12, FontWeight.Normal, Brush("TextTertiary"), Bounds.Width - 40);
            context.DrawText(text, new Point((Bounds.Width - text.Width) / 2, (Bounds.Height - text.Height) / 2));
            return;
        }

        var isVolume = _parent is { IsGroup: true };
        foreach (var item in _tiles.OrderByDescending(e => e.To.Width * e.To.Height))
        {
            if (item.Opacity <= 0.01 || item.Current.Width < 1 || item.Current.Height < 1) continue;

            using (context.PushOpacity(item.Opacity))
            using (context.PushClip(new RoundedRect(item.Current, TileRadius, TileRadius)))
            {
                if (isVolume) DrawVolume(context, item);
                else DrawTile(context, item);
            }
        }

        DrawHover(context);
        DrawTooltip(context);
    }

    private void DrawTile(DrawingContext context, TileVisual item)
    {
        var rect = item.Current;
        var node = item.Node;
        var cached = node.IsCachePending;
        var scanning = node.IsPending && !cached;
        var isFile = !node.IsDirectory;

        context.DrawRectangle(GetCategoryFill(node.DominantCategory), null, rect);

        // 文件整体压暗，和目录拉开层次
        if (isFile && _fileVeil != null) context.DrawRectangle(_fileVeil, null, rect);
        if (_veil != null) context.DrawRectangle(_veil, null, rect);
        if (_hoverFill != null && ReferenceEquals(node, _hover)) context.DrawRectangle(_hoverFill, null, rect);

        if (scanning)
        {
            var step = 14.0;
            if (_hatchPen != null)
            {
                for (var x = rect.X - rect.Height; x < rect.Right; x += step)
                {
                    context.DrawLine(_hatchPen, new Point(x, rect.Bottom), new Point(x + rect.Height, rect.Y));
                }
            }
        }

        if (_borderPen != null) context.DrawRectangle(null, _borderPen, rect.Deflate(0.5), TileRadius, TileRadius);
        if (cached && _cachePen != null) context.DrawRectangle(null, _cachePen, rect.Deflate(1), TileRadius, TileRadius);

        var pad = rect.Width > 80 ? 10.0 : 6.0;
        var showIcon = rect.Width > 70 && rect.Height > 30;
        var textX = rect.X + pad + (showIcon ? 17 : 0);
        if (showIcon && _iconPen != null)
        {
            using (context.PushTransform(Matrix.CreateTranslation(rect.X + pad, rect.Y + 8)))
            {
                context.DrawGeometry(_iconFill, _iconPen, node.IsDirectory ? _folderGeometry : _fileGeometry);
            }
        }

        // 只有空间足够时才显示状态徽标，避免压住名称
        var showBadge = !node.IsOther && (scanning || cached || isFile) && rect.Width > 140 && rect.Height > 40;
        var nameSize = rect.Width > 240 && rect.Height > 110 ? 14.0 : 12.5;
        var nameWidth = rect.Right - pad - textX - (showBadge ? 72 : 0);
        var name = GetText(item, "name", node.Name, nameSize, FontWeight.SemiBold, Brush("TextPrimary"), nameWidth);
        if (name != null && rect.Width > 34 && rect.Height > 22)
        {
            context.DrawText(name, new Point(textX, rect.Y + 8));

            if (rect.Height > 40)
            {
                var shown = DisplaySize(node);
                var percent = _parentSize > 0 ? Math.Round(shown / _parentSize * 100) : 0;
                var metaText = node.IsOther
                    ? FolderScanner.FormatSize(node.Size)
                    : isFile
                        ? $"文件 · {FolderScanner.FormatSize(node.Size)} · {FileCategoryHelper.GetName(node.DominantCategory)}"
                        : cached
                            ? $"目录 · {FolderScanner.FormatSize((Int64)shown)} · 缓存"
                            : scanning
                                ? node.Size > 0 ? $"目录 · {FolderScanner.FormatSize((Int64)shown)} · 统计中" : "目录 · 统计中…"
                                : $"目录 · {FolderScanner.FormatSize((Int64)shown)} · {percent:0}%";
                var meta = GetText(item, "meta", metaText, 11, FontWeight.Normal, Brush("TextSecondary"), rect.Right - pad - textX);
                if (meta != null) context.DrawText(meta, new Point(textX, rect.Y + 10 + name.Height));
            }
        }

        if (showBadge)
        {
            var badgeText = scanning ? "统计中" : cached ? "缓存" : FileCategoryHelper.GetName(node.DominantCategory);
            var badgeBrush = scanning ? Brush("Warning") : cached ? Brush("Accent") : Brush("TextTertiary");
            var text = GetText(item, "state", badgeText, 10, FontWeight.Normal, badgeBrush, 72);
            if (text != null && _badgeFill != null)
            {
                var symbol = scanning || cached ? 10.0 : 0;
                var w = text.Width + 14 + symbol;
                var h = text.Height + 4;
                var x = rect.Right - w - 8;
                var y = rect.Y + 8;
                context.DrawRectangle(_badgeFill, null, new Rect(x, y, w, h), h / 2, h / 2);

                if (scanning)
                {
                    var alpha = 0.35 + 0.65 * (0.5 + 0.5 * Math.Sin(_pulse * Math.PI * 2));
                    using (context.PushOpacity(alpha))
                    {
                        context.DrawEllipse(Brush("Warning"), null, new Point(x + 7, y + h / 2), 2.5, 2.5);
                    }
                }
                else if (cached && _cachePen != null)
                {
                    var cx = x + 7;
                    var cy = y + h / 2;
                    context.DrawEllipse(null, _cachePen, new Point(cx, cy), 3.2, 3.2);
                    context.DrawLine(_cachePen, new Point(cx, cy), new Point(cx, cy - 2));
                    context.DrawLine(_cachePen, new Point(cx, cy), new Point(cx + 1.6, cy));
                }

                context.DrawText(text, new Point(x + 7 + symbol, y + 2));
            }
        }
    }

    private void DrawVolume(DrawingContext context, TileVisual item)
    {
        var rect = item.Current;
        var node = item.Node;

        if (_volumeFill != null) context.DrawRectangle(_volumeFill, null, rect);
        if (_hoverFill != null && ReferenceEquals(node, _hover)) context.DrawRectangle(_hoverFill, null, rect);
        if (_watermark != null && rect.Width > 160 && rect.Height > 120)
        {
            var letter = GetText(item, "letter", node.DriveLetter, Math.Clamp(rect.Height * 0.42, 48, 128),
                FontWeight.Bold, _watermark, rect.Width);
            if (letter != null) context.DrawText(letter, new Point(rect.Right - letter.Width - 14, rect.Bottom - letter.Height + 6));
        }

        var pad = Math.Min(18, Math.Max(10, rect.Width * 0.035));
        var x = rect.X + pad;
        var y = rect.Y + pad;
        var w = rect.Width - pad * 2;
        if (w <= 20) return;

        if (_borderPen != null) context.DrawRectangle(null, _borderPen, rect.Deflate(0.5), TileRadius, TileRadius);

        var ready = node.IsReady && node.TotalCapacity > 0;
        var title = node.VolumeLabel.Length > 0 ? node.VolumeLabel : node.DriveLetter.Length > 0 ? "本地磁盘" : node.Name;

        // 盘符徽标
        var badge = 28.0;
        if (_badgeFill != null && rect.Width > 120)
        {
            context.DrawRectangle(_badgeFill, null, new Rect(x, y, badge, badge), 8, 8);
            var letter = GetText(item, "badgeLetter", node.DriveLetter, 13, FontWeight.Bold, Brush("TextPrimary"), badge - 4);
            if (letter != null) context.DrawText(letter, new Point(x + (badge - letter.Width) / 2, y + (badge - letter.Height) / 2));
        }

        var titleX = rect.Width > 120 ? x + badge + 9 : x;
        var titleText = GetText(item, "title", title, 13, FontWeight.SemiBold, Brush("TextPrimary"), Math.Max(10, rect.Right - pad - titleX));
        if (titleText != null) context.DrawText(titleText, new Point(titleX, y + 1));

        var pathText = GetText(item, "path", node.FullPath, 10.5, FontWeight.Normal, Brush("TextTertiary"), Math.Max(10, rect.Right - pad - titleX));
        if (pathText != null) context.DrawText(pathText, new Point(titleX, y + 17));

        if (!ready)
        {
            var notReady = GetText(item, "notReady", "未就绪 · 连接后可进入", 12, FontWeight.Normal, Brush("TextSecondary"), w);
            if (notReady != null) context.DrawText(notReady, new Point(x, y + 52));
            return;
        }

        var percent = node.TotalCapacity > 0 ? (Int32)Math.Round(node.UsedSize * 100.0 / node.TotalCapacity) : 0;
        percent = Math.Clamp(percent, 0, 100);
        var levelBrush = percent >= 88 ? Brush("Danger") : percent >= 70 ? Brush("Warning") : Brush("Accent");
        var stateBrush = percent >= 70 ? levelBrush : Brush("TextPrimary");

        var pctSize = Math.Clamp(rect.Height * 0.11, 26, 46);
        var pct = GetText(item, "pct", percent + "%", pctSize, FontWeight.Bold, stateBrush, w);
        var pctY = y + 38;
        if (pct != null)
        {
            context.DrawText(pct, new Point(x - 1, pctY));
            var suffix = GetText(item, "pctSuffix", "已用", 10.5, FontWeight.Normal, Brush("TextSecondary"), 40);
            if (suffix != null) context.DrawText(suffix, new Point(x + pct.Width + 3, pctY + pct.Height - suffix.Height - 4));
        }

        var subY = pctY + (pct?.Height ?? pctSize) + 1;
        var sub = GetText(item, "sub", $"{FolderScanner.FormatSize(node.UsedSize)} / {FolderScanner.FormatSize(node.TotalCapacity)} · 可用 {FolderScanner.FormatSize(node.FreeSpace)}",
            11, FontWeight.Normal, Brush("TextSecondary"), w);
        if (sub != null) context.DrawText(sub, new Point(x, subY));

        // 迷你马赛克：上次扫描的顶层目录分布
        var meterY = rect.Bottom - pad - 26;
        var miniTop = subY + (sub?.Height ?? 12) + 12;
        var miniHeight = meterY - 12 - miniTop;
        if (miniHeight > 34)
        {
            if (node.Children.Count > 0)
            {
                DrawVolumePreview(context, node, new Rect(x, miniTop, w, miniHeight));
            }
            else
            {
                var hint = GetText(item, "emptyHint", "尚未扫描 · 点击进入后逐层统计", 10.5, FontWeight.Normal, Brush("TextTertiary"), w);
                if (hint != null) context.DrawText(hint, new Point(rect.X + pad, miniTop));
            }
        }

        if (meterY < subY + 40 || rect.Height < 150) return;

        var pctValue = node.TotalCapacity > 0 ? Math.Clamp(node.UsedSize / (Double)node.TotalCapacity, 0, 1) : 0;
        var track = new Rect(x, meterY, w, 7);
        context.DrawRectangle(Brush("BgSubtle"), null, track, 3.5, 3.5);
        var usedWidth = Math.Max(0, track.Width * pctValue);
        if (usedWidth > 0)
        {
            context.DrawRectangle(levelBrush, null, new Rect(track.X, track.Y, usedWidth, track.Height), 3.5, 3.5);
        }
        if (_knobPen != null)
        {
            context.DrawEllipse(Brush("BgSurface"), _knobPen, new Point(track.X + usedWidth, track.Center.Y), 6, 6);
        }

        var left = GetText(item, "legendL", "已用", 10, FontWeight.Normal, Brush("TextTertiary"), 40);
        if (left != null) context.DrawText(left, new Point(x, meterY + 10));
        var right = GetText(item, "legendR", "总容量 " + FolderScanner.FormatSize(node.TotalCapacity), 10, FontWeight.Normal, Brush("TextTertiary"), w);
        if (right != null) context.DrawText(right, new Point(rect.Right - pad - right.Width, meterY + 10));
    }

    private void DrawVolumePreview(DrawingContext context, DiskNode volume, Rect area)
    {
        var children = volume.Children;
        if (children.Count == 0) return;

        var items = new List<TreemapItem>();
        var map = new Dictionary<String, DiskNode>(StringComparer.Ordinal);
        foreach (var child in children)
        {
            var weight = Math.Max(DisplaySize(child), 1);
            items.Add(new TreemapItem(child.FullPath, weight));
            map[child.FullPath] = child;
        }

        var tiles = TreemapLayout.Arrange(items, area, gap: 3, minRatio: 0.01, maxTiles: 24);
        foreach (var tile in tiles)
        {
            var brush = tile.IsOther || !map.TryGetValue(tile.Key, out var child)
                ? GetCategoryFill(FileCategory.Other)
                : GetCategoryFill(child.DominantCategory);
            context.DrawRectangle(brush, null, tile.Bounds, 4, 4);
        }
    }

    private void DrawHover(DrawingContext context)
    {
        if (_hover == null || _accentPen == null) return;

        foreach (var item in _tiles)
        {
            if (item.Removed || !ReferenceEquals(item.Node, _hover)) continue;

            context.DrawRectangle(null, _accentPen, item.Current.Deflate(1), TileRadius, TileRadius);
            break;
        }
    }

    private void DrawTooltip(DrawingContext context)
    {
        EnsureTooltip();
        var lines = _tooltipLines;
        if (lines == null || _hover == null) return;

        var width = 0.0;
        foreach (var line in lines) width = Math.Max(width, line.Width);
        width = Math.Min(width + 20, Math.Min(360, Bounds.Width - 16));
        var height = 14.0;
        foreach (var line in lines) height += line.Height + 2;

        var x = _pointer.X + 14;
        var y = _pointer.Y + 14;
        if (x + width > Bounds.Width - 6) x = _pointer.X - width - 12;
        if (y + height > Bounds.Height - 6) y = _pointer.Y - height - 12;
        x = Math.Max(6, Math.Min(x, Bounds.Width - width - 6));
        y = Math.Max(6, Math.Min(y, Bounds.Height - height - 6));

        var rect = new Rect(x, y, width, height);
        if (_tooltipShadow != null) context.DrawRectangle(_tooltipShadow, null, rect.Translate(new Vector(2, 3)), 10, 10);
        context.DrawRectangle(Brush("BgSurface"), _tooltipPen, rect, 10, 10);

        var lineY = y + 7;
        foreach (var line in lines)
        {
            context.DrawText(line, new Point(x + 10, lineY));
            lineY += line.Height + 2;
        }
    }

    private void EnsureTooltip()
    {
        var node = _hover;
        if (node == null)
        {
            _tooltipLines = null;
            return;
        }

        var isVolume = node.IsVolume;
        var size = isVolume ? node.TotalCapacity : DisplaySize(node);
        var key = node.FullPath + "|" + size + "|" + node.Size + "|" + node.CachedSize + "|" + node.IsPending + "|" + node.IsComplete + "|" + (Int32)(_theme ?? ThemeVariant.Default).GetHashCode();
        if (key == _tooltipKey && _tooltipLines != null) return;
        _tooltipKey = key;

        var maxWidth = Math.Min(340, Bounds.Width - 36);
        var lines = new List<FormattedText>
        {
            NewText(node.Name, 12, FontWeight.SemiBold, Brush("TextPrimary"), maxWidth),
        };

        var percent = _parentSize > 0 ? Math.Round(size / _parentSize * 100) : 0;
        var state = node.IsCachePending ? " · 缓存复核" : node.IsPending ? node.Size > 0 ? " · 统计中" : " · 统计中…" : "";
        var meta = isVolume
            ? $"容量 {FolderScanner.FormatSize(node.TotalCapacity)} · 已用 {FolderScanner.FormatSize(node.UsedSize)}（{percent:0}%）"
            : node.IsOther
                ? $"{FolderScanner.FormatSize((Int64)size)} · 合并的零碎项目"
                : node.IsDirectory
                    ? $"{FolderScanner.FormatSize((Int64)size)} · 目录 · 占本层 {percent:0}%{state}"
                    : $"{FolderScanner.FormatSize((Int64)size)} · 文件 · {FileCategoryHelper.GetName(node.DominantCategory)}";
        lines.Add(NewText(meta, 11, FontWeight.Normal, Brush("TextSecondary"), maxWidth));

        if (!node.IsOther)
        {
            lines.Add(NewText(node.FullPath, 10, FontWeight.Normal, Brush("TextTertiary"), maxWidth));
        }

        _tooltipLines = [.. lines];
    }

    private FormattedText NewText(String text, Double size, FontWeight weight, IBrush brush, Double maxWidth)
    {
        return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(_fontFamily, FontStyle.Normal, weight), size, brush)
        {
            MaxTextWidth = Math.Max(1, maxWidth),
            MaxLineCount = 1,
            Trimming = TextTrimming.CharacterEllipsis,
        };
    }

    private FormattedText? GetText(TileVisual item, String key, String text, Double size, FontWeight weight, IBrush brush, Double maxWidth)
    {
        if (!item.Texts.TryGetValue(key, out var cache))
        {
            cache = new TextCache();
            item.Texts[key] = cache;
        }

        if (cache.Value == null || cache.Text != text || Math.Abs(cache.Size - size) > 0.01 || Math.Abs(cache.MaxWidth - maxWidth) > 8)
        {
            cache.Text = text;
            cache.Size = size;
            cache.MaxWidth = maxWidth;
            cache.Value = NewText(text, size, weight, brush, maxWidth);
        }

        return cache.Value;
    }
    #endregion

    #region 主题
    private void EnsureTheme()
    {
        var theme = ActualThemeVariant;
        if (_theme == theme && _brushes.Count > 0) return;

        _theme = theme;
        _brushes.Clear();
        _categoryFills.Clear();

        var dark = theme == ThemeVariant.Dark;
        var veilColor = dark ? Color.FromArgb(0x26, 0, 0, 0) : Color.FromArgb(0x10, 0, 0, 0);
        _veil = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(0, veilColor.R, veilColor.G, veilColor.B), 0),
                new GradientStop(veilColor, 1),
            },
        };

        var fillA = GetColor("BgSurface2", Color.FromRgb(18, 26, 38));
        var fillB = GetColor("BgSubtle", Color.FromRgb(27, 38, 54));
        _volumeFill = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(fillA, 0),
                new GradientStop(fillB, 1),
            },
        };

        _tooltipShadow = new SolidColorBrush(Color.FromArgb(dark ? (Byte)0x66 : (Byte)0x24, 0, 0, 0));

        _borderPen = new Pen(Brush("BorderDefault"), 1);
        _accentPen = new Pen(Brush("Accent"), 2);
        _knobPen = new Pen(Brush("BorderStrong"), 1);
        _tooltipPen = new Pen(Brush("BorderStrong"), 1);
        _hatchPen = new Pen(new SolidColorBrush(dark ? Color.FromArgb(0x18, 255, 255, 255) : Color.FromArgb(0x20, 0, 0, 0)), 1);
        var accentColor = GetColor("Accent", Color.FromRgb(61, 155, 240));
        _cachePen = new Pen(
            new SolidColorBrush(Color.FromArgb(dark ? (Byte)0xAA : (Byte)0x88, accentColor.R, accentColor.G, accentColor.B)),
            1,
            new DashStyle([3, 3], 0));
        _badgeFill = new SolidColorBrush(dark ? Color.FromArgb(0x3A, 255, 255, 255) : Color.FromArgb(0x18, 22, 40, 63));
        _watermark = new SolidColorBrush(dark ? Color.FromArgb(0x18, 230, 237, 247) : Color.FromArgb(0x0F, 22, 40, 63));
        _hoverFill = new SolidColorBrush(dark ? Color.FromArgb(0x12, 255, 255, 255) : Color.FromArgb(0x0A, 22, 40, 63));
        _fileVeil = new SolidColorBrush(dark ? Color.FromArgb(0x38, 10, 15, 24) : Color.FromArgb(0x38, 248, 250, 253));
        _iconFill = new SolidColorBrush(dark ? Color.FromArgb(0x40, 230, 237, 247) : Color.FromArgb(0x38, 22, 40, 63));
        _iconPen = new Pen(Brush("TextSecondary"), 1);

        if (TryGet("FontUI", out var font) && font is FontFamily family) _fontFamily = family;

        _tooltipKey = "";
    }

    private IBrush Brush(String key)
    {
        if (_brushes.TryGetValue(key, out var brush)) return brush;

        brush = TryGet(key, out var value) && value is IBrush found ? found : Brushes.Gray;
        _brushes[key] = brush;
        return brush;
    }

    private Color GetColor(String key, Color fallback)
    {
        if (!TryGet(key, out var value)) return fallback;

        return value switch
        {
            Color color => color,
            ISolidColorBrush brush => brush.Color,
            _ => fallback,
        };
    }

    private Boolean TryGet(String key, out Object? value)
    {
        // 自绘控件不在 XAML 资源链里时，控件级查找可能落空，需要回退到应用资源
        if (Application.Current != null && Application.Current.TryGetResource(key, ActualThemeVariant, out value)) return true;

        return TryGetResource(key, ActualThemeVariant, out value);
    }

    private IBrush GetCategoryFill(FileCategory category)
    {
        if (_categoryFills.TryGetValue(category, out var brush)) return brush;

        var color = GetColor(FileCategoryHelper.GetColorKey(category), Color.FromRgb(90, 110, 134));
        var dark = _theme == ThemeVariant.Dark;
        var alphaA = dark ? (Byte)0x78 : (Byte)0x22;
        var alphaB = dark ? (Byte)0x52 : (Byte)0x3A;
        brush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.4, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(alphaA, color.R, color.G, color.B), 0),
                new GradientStop(Color.FromArgb(alphaB, color.R, color.G, color.B), 1),
            },
        };
        _categoryFills[category] = brush;
        return brush;
    }
    #endregion

    #region 输入
    /// <summary>指针移动</summary>
    /// <param name="e">事件参数</param>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        _pointer = e.GetPosition(this);
        var hit = HitTest(_pointer);
        if (!ReferenceEquals(hit, _hover))
        {
            _hover = hit;
            _tooltipKey = "";
            Cursor = hit is { IsDirectory: true } ? _handCursor : Cursor.Default;
        }

        InvalidateVisual();
    }

    /// <summary>指针离开</summary>
    /// <param name="e">事件参数</param>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);

        _hover = null;
        _tooltipLines = null;
        _tooltipKey = "";
        Cursor = Cursor.Default;
        InvalidateVisual();
    }

    /// <summary>指针按下</summary>
    /// <param name="e">事件参数</param>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        var point = e.GetCurrentPoint(this);
        var node = HitTest(point.Position);
        if (node == null || node.IsOther) return;

        if (point.Properties.IsRightButtonPressed)
        {
            NodeContextRequested?.Invoke(this, new NodeEventArgs(node));
            e.Handled = true;
            return;
        }

        if (!point.Properties.IsLeftButtonPressed) return;

        _selected = node;
        NodeSelected?.Invoke(this, new NodeEventArgs(node));

        var now = Environment.TickCount64;
        var isDouble = String.Equals(_lastClickKey, node.FullPath, StringComparison.Ordinal) && now - _lastClickTime < 450;
        if (isDouble)
        {
            _lastClickTime = 0;
            _lastClickKey = "";
            if (!node.IsDirectory) FileActivated?.Invoke(this, new NodeEventArgs(node));
        }
        else
        {
            _lastClickTime = now;
            _lastClickKey = node.FullPath;
            if (node.IsDirectory) NodeActivated?.Invoke(this, new NodeEventArgs(node));
        }

        InvalidateVisual();
        e.Handled = true;
    }
    #endregion

    #region 内部类型
    private sealed class TileVisual
    {
        public DiskNode Node = null!;
        public Rect From;
        public Rect To;
        public Rect Current;
        public Double Start;
        public Double Duration;
        public Double OpacityFrom = 1;
        public Double OpacityTo = 1;
        public Double Opacity = 1;
        public Boolean Removed;
        public readonly Dictionary<String, TextCache> Texts = new(StringComparer.Ordinal);
    }

    private sealed class TextCache
    {
        public String Text = "";
        public Double Size;
        public Double MaxWidth;
        public FormattedText? Value;
    }
    #endregion
}

/// <summary>节点事件参数</summary>
public sealed class NodeEventArgs : EventArgs
{
    /// <summary>节点</summary>
    public DiskNode Node { get; }

    /// <summary>实例化</summary>
    /// <param name="node">节点</param>
    public NodeEventArgs(DiskNode node) => Node = node;
}
