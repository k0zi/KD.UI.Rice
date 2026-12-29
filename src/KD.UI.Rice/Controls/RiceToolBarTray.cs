using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace KD.UI.Rice.Controls;

/// <summary>
/// Rows of <see cref="RiceToolBar"/>s at the top of a window. Each bar's <see cref="RiceToolBar.Band"/> is its row and <see cref="RiceToolBar.BandIndex"/> its place
/// in the row; dragging a bar by its grip moves it in its row, to another row or to a new row above or below the others.
/// A row short of room cuts its last bars, which then show their overflow menus. A right click lists the bars (by their
/// <see cref="RiceToolBar.Header"/>) to show or hide them, and locks them (<see cref="IsLocked"/>: no grips).
/// </summary>
public class RiceToolBarTray : Panel
{
    public static readonly StyledProperty<bool> IsLockedProperty =
        AvaloniaProperty.Register<RiceToolBarTray, bool>(nameof(IsLocked));

    /// <summary>The narrowest a bar of a full row gets: its grip and its overflow button.</summary>
    public static readonly StyledProperty<double> MinBarWidthProperty =
        AvaloniaProperty.Register<RiceToolBarTray, double>(nameof(MinBarWidth), 56);

    private readonly List<Row> _rows = [];
    private RiceToolBar? _dragged;

    static RiceToolBarTray()
    {
        AffectsMeasure<RiceToolBarTray>(MinBarWidthProperty);
    }

    public RiceToolBarTray()
    {
        AddHandler(ContextRequestedEvent, OnContextRequested);
    }

    /// <summary>The bars cannot be moved: they show no grip.</summary>
    public bool IsLocked
    {
        get => GetValue(IsLockedProperty);
        set => SetValue(IsLockedProperty, value);
    }

    /// <inheritdoc cref="MinBarWidthProperty"/>
    public double MinBarWidth
    {
        get => GetValue(MinBarWidthProperty);
        set => SetValue(MinBarWidthProperty, value);
    }

    /// <summary>The bars of the tray, row by row, each row from left to right (hidden bars left out).</summary>
    public IReadOnlyList<IReadOnlyList<RiceToolBar>> Bands => [.. Group().Select(r => (IReadOnlyList<RiceToolBar>)r)];

    /// <summary>The bar being dragged by its grip, if any.</summary>
    public RiceToolBar? DraggedToolBar => _dragged;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsLockedProperty)
        {
            foreach (var bar in Children.OfType<RiceToolBar>())
                bar.UpdateGrip();
        }
    }

    private List<List<RiceToolBar>> Group() =>
    [
        .. Children.OfType<RiceToolBar>().Where(b => b.IsVisible)
            .Select((bar, index) => (bar, index))
            .GroupBy(x => x.bar.Band).OrderBy(g => g.Key)
            .Select(g => g.OrderBy(x => x.bar.BandIndex).ThenBy(x => x.index).Select(x => x.bar).ToList()),
    ];

    protected override Size MeasureOverride(Size availableSize)
    {
        _rows.Clear();
        var room = availableSize.Width;
        var y = 0.0;
        var width = 0.0;
        foreach (var bars in Group())
        {
            foreach (var bar in bars)
                bar.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            var wanted = bars.Select(b => b.DesiredSize.Width).ToArray();
            var widths = (double[])wanted.Clone();
            if (double.IsFinite(room) && wanted.Sum() > room)
            {
                // The first bars keep their width; the later ones get what is left, at least MinBarWidth.
                var used = 0.0;
                for (var i = 0; i < bars.Count; i++)
                {
                    var rest = (bars.Count - i - 1) * Math.Min(MinBarWidth, wanted.Skip(i + 1).DefaultIfEmpty(0).Min());
                    widths[i] = Math.Max(Math.Min(MinBarWidth, wanted[i]), Math.Min(wanted[i], room - used - rest));
                    bars[i].Measure(new Size(widths[i], availableSize.Height));
                    used += widths[i];
                }
            }
            var height = bars.Max(b => b.DesiredSize.Height);
            _rows.Add(new Row(bars, widths, y, height));
            y += height;
            width = Math.Max(width, widths.Sum());
        }
        foreach (var other in Children.Where(c => c is not RiceToolBar))
            other.Measure(default);
        return new Size(width, y);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var row in _rows)
        {
            var x = 0.0;
            for (var i = 0; i < row.Bars.Count; i++)
            {
                // The last bar of a row reaches the end, so the row's background is one strip.
                var w = i == row.Bars.Count - 1 ? Math.Max(row.Widths[i], finalSize.Width - x) : row.Widths[i];
                row.Bars[i].Arrange(new Rect(x, row.Top, w, row.Height));
                x += row.Widths[i];
            }
        }
        foreach (var child in Children.Where(c => c is not RiceToolBar || !c.IsVisible))
            child.Arrange(default);
        return finalSize;
    }

    // ---- dragging a bar by its grip ----

    internal void BeginDrag(RiceToolBar bar, PointerPressedEventArgs e)
    {
        if (IsLocked)
            return;
        _dragged = bar;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragged is not null)
            MoveTo(_dragged, e.GetPosition(this));
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_dragged is null)
            return;
        _dragged = null;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragged = null;
    }

    /// <summary>
    /// Moves a bar to the place under a point of the tray: above the first row or below the last, a new row; in a row,
    /// before the first bar whose middle is right of the point.
    /// </summary>
    public void MoveTo(RiceToolBar bar, Point point)
    {
        if (!Children.Contains(bar))
            throw new ArgumentException("The bar is not in this tray.", nameof(bar));
        var rows = Group();
        var from = rows.FindIndex(r => r.Contains(bar));
        if (from < 0)
            return;
        var top = _rows.Count > 0 ? _rows[0].Top : 0;
        var bottom = _rows.Count > 0 ? _rows[^1].Top + _rows[^1].Height : 0;
        int target;
        var newRow = false;
        if (point.Y < top)
            (target, newRow) = (0, true);
        else if (point.Y >= bottom)
            (target, newRow) = (rows.Count, true);
        else
            target = Math.Max(0, _rows.FindIndex(r => point.Y >= r.Top && point.Y < r.Top + r.Height));
        // Out of a row of its own into a new row beside it: no move.
        if (newRow && rows[from].Count == 1 && (target == from || target == from + 1))
            return;

        var targetBars = newRow ? null : rows[Math.Min(target, rows.Count - 1)];
        rows[from].Remove(bar);
        if (targetBars is null)
            rows.Insert(target, [bar]);
        else
        {
            var index = targetBars.Count(b => b.Bounds.X + b.Bounds.Width / 2 < point.X);
            targetBars.Insert(index, bar);
        }
        rows.RemoveAll(r => r.Count == 0);
        for (var band = 0; band < rows.Count; band++)
        {
            for (var index = 0; index < rows[band].Count; index++)
            {
                var b = rows[band][index];
                if (b.Band != band)
                    b.Band = band;
                if (b.BandIndex != index)
                    b.BandIndex = index;
            }
        }
    }

    // ---- the menu of the bars ----

    private void OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (e.Handled || Children.OfType<RiceToolBar>().All(b => b.Header is null))
            return;
        BuildMenu().ShowAt(this, showAtPointer: true);
        e.Handled = true;
    }

    /// <summary>The right click menu: a check per bar with a header (shown or hidden), then "Lock the tool bars".</summary>
    internal MenuFlyout BuildMenu()
    {
        var menu = new MenuFlyout();
        foreach (var bar in Children.OfType<RiceToolBar>().Where(b => b.Header is not null))
        {
            var entry = new MenuItem { Header = bar.Header, ToggleType = MenuItemToggleType.CheckBox, IsChecked = bar.IsVisible };
            entry.Click += (_, _) => bar.IsVisible = !bar.IsVisible;
            menu.Items.Add(entry);
        }
        menu.Items.Add(new Separator());
        var locked = new MenuItem { Header = RiceStrings.ToolBarLock, ToggleType = MenuItemToggleType.CheckBox, IsChecked = IsLocked };
        locked.Click += (_, _) => IsLocked = !IsLocked;
        menu.Items.Add(locked);
        return menu;
    }

    private sealed record Row(List<RiceToolBar> Bars, double[] Widths, double Top, double Height);
}
