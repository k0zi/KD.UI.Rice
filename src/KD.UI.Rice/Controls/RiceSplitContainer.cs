using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace KD.UI.Rice.Controls;

/// <summary>Which panel of a <see cref="RiceSplitContainer"/> keeps its size when the container is resized.</summary>
public enum RiceFixedPanel
{
    /// <summary>Neither: both grow and shrink in proportion (the ratio stays).</summary>
    None,
    /// <summary>The first panel keeps its size, the second takes the change.</summary>
    Panel1,
    /// <summary>The second panel keeps its size, the first takes the change.</summary>
    Panel2,
}

/// <summary>Which panel the collapse button of a <see cref="RiceSplitContainer"/>'s splitter collapses.</summary>
public enum RiceCollapsiblePanel
{
    /// <summary>No collapse button.</summary>
    None,
    Panel1,
    Panel2,
}

/// <summary>
/// Two panels with a splitter between them: side by side (<see cref="Orientation"/>
/// <c>Horizontal</c>, the default) or one above the other. Drag the splitter (or focus it and use the arrow keys) to
/// share the room; <see cref="SplitterDistance"/> is the first panel's size and <see cref="SplitterRatio"/> its share
/// (bind them to keep the layout). <see cref="FixedPanel"/> decides which panel keeps its size when the container is
/// resized, <see cref="Panel1MinSize"/> / <see cref="Panel2MinSize"/> how small they may get. A panel can be collapsed
/// (<see cref="IsPanel1Collapsed"/>, <see cref="IsPanel2Collapsed"/>), also by a button on the splitter
/// (<see cref="CollapsiblePanel"/>) or a double click on it.
/// </summary>
[TemplatePart("PART_Splitter", typeof(RiceSplitter))]
[TemplatePart("PART_Layout", typeof(RiceSplitContainerPanel))]
[PseudoClasses(":vertical", ":panel1-collapsed", ":panel2-collapsed")]
public class RiceSplitContainer : TemplatedControl
{
    public static readonly StyledProperty<object?> Panel1Property =
        AvaloniaProperty.Register<RiceSplitContainer, object?>(nameof(Panel1));

    public static readonly StyledProperty<object?> Panel2Property =
        AvaloniaProperty.Register<RiceSplitContainer, object?>(nameof(Panel2));

    /// <summary><c>Horizontal</c>: the panels side by side (a vertical splitter); <c>Vertical</c>: one above the other.</summary>
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<RiceSplitContainer, Orientation>(nameof(Orientation), Orientation.Horizontal);

    /// <summary>The first panel's width (or height), in pixels.</summary>
    public static readonly StyledProperty<double> SplitterDistanceProperty =
        AvaloniaProperty.Register<RiceSplitContainer, double>(nameof(SplitterDistance), double.NaN, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>The first panel's share of the room, 0 to 1.</summary>
    public static readonly StyledProperty<double> SplitterRatioProperty =
        AvaloniaProperty.Register<RiceSplitContainer, double>(nameof(SplitterRatio), 0.5, defaultBindingMode: BindingMode.TwoWay,
            coerce: (_, v) => double.IsFinite(v) ? Math.Clamp(v, 0, 1) : 0.5);

    public static readonly StyledProperty<RiceFixedPanel> FixedPanelProperty =
        AvaloniaProperty.Register<RiceSplitContainer, RiceFixedPanel>(nameof(FixedPanel));

    public static readonly StyledProperty<double> Panel1MinSizeProperty =
        AvaloniaProperty.Register<RiceSplitContainer, double>(nameof(Panel1MinSize), 25);

    public static readonly StyledProperty<double> Panel2MinSizeProperty =
        AvaloniaProperty.Register<RiceSplitContainer, double>(nameof(Panel2MinSize), 25);

    public static readonly StyledProperty<double> SplitterWidthProperty =
        AvaloniaProperty.Register<RiceSplitContainer, double>(nameof(SplitterWidth), 6);

    /// <summary>How far the arrow keys move the splitter. Default 10.</summary>
    public static readonly StyledProperty<double> SplitterIncrementProperty =
        AvaloniaProperty.Register<RiceSplitContainer, double>(nameof(SplitterIncrement), 10);

    /// <summary>The splitter cannot be moved.</summary>
    public static readonly StyledProperty<bool> IsSplitterFixedProperty =
        AvaloniaProperty.Register<RiceSplitContainer, bool>(nameof(IsSplitterFixed));

    public static readonly StyledProperty<bool> IsPanel1CollapsedProperty =
        AvaloniaProperty.Register<RiceSplitContainer, bool>(nameof(IsPanel1Collapsed), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsPanel2CollapsedProperty =
        AvaloniaProperty.Register<RiceSplitContainer, bool>(nameof(IsPanel2Collapsed), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<RiceCollapsiblePanel> CollapsiblePanelProperty =
        AvaloniaProperty.Register<RiceSplitContainer, RiceCollapsiblePanel>(nameof(CollapsiblePanel));

    public static readonly RoutedEvent<RoutedEventArgs> SplitterMovedEvent =
        RoutedEvent.Register<RiceSplitContainer, RoutedEventArgs>(nameof(SplitterMoved), RoutingStrategies.Bubble);

    // The state the layout keeps: the ratio (FixedPanel None) or a panel's size in pixels.
    private double _ratio = 0.5;
    private double _panel1Size = double.NaN;
    private double _panel2Size = double.NaN;
    private bool _updating;
    private RiceSplitter? _splitter;
    private RiceSplitContainerPanel? _layoutPanel;

    static RiceSplitContainer()
    {
        AffectsMeasure<RiceSplitContainer>(OrientationProperty, Panel1MinSizeProperty, Panel2MinSizeProperty, SplitterWidthProperty,
            IsPanel1CollapsedProperty, IsPanel2CollapsedProperty, FixedPanelProperty, CollapsiblePanelProperty);
    }

    /// <summary>The first panel: the left one, or the top one when <see cref="Orientation"/> is <c>Vertical</c>.</summary>
    public object? Panel1
    {
        get => GetValue(Panel1Property);
        set => SetValue(Panel1Property, value);
    }

    public object? Panel2
    {
        get => GetValue(Panel2Property);
        set => SetValue(Panel2Property, value);
    }

    /// <inheritdoc cref="OrientationProperty"/>
    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <inheritdoc cref="SplitterDistanceProperty"/>
    public double SplitterDistance
    {
        get => GetValue(SplitterDistanceProperty);
        set => SetValue(SplitterDistanceProperty, value);
    }

    /// <inheritdoc cref="SplitterRatioProperty"/>
    public double SplitterRatio
    {
        get => GetValue(SplitterRatioProperty);
        set => SetValue(SplitterRatioProperty, value);
    }

    public RiceFixedPanel FixedPanel
    {
        get => GetValue(FixedPanelProperty);
        set => SetValue(FixedPanelProperty, value);
    }

    public double Panel1MinSize
    {
        get => GetValue(Panel1MinSizeProperty);
        set => SetValue(Panel1MinSizeProperty, value);
    }

    public double Panel2MinSize
    {
        get => GetValue(Panel2MinSizeProperty);
        set => SetValue(Panel2MinSizeProperty, value);
    }

    public double SplitterWidth
    {
        get => GetValue(SplitterWidthProperty);
        set => SetValue(SplitterWidthProperty, value);
    }

    /// <inheritdoc cref="SplitterIncrementProperty"/>
    public double SplitterIncrement
    {
        get => GetValue(SplitterIncrementProperty);
        set => SetValue(SplitterIncrementProperty, value);
    }

    /// <inheritdoc cref="IsSplitterFixedProperty"/>
    public bool IsSplitterFixed
    {
        get => GetValue(IsSplitterFixedProperty);
        set => SetValue(IsSplitterFixedProperty, value);
    }

    public bool IsPanel1Collapsed
    {
        get => GetValue(IsPanel1CollapsedProperty);
        set => SetValue(IsPanel1CollapsedProperty, value);
    }

    public bool IsPanel2Collapsed
    {
        get => GetValue(IsPanel2CollapsedProperty);
        set => SetValue(IsPanel2CollapsedProperty, value);
    }

    /// <summary>The panel the splitter's button (and a double click on the splitter) collapses and brings back.</summary>
    public RiceCollapsiblePanel CollapsiblePanel
    {
        get => GetValue(CollapsiblePanelProperty);
        set => SetValue(CollapsiblePanelProperty, value);
    }

    /// <summary>The user moved the splitter (dragged it or with the keys).</summary>
    public event EventHandler<RoutedEventArgs>? SplitterMoved
    {
        add => AddHandler(SplitterMovedEvent, value);
        remove => RemoveHandler(SplitterMovedEvent, value);
    }

    internal bool IsHorizontal => Orientation == Orientation.Horizontal;

    /// <summary>The splitter is shown: both panels are, or one is collapsed and the button brings it back.</summary>
    internal bool IsSplitterShown => !IsPanel1Collapsed && !IsPanel2Collapsed || CollapsiblePanel != RiceCollapsiblePanel.None;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _splitter = e.NameScope.Find<RiceSplitter>("PART_Splitter");
        _layoutPanel = e.NameScope.Find<RiceSplitContainerPanel>("PART_Layout");
        if (_splitter is not null)
            _splitter.Owner = this;
        UpdatePseudoClasses();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OrientationProperty || change.Property == IsPanel1CollapsedProperty
            || change.Property == IsPanel2CollapsedProperty || change.Property == CollapsiblePanelProperty)
            UpdatePseudoClasses();
        if (change.Property == OrientationProperty || change.Property == IsPanel1CollapsedProperty || change.Property == IsPanel2CollapsedProperty
            || change.Property == CollapsiblePanelProperty || change.Property == FixedPanelProperty || change.Property == Panel1MinSizeProperty
            || change.Property == Panel2MinSizeProperty || change.Property == SplitterWidthProperty)
            Relayout();
        if (change.Property == IsSplitterFixedProperty)
            _splitter?.UpdateState();
        if (_updating)
            return;
        if (change.Property == SplitterDistanceProperty && double.IsFinite(SplitterDistance))
        {
            // From outside: the first panel gets that size (the ratio follows at the next layout).
            _panel1Size = SplitterDistance;
            _panel2Size = double.NaN;
            _ratio = double.NaN;
            Relayout();
        }
        else if (change.Property == SplitterRatioProperty)
        {
            _ratio = SplitterRatio;
            _panel1Size = _panel2Size = double.NaN;
            Relayout();
        }
    }

    // The panels' sizes changed: the inner panel lays them out again (the container's own size may stay).
    private void Relayout()
    {
        InvalidateMeasure();
        _layoutPanel?.InvalidateMeasure();
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":vertical", Orientation == Orientation.Vertical);
        PseudoClasses.Set(":panel1-collapsed", IsPanel1Collapsed);
        PseudoClasses.Set(":panel2-collapsed", IsPanel2Collapsed);
        _splitter?.UpdateState();
    }

    /// <summary>The room the two panels share (the length minus the splitter).</summary>
    internal double Room(double length) => Math.Max(0, length - (IsSplitterShown ? SplitterWidth : 0));

    /// <summary>The first panel's length in this room, from the state, kept between the minimum sizes.</summary>
    internal double Panel1Length(double room)
    {
        if (IsPanel1Collapsed)
            return 0;
        if (IsPanel2Collapsed)
            return room;
        double wanted;
        if (FixedPanel == RiceFixedPanel.Panel1 && double.IsFinite(_panel1Size))
            wanted = _panel1Size;
        else if (FixedPanel == RiceFixedPanel.Panel2 && double.IsFinite(_panel2Size))
            wanted = room - _panel2Size;
        else if (double.IsFinite(_ratio))
            wanted = _ratio * room;
        else if (double.IsFinite(_panel1Size))
            wanted = _panel1Size;
        else
            wanted = room / 2;
        return Clamp(wanted, room);
    }

    private double Clamp(double length, double room)
    {
        var max = room - Panel2MinSize;
        var min = Panel1MinSize;
        if (max < min)
            return Math.Clamp(room * (Panel1MinSize / Math.Max(1, Panel1MinSize + Panel2MinSize)), 0, room);
        return Math.Clamp(length, min, max);
    }

    // After an arrange: the state takes the sizes as laid out, and the properties show them.
    internal void Laid(double panel1, double room)
    {
        if (IsPanel1Collapsed || IsPanel2Collapsed || room <= 0)
            return;
        _panel1Size = panel1;
        _panel2Size = room - panel1;
        _ratio = panel1 / room;
        Publish();
    }

    private void Publish()
    {
        _updating = true;
        try
        {
            if (double.IsFinite(_panel1Size))
                SetCurrentValue(SplitterDistanceProperty, _panel1Size);
            if (double.IsFinite(_ratio))
                SetCurrentValue(SplitterRatioProperty, _ratio);
        }
        finally
        {
            _updating = false;
        }
    }

    /// <summary>Moves the splitter so the first panel gets this length (kept between the minimum sizes).</summary>
    internal void MoveSplitter(double panel1, double length)
    {
        var room = Room(length);
        if (room <= 0)
            return;
        panel1 = Clamp(panel1, room);
        _panel1Size = panel1;
        _panel2Size = room - panel1;
        _ratio = panel1 / room;
        Publish();
        Relayout();
        RaiseEvent(new RoutedEventArgs(SplitterMovedEvent));
    }

    /// <summary>Collapses the <see cref="CollapsiblePanel"/>, or brings it back.</summary>
    public void ToggleCollapsed()
    {
        switch (CollapsiblePanel)
        {
            case RiceCollapsiblePanel.Panel1:
                SetCurrentValue(IsPanel1CollapsedProperty, !IsPanel1Collapsed);
                break;
            case RiceCollapsiblePanel.Panel2:
                SetCurrentValue(IsPanel2CollapsedProperty, !IsPanel2Collapsed);
                break;
        }
    }
}

/// <summary>Lays out a <see cref="RiceSplitContainer"/>'s first panel, its second panel and the splitter between them (its three children, in that order).</summary>
public class RiceSplitContainerPanel : Panel
{
    private RiceSplitContainer? Owner => TemplatedParent as RiceSplitContainer;

    // The children of the template: first panel, second panel, and the splitter last (drawn over the panels).
    private (Control? Panel1, Control? Splitter, Control? Panel2) Parts() =>
        (Children.Count > 0 ? Children[0] : null, Children.Count > 2 ? Children[2] : null, Children.Count > 1 ? Children[1] : null);

    protected override Size MeasureOverride(Size availableSize)
    {
        var owner = Owner;
        var (panel1, splitter, panel2) = Parts();
        if (owner is null || panel1 is null || splitter is null || panel2 is null)
            return base.MeasureOverride(availableSize);
        var horizontal = owner.IsHorizontal;
        var length = horizontal ? availableSize.Width : availableSize.Height;
        var cross = horizontal ? availableSize.Height : availableSize.Width;
        splitter.IsVisible = owner.IsSplitterShown;
        panel1.IsVisible = !owner.IsPanel1Collapsed;
        panel2.IsVisible = !owner.IsPanel2Collapsed;
        if (!double.IsFinite(length))
        {
            // Unbounded: every part as it wants.
            foreach (var child in Children)
                child.Measure(availableSize);
            var main = Children.Where(c => c.IsVisible).Sum(c => horizontal ? c.DesiredSize.Width : c.DesiredSize.Height);
            var other = Children.Where(c => c.IsVisible).Select(c => horizontal ? c.DesiredSize.Height : c.DesiredSize.Width).DefaultIfEmpty(0).Max();
            return horizontal ? new Size(main, other) : new Size(other, main);
        }
        var room = owner.Room(length);
        var first = owner.Panel1Length(room);
        var second = room - first;
        Size Make(double m) => horizontal ? new Size(m, cross) : new Size(cross, m);
        panel1.Measure(Make(first));
        splitter.Measure(Make(owner.SplitterWidth));
        panel2.Measure(Make(second));
        var crossWanted = Children.Where(c => c.IsVisible).Select(c => horizontal ? c.DesiredSize.Height : c.DesiredSize.Width).DefaultIfEmpty(0).Max();
        return horizontal ? new Size(length, crossWanted) : new Size(crossWanted, length);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var owner = Owner;
        var (panel1, splitter, panel2) = Parts();
        if (owner is null || panel1 is null || splitter is null || panel2 is null)
            return base.ArrangeOverride(finalSize);
        var horizontal = owner.IsHorizontal;
        var length = horizontal ? finalSize.Width : finalSize.Height;
        var room = owner.Room(length);
        var first = owner.Panel1Length(room);
        var splitterLength = owner.IsSplitterShown ? owner.SplitterWidth : 0;
        Rect Make(double at, double m) => horizontal ? new Rect(at, 0, m, finalSize.Height) : new Rect(0, at, finalSize.Width, m);
        panel1.Arrange(Make(0, first));
        splitter.Arrange(Make(first, splitterLength));
        panel2.Arrange(Make(first + splitterLength, room - first));
        owner.Laid(first, room);
        return finalSize;
    }
}

/// <summary>
/// The splitter of a <see cref="RiceSplitContainer"/>: dragged with the mouse, moved with the arrow keys when focused
/// (Home / End to the ends), double clicked to collapse; an optional button collapses a panel.
/// </summary>
[TemplatePart("PART_CollapseButton", typeof(Button))]
[PseudoClasses(":vertical", ":dragging", ":collapsible", ":collapsed", ":fixed", ":toward-start")]
public class RiceSplitter : TemplatedControl
{
    private Button? _button;
    private Point _dragStart;
    private double _dragFrom;
    private bool _dragging;

    public RiceSplitter()
    {
        Focusable = true;
    }

    internal RiceSplitContainer? Owner { get; set; }

    protected override Type StyleKeyOverride => typeof(RiceSplitter);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_button is not null)
            _button.Click -= OnButtonClick;
        _button = e.NameScope.Find<Button>("PART_CollapseButton");
        if (_button is not null)
            _button.Click += OnButtonClick;
        UpdateState();
    }

    internal void UpdateState()
    {
        var owner = Owner;
        PseudoClasses.Set(":vertical", owner?.Orientation == Orientation.Vertical);
        PseudoClasses.Set(":collapsible", owner?.CollapsiblePanel is RiceCollapsiblePanel.Panel1 or RiceCollapsiblePanel.Panel2);
        var collapsed = owner?.CollapsiblePanel switch
        {
            RiceCollapsiblePanel.Panel1 => owner.IsPanel1Collapsed,
            RiceCollapsiblePanel.Panel2 => owner.IsPanel2Collapsed,
            _ => false,
        };
        PseudoClasses.Set(":collapsed", collapsed);
        PseudoClasses.Set(":fixed", owner?.IsSplitterFixed == true);
        // The button's arrow points where the splitter would go: toward the start to collapse the first panel.
        PseudoClasses.Set(":toward-start", owner?.CollapsiblePanel == RiceCollapsiblePanel.Panel1 != collapsed);
        Cursor = owner is null || owner.IsSplitterFixed ? null
            : new Cursor(owner.IsHorizontal ? StandardCursorType.SizeWestEast : StandardCursorType.SizeNorthSouth);
        if (_button is not null)
            ToolTip.SetTip(_button, collapsed ? RiceStrings.SplitExpand : RiceStrings.SplitCollapse);
    }

    private void OnButtonClick(object? sender, RoutedEventArgs e)
    {
        Owner?.ToggleCollapsed();
        e.Handled = true;
    }

    private bool CanMove => Owner is { IsSplitterFixed: false, IsPanel1Collapsed: false, IsPanel2Collapsed: false };

    private double Length => Owner is { } owner && Parent is Visual panel ? (owner.IsHorizontal ? panel.Bounds.Width : panel.Bounds.Height) : 0;

    private double Position => Owner?.IsHorizontal == true ? Bounds.X : Bounds.Y;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        if (e.ClickCount == 2 && Owner is { CollapsiblePanel: not RiceCollapsiblePanel.None } owner)
        {
            owner.ToggleCollapsed();
            e.Handled = true;
            return;
        }
        if (!CanMove || Parent is not Visual parent)
            return;
        _dragging = true;
        _dragStart = e.GetPosition(parent);
        _dragFrom = Position;
        PseudoClasses.Set(":dragging", true);
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_dragging || Owner is not { } owner || Parent is not Visual parent)
            return;
        var point = e.GetPosition(parent);
        var delta = owner.IsHorizontal ? point.X - _dragStart.X : point.Y - _dragStart.Y;
        owner.MoveSplitter(_dragFrom + delta, Length);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_dragging)
            return;
        _dragging = false;
        PseudoClasses.Set(":dragging", false);
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragging = false;
        PseudoClasses.Set(":dragging", false);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || Owner is not { } owner || !CanMove)
            return;
        var step = owner.SplitterIncrement;
        double? to = (e.Key, owner.IsHorizontal) switch
        {
            (Key.Left, true) or (Key.Up, false) => Position - step,
            (Key.Right, true) or (Key.Down, false) => Position + step,
            (Key.Home, _) => 0,
            (Key.End, _) => double.MaxValue,
            _ => null,
        };
        if (to is { } target)
        {
            owner.MoveSplitter(target, Length);
            e.Handled = true;
        }
    }
}
