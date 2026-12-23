using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace KD.UI.Rice.Controls.Markdowns;

/// <summary>
/// The top level blocks of a long document, one under the other like a stack panel, but a block's controls are only
/// made once it scrolls near the view: the rest is room of an estimated height. Made blocks stay, in reading order, so
/// selection, anchors and highlights work as in a fully made document.
/// </summary>
internal sealed class MarkdownLazyPanel : Panel
{
    /// <summary>A block: how to make its control, and how tall it is guessed to be at a width before that.</summary>
    internal sealed class Entry(Func<Control?> create, Func<double, double> estimate)
    {
        public Func<Control?> Create { get; } = create;

        public Func<double, double> Estimate { get; } = estimate;

        public bool IsRealized { get; set; }

        public Control? Control { get; set; }
    }

    private readonly List<Entry> _entries;
    private ScrollViewer? _scroller;
    private bool _updatePending;

    public MarkdownLazyPanel(List<Entry> entries, double spacing)
    {
        _entries = entries;
        Spacing = spacing;
    }

    public double Spacing { get; }

    /// <summary>How many blocks have their controls made (tests).</summary>
    public int RealizedCount { get; private set; }

    public int Count => _entries.Count;

    /// <summary>Makes the controls of the blocks up to this one (and every one before it); true if any was made.</summary>
    public bool RealizeThrough(int index)
    {
        index = Math.Min(index, _entries.Count - 1);
        var changed = false;
        for (var i = RealizedCount; i <= index; i++)
        {
            var entry = _entries[i];
            entry.Control = entry.Create();
            entry.IsRealized = true;
            if (entry.Control is { } control)
                Children.Add(control);
            RealizedCount = i + 1;
            changed = true;
        }
        if (changed)
            InvalidateMeasure();
        return changed;
    }

    public bool RealizeAll() => RealizeThrough(_entries.Count - 1);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _scroller = FindScroller();
        _scroller?.ScrollChanged += OnScrollChanged;
        ScheduleUpdate();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _scroller?.ScrollChanged -= OnScrollChanged;
        _scroller = null;
    }

    private ScrollViewer? FindScroller()
    {
        for (var parent = this.GetVisualParent(); parent is not null; parent = parent.GetVisualParent())
            if (parent is ScrollViewer scroller)
                return scroller;
        return null;
    }

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e) => ScheduleUpdate();

    private void ScheduleUpdate()
    {
        if (_updatePending)
            return;
        _updatePending = true;
        Dispatcher.UIThread.Post(Update, DispatcherPriority.Loaded);
    }

    /// <summary>Makes the blocks that reach into the view or the next screen of it.</summary>
    private void Update()
    {
        _updatePending = false;
        if (RealizedCount >= _entries.Count || !this.IsAttachedToVisualTree())
            return;
        if (_scroller is null)
        {
            // Nothing scrolls it: all of it is seen.
            RealizeAll();
            return;
        }
        var viewport = _scroller.Viewport.Height > 0 ? _scroller.Viewport.Height : 800;
        var top = this.TranslatePoint(default, _scroller)?.Y ?? 0;
        // The bottom of the view and one more screen below it, in this panel.
        var limit = viewport * 2 - top;
        var y = Bottom();
        var width = Bounds.Width > 0 ? Bounds.Width : 600;
        var through = RealizedCount - 1;
        for (var i = RealizedCount; i < _entries.Count && y < limit; i++)
        {
            y += _entries[i].Estimate(width) + Spacing;
            through = i;
        }
        if (through >= RealizedCount)
            RealizeThrough(through);
    }

    /// <summary>Where the made blocks end in the last layout.</summary>
    private double Bottom()
    {
        var y = 0.0;
        for (var i = 0; i < RealizedCount; i++)
            if (_entries[i].Control is { } control)
                y += control.DesiredSize.Height + Spacing;
        return y;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = 0.0;
        var height = 0.0;
        var any = false;
        var child = new Size(availableSize.Width, double.PositiveInfinity);
        foreach (var entry in _entries)
        {
            double h;
            if (entry.IsRealized)
            {
                if (entry.Control is not { } control)
                    continue;
                control.Measure(child);
                width = Math.Max(width, control.DesiredSize.Width);
                h = control.DesiredSize.Height;
            }
            else
                h = entry.Estimate(double.IsFinite(availableSize.Width) ? availableSize.Width : 600);
            height += (any ? Spacing : 0) + h;
            any = true;
        }
        // Measured again after the blocks near the view are made.
        if (RealizedCount < _entries.Count)
            ScheduleUpdate();
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var y = 0.0;
        var any = false;
        foreach (var entry in _entries)
        {
            double h;
            if (entry.IsRealized)
            {
                if (entry.Control is not { } control)
                    continue;
                h = control.DesiredSize.Height;
                control.Arrange(new Rect(0, y + (any ? Spacing : 0), finalSize.Width, h));
            }
            else
                h = entry.Estimate(finalSize.Width);
            y += (any ? Spacing : 0) + h;
            any = true;
        }
        return finalSize;
    }
}
