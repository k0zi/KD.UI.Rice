using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace KD.UI.Rice.Controls;

/// <summary>When an item of a <see cref="RiceToolBar"/> leaves the bar for the overflow menu.</summary>
public enum RiceToolBarOverflow
{
    /// <summary>When the bar is short of room (the last items first). The default of buttons and separators.</summary>
    AsNeeded,
    /// <summary>Always in the overflow menu, never on the bar.</summary>
    Always,
    /// <summary>Never: it stays on the bar. The default of the controls a menu cannot stand for (a text box, a combo box).</summary>
    Never,
}

/// <summary>
/// A tool bar: a row (or, with <see cref="Orientation"/>, a column) of flat
/// buttons (<see cref="RiceToolBarButton"/>, <see cref="RiceToolBarSplitButton"/>, or plain <c>Button</c>s and
/// <c>ToggleButton</c>s), <c>Separator</c>s, text boxes and combo boxes. When the items do not fit, the last ones leave
/// the bar for a "»" menu (see <see cref="SetOverflowMode"/>); the menu stands for them: a pick acts as a click, a toggle
/// shows its check, a button with a menu becomes a sub menu. In a <see cref="RiceToolBarTray"/> the bar shows a grip to
/// drag it to another place or row.
/// </summary>
[TemplatePart("PART_OverflowButton", typeof(Button))]
[TemplatePart("PART_Grip", typeof(Control))]
[PseudoClasses(":vertical", ":overflow", ":gripped")]
public class RiceToolBar : ItemsControl
{
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<RiceToolBar, Orientation>(nameof(Orientation), Orientation.Horizontal);

    /// <summary>The bar's name: in the menu of a <see cref="RiceToolBarTray"/> that shows and hides the bars.</summary>
    public static readonly StyledProperty<string?> HeaderProperty =
        AvaloniaProperty.Register<RiceToolBar, string?>(nameof(Header));

    /// <summary>The row of a <see cref="RiceToolBarTray"/> the bar is on (0 is the top).</summary>
    public static readonly StyledProperty<int> BandProperty =
        AvaloniaProperty.Register<RiceToolBar, int>(nameof(Band), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>The bar's place in its row of a <see cref="RiceToolBarTray"/> (0 is the left).</summary>
    public static readonly StyledProperty<int> BandIndexProperty =
        AvaloniaProperty.Register<RiceToolBar, int>(nameof(BandIndex), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>When an item leaves the bar: <see cref="RiceToolBarOverflow"/>.</summary>
    public static readonly AttachedProperty<RiceToolBarOverflow> OverflowModeProperty =
        AvaloniaProperty.RegisterAttached<RiceToolBar, Control, RiceToolBarOverflow>("OverflowMode");

    public static readonly DirectProperty<RiceToolBar, IReadOnlyList<Control>> OverflowItemsProperty =
        AvaloniaProperty.RegisterDirect<RiceToolBar, IReadOnlyList<Control>>(nameof(OverflowItems), o => o.OverflowItems);

    private IReadOnlyList<Control> _overflowItems = [];
    private Button? _overflowButton;
    private Control? _grip;

    static RiceToolBar()
    {
        AffectsMeasure<RiceToolBar>(OrientationProperty);
        OverflowModeProperty.Changed.AddClassHandler<Control>((control, _) =>
            control.FindAncestorOfType<RiceToolBarPanel>()?.InvalidateMeasure());
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <inheritdoc cref="HeaderProperty"/>
    public string? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <inheritdoc cref="BandProperty"/>
    public int Band
    {
        get => GetValue(BandProperty);
        set => SetValue(BandProperty, value);
    }

    /// <inheritdoc cref="BandIndexProperty"/>
    public int BandIndex
    {
        get => GetValue(BandIndexProperty);
        set => SetValue(BandIndexProperty, value);
    }

    /// <summary>The items in the overflow menu now, in their order on the bar.</summary>
    public IReadOnlyList<Control> OverflowItems
    {
        get => _overflowItems;
        private set => SetAndRaise(OverflowItemsProperty, ref _overflowItems, value);
    }

    /// <summary>The grip is shown: the bar is in a <see cref="RiceToolBarTray"/> that is not locked.</summary>
    public bool IsGripVisible => Parent is RiceToolBarTray { IsLocked: false };

    public static RiceToolBarOverflow GetOverflowMode(Control control) => control.GetValue(OverflowModeProperty);

    public static void SetOverflowMode(Control control, RiceToolBarOverflow value) => control.SetValue(OverflowModeProperty, value);

    /// <summary>
    /// The mode in effect: the one set, else <see cref="RiceToolBarOverflow.AsNeeded"/> for buttons and separators and
    /// <see cref="RiceToolBarOverflow.Never"/> for the rest, which a menu cannot stand for.
    /// </summary>
    internal static RiceToolBarOverflow GetEffectiveOverflowMode(Control control)
    {
        var item = ToolBarOverflowMenu.Unwrap(control);
        if (control.IsSet(OverflowModeProperty))
            return GetOverflowMode(control);
        if (item.IsSet(OverflowModeProperty))
            return GetOverflowMode(item);
        return item is Button or SplitButton or Separator ? RiceToolBarOverflow.AsNeeded : RiceToolBarOverflow.Never;
    }

    protected override Type StyleKeyOverride => typeof(RiceToolBar);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_overflowButton is not null)
            _overflowButton.Click -= OnOverflowClick;
        if (_grip is not null)
            _grip.PointerPressed -= OnGripPressed;
        _overflowButton = e.NameScope.Find<Button>("PART_OverflowButton");
        _grip = e.NameScope.Find<Control>("PART_Grip");
        if (_overflowButton is not null)
        {
            _overflowButton.Click += OnOverflowClick;
            ToolTip.SetTip(_overflowButton, RiceStrings.ToolBarMore);
            _overflowButton.IsVisible = OverflowItems.Count > 0;
        }
        if (_grip is not null)
        {
            _grip.PointerPressed += OnGripPressed;
            ToolTip.SetTip(_grip, RiceStrings.ToolBarMove);
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OrientationProperty)
        {
            PseudoClasses.Set(":vertical", Orientation == Orientation.Vertical);
            ItemsPanelRoot?.InvalidateMeasure();
        }
        else if (change.Property == BandProperty || change.Property == BandIndexProperty || change.Property == IsVisibleProperty)
            (Parent as Layoutable)?.InvalidateMeasure();
    }

    protected override void OnAttachedToLogicalTree(Avalonia.LogicalTree.LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        UpdateGrip();
    }

    protected override void OnDetachedFromLogicalTree(Avalonia.LogicalTree.LogicalTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromLogicalTree(e);
        UpdateGrip();
    }

    internal void UpdateGrip() => PseudoClasses.Set(":gripped", IsGripVisible);

    // From the panel, after a measure: the items it left out.
    internal void SetOverflow(IReadOnlyList<Control> hidden)
    {
        if (hidden.SequenceEqual(OverflowItems))
            return;
        OverflowItems = hidden;
        PseudoClasses.Set(":overflow", hidden.Count > 0);
        if (_overflowButton is not null)
            _overflowButton.IsVisible = hidden.Count > 0;
    }

    /// <summary>The overflow menu: an entry for every item left out, which acts as the item.</summary>
    internal MenuFlyout BuildOverflowMenu()
    {
        var menu = ToolBarOverflowMenu.Build(OverflowItems);
        menu.Placement = Orientation == Orientation.Vertical ? PlacementMode.RightEdgeAlignedTop : PlacementMode.BottomEdgeAlignedRight;
        return menu;
    }

    private void OnOverflowClick(object? sender, RoutedEventArgs e)
    {
        if (_overflowButton is not null && OverflowItems.Count > 0)
            BuildOverflowMenu().ShowAt(_overflowButton);
    }

    private void OnGripPressed(object? sender, PointerPressedEventArgs e)
    {
        if (Parent is RiceToolBarTray tray && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            tray.BeginDrag(this, e);
    }
}

/// <summary>
/// The panel of a <see cref="RiceToolBar"/>'s items: a row (or column) that, short of room, leaves out the last items
/// that may leave (<see cref="RiceToolBar.GetOverflowMode"/>) and tells the bar which. Separators at either end, or two
/// in a row, are not shown.
/// </summary>
public class RiceToolBarPanel : Panel
{
    private const double OutOfSight = 100_000;

    private readonly HashSet<Control> _hidden = [];
    private readonly HashSet<Control> _suppressed = [];

    private bool IsVertical => this.FindAncestorOfType<RiceToolBar>()?.Orientation == Orientation.Vertical;

    protected override Size MeasureOverride(Size availableSize)
    {
        _hidden.Clear();
        _suppressed.Clear();
        var vertical = IsVertical;
        var infinite = vertical ? new Size(availableSize.Width, double.PositiveInfinity) : new Size(double.PositiveInfinity, availableSize.Height);
        var visible = Children.Where(c => c.IsVisible).ToList();
        foreach (var child in visible)
            child.Measure(infinite);
        double Main(Control c) => vertical ? c.DesiredSize.Height : c.DesiredSize.Width;
        double Cross(Control c) => vertical ? c.DesiredSize.Width : c.DesiredSize.Height;

        foreach (var child in visible.Where(c => RiceToolBar.GetEffectiveOverflowMode(c) == RiceToolBarOverflow.Always))
            _hidden.Add(child);
        var room = vertical ? availableSize.Height : availableSize.Width;
        var length = Length();
        for (var i = visible.Count - 1; i >= 0 && length > room; i--)
        {
            var child = visible[i];
            if (_hidden.Contains(child) || RiceToolBar.GetEffectiveOverflowMode(child) != RiceToolBarOverflow.AsNeeded)
                continue;
            _hidden.Add(child);
            length = Length();
        }

        this.FindAncestorOfType<RiceToolBar>()?.SetOverflow([.. visible.Where(_hidden.Contains)]);
        var cross = visible.Where(IsShown).Select(Cross).DefaultIfEmpty(0).Max();
        return vertical ? new Size(cross, length) : new Size(length, cross);

        // The length of the items left on the bar, without the separators that would show at an end or after another.
        double Length()
        {
            _suppressed.Clear();
            Control? last = null;
            foreach (var child in visible.Where(c => !_hidden.Contains(c)))
            {
                if (IsSeparator(child) && (last is null || IsSeparator(last)))
                    _suppressed.Add(child);
                else
                    last = child;
            }
            if (last is not null && IsSeparator(last))
                _suppressed.Add(last);
            return visible.Where(IsShown).Sum(Main);
        }
    }

    private bool IsShown(Control child) => !_hidden.Contains(child) && !_suppressed.Contains(child);

    private static bool IsSeparator(Control control) => ToolBarOverflowMenu.Unwrap(control) is Separator;

    protected override Size ArrangeOverride(Size finalSize)
    {
        var vertical = IsVertical;
        var offset = 0.0;
        foreach (var child in Children)
        {
            if (!child.IsVisible || !IsShown(child))
            {
                // Far out of the clipped panel: an empty rectangle would not do, a button's MinWidth would show it.
                child.Arrange(new Rect(new Point(-OutOfSight, -OutOfSight), child.DesiredSize));
                continue;
            }
            if (vertical)
            {
                child.Arrange(new Rect(0, offset, finalSize.Width, child.DesiredSize.Height));
                offset += child.DesiredSize.Height;
            }
            else
            {
                child.Arrange(new Rect(offset, 0, child.DesiredSize.Width, finalSize.Height));
                offset += child.DesiredSize.Width;
            }
        }
        return finalSize;
    }

    /// <summary>Whether a child is in the overflow menu (for the tests).</summary>
    internal bool IsLeftOut(Control child) => _hidden.Contains(child);

    /// <summary>Whether a separator is not shown, being at an end or after another (for the tests).</summary>
    internal bool IsSuppressed(Control child) => _suppressed.Contains(child);
}
