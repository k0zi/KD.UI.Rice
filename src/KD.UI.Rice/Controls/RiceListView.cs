using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace KD.UI.Rice.Controls;

/// <summary>How a <see cref="RiceListView"/> shows its items.</summary>
public enum RiceListViewMode
{
    /// <summary>A row per item with the columns (and their headers).</summary>
    Details,
    /// <summary>Big icons with the text below, in rows.</summary>
    LargeIcon,
    /// <summary>Small icons with the text beside, in rows.</summary>
    SmallIcon,
    /// <summary>Small icons with the text beside, in columns (scrolled sideways).</summary>
    List,
    /// <summary>Big icons with the text and the next two columns beside, in rows.</summary>
    Tile,
}

/// <summary>Event data of <see cref="RiceListView.ItemCheckChanged"/>.</summary>
public sealed class RiceListViewItemCheckedEventArgs(object item, bool isChecked) : RoutedEventArgs(RiceListView.ItemCheckChangedEvent)
{
    public object Item { get; } = item;

    public bool IsChecked { get; } = isChecked;
}

/// <summary>Event data of <see cref="RiceListView.ColumnClick"/>.</summary>
public sealed class RiceListViewColumnEventArgs(RiceListViewColumn column) : RoutedEventArgs(RiceListView.ColumnClickEvent)
{
    public RiceListViewColumn Column { get; } = column;
}

/// <summary>Event data of <see cref="RiceListView.ItemActivated"/>.</summary>
public sealed class RiceListViewItemEventArgs(object item) : RoutedEventArgs(RiceListView.ItemActivatedEvent)
{
    public object Item { get; } = item;
}

/// <summary>
/// A list view (Avalonia has none): items as rows with columns (<see cref="RiceListViewMode.Details"/>),
/// large or small icons, a list in columns or tiles (<see cref="View"/>). The column headers sort the items (click) and
/// are resized by dragging their edges (a double click fits the column to its cells). Items can be shown in
/// <see cref="ShowGroups">groups</see> under headers that collapse, and can have check boxes. A <c>ListBox</c>
/// underneath: <c>ItemsSource</c> / <c>Items</c>, <c>SelectedItems</c>, <c>SelectionMode</c>. The items are
/// <see cref="RiceListViewItem"/>s or data objects shown by the columns' bindings. Sorting and grouping only change the
/// order shown, never the items' collection.
/// </summary>
[TemplatePart("PART_Header", typeof(RiceListViewHeader))]
[TemplatePart("PART_HeaderHost", typeof(Control))]
[TemplatePart("PART_ScrollViewer", typeof(ScrollViewer))]
[TemplatePart("PART_GroupLayer", typeof(RiceListViewGroupLayer))]
[PseudoClasses(":details", ":largeicon", ":smallicon", ":list", ":tile")]
public class RiceListView : ListBox
{
    public static readonly StyledProperty<RiceListViewMode> ViewProperty =
        AvaloniaProperty.Register<RiceListView, RiceListViewMode>(nameof(View));

    public static readonly StyledProperty<bool> ShowCheckBoxesProperty =
        AvaloniaProperty.Register<RiceListView, bool>(nameof(ShowCheckBoxes));

    public static readonly StyledProperty<bool> ShowGroupsProperty =
        AvaloniaProperty.Register<RiceListView, bool>(nameof(ShowGroups));

    public static readonly StyledProperty<bool> ShowColumnHeadersProperty =
        AvaloniaProperty.Register<RiceListView, bool>(nameof(ShowColumnHeaders), true);

    /// <summary>Lines between the rows and the columns of the details view.</summary>
    public static readonly StyledProperty<bool> ShowGridLinesProperty =
        AvaloniaProperty.Register<RiceListView, bool>(nameof(ShowGridLines));

    public static readonly StyledProperty<RiceListViewColumn?> SortColumnProperty =
        AvaloniaProperty.Register<RiceListView, RiceListViewColumn?>(nameof(SortColumn), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<ListSortDirection> SortDirectionProperty =
        AvaloniaProperty.Register<RiceListView, ListSortDirection>(nameof(SortDirection), defaultBindingMode: BindingMode.TwoWay);

    public static readonly RoutedEvent<RiceListViewItemCheckedEventArgs> ItemCheckChangedEvent =
        RoutedEvent.Register<RiceListView, RiceListViewItemCheckedEventArgs>(nameof(ItemCheckChanged), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<RiceListViewColumnEventArgs> ColumnClickEvent =
        RoutedEvent.Register<RiceListView, RiceListViewColumnEventArgs>(nameof(ColumnClick), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<RiceListViewItemEventArgs> ItemActivatedEvent =
        RoutedEvent.Register<RiceListView, RiceListViewItemEventArgs>(nameof(ItemActivated), RoutingStrategies.Bubble);

    private readonly HashSet<object> _checked = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<object?> _collapsed = [];
    private List<RiceListViewGroup>? _groups;
    private RiceListViewHeader? _header;
    private Control? _headerHost;
    private RiceListViewGroupLayer? _groupLayer;
    private bool _navigating;
    private ScrollViewer? _scrollViewer;

    static RiceListView()
    {
        SelectionModeProperty.OverrideDefaultValue<RiceListView>(SelectionMode.Multiple);
        FocusableProperty.OverrideDefaultValue<RiceListView>(true);
    }

    public RiceListView()
    {
        Columns.CollectionChanged += OnColumnsChanged;
        Items.CollectionChanged += (_, _) => InvalidateOrder();
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
        UpdateView();
    }

    public RiceListViewMode View
    {
        get => GetValue(ViewProperty);
        set => SetValue(ViewProperty, value);
    }

    /// <summary>A check box before every item; see <see cref="CheckedItems"/>.</summary>
    public bool ShowCheckBoxes
    {
        get => GetValue(ShowCheckBoxesProperty);
        set => SetValue(ShowCheckBoxesProperty, value);
    }

    /// <summary>
    /// The items under group headers: by <see cref="RiceListViewItem.Group"/>, <see cref="GroupSelector"/> or
    /// <see cref="GroupBinding"/>. A click on a header collapses or expands its group.
    /// </summary>
    public bool ShowGroups
    {
        get => GetValue(ShowGroupsProperty);
        set => SetValue(ShowGroupsProperty, value);
    }

    public bool ShowColumnHeaders
    {
        get => GetValue(ShowColumnHeadersProperty);
        set => SetValue(ShowColumnHeadersProperty, value);
    }

    /// <inheritdoc cref="ShowGridLinesProperty"/>
    public bool ShowGridLines
    {
        get => GetValue(ShowGridLinesProperty);
        set => SetValue(ShowGridLinesProperty, value);
    }

    /// <summary>The column the items are sorted by; <c>null</c>: in the order of <c>Items</c>.</summary>
    public RiceListViewColumn? SortColumn
    {
        get => GetValue(SortColumnProperty);
        set => SetValue(SortColumnProperty, value);
    }

    public ListSortDirection SortDirection
    {
        get => GetValue(SortDirectionProperty);
        set => SetValue(SortDirectionProperty, value);
    }

    /// <summary>The icon of a data item: a binding on it (a <c>MaterialIconKind</c>, an <c>IImage</c> or a string).</summary>
    [AssignBinding]
    public BindingBase? IconBinding { get; set; }

    /// <summary>The columns of the details view (the first also names the items in the other views).</summary>
    public AvaloniaList<RiceListViewColumn> Columns { get; } = [];

    /// <summary>The group of a data item, in code. Wins over <see cref="GroupBinding"/>.</summary>
    public Func<object?, object?>? GroupSelector { get; set; }

    /// <summary>The group of a data item: a binding on it.</summary>
    [AssignBinding]
    public BindingBase? GroupBinding { get; set; }

    /// <summary>The checked items, in the order of <c>Items</c>.</summary>
    public IReadOnlyList<object> CheckedItems => [.. Items.OfType<object>().Where(IsItemChecked)];

    /// <summary>The groups shown now (when <see cref="ShowGroups"/> is on), in order.</summary>
    public IReadOnlyList<RiceListViewGroup> Groups => ShowGroups ? GetGroups() : [];

    /// <summary>A check box of an item was checked or unchecked (by the user or in code).</summary>
    public event EventHandler<RiceListViewItemCheckedEventArgs>? ItemCheckChanged
    {
        add => AddHandler(ItemCheckChangedEvent, value);
        remove => RemoveHandler(ItemCheckChangedEvent, value);
    }

    /// <summary>A column header was clicked (before the items are sorted by it).</summary>
    public event EventHandler<RiceListViewColumnEventArgs>? ColumnClick
    {
        add => AddHandler(ColumnClickEvent, value);
        remove => RemoveHandler(ColumnClickEvent, value);
    }

    /// <summary>An item was opened: a double click or Enter.</summary>
    public event EventHandler<RiceListViewItemEventArgs>? ItemActivated
    {
        add => AddHandler(ItemActivatedEvent, value);
        remove => RemoveHandler(ItemActivatedEvent, value);
    }

    protected override Type StyleKeyOverride => typeof(RiceListView);

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new RiceListViewItemContainer();

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) =>
        NeedsContainer<RiceListViewItemContainer>(item, out recycleKey);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_scrollViewer is not null)
            _scrollViewer.ScrollChanged -= OnScrollChanged;
        _header = e.NameScope.Find<RiceListViewHeader>("PART_Header");
        _headerHost = e.NameScope.Find<Control>("PART_HeaderHost") ?? _header;
        _groupLayer = e.NameScope.Find<RiceListViewGroupLayer>("PART_GroupLayer");
        if (_groupLayer is not null)
            _groupLayer.Owner = this;
        _scrollViewer = e.NameScope.Find<ScrollViewer>("PART_ScrollViewer");
        if (_header is not null)
            _header.Owner = this;
        if (_scrollViewer is not null)
            _scrollViewer.ScrollChanged += OnScrollChanged;
        UpdateView();
    }

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (_header is not null && _scrollViewer is not null)
            _header.HorizontalOffset = _scrollViewer.Offset.X;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ViewProperty || change.Property == ShowColumnHeadersProperty)
            UpdateView();
        else if (change.Property == SortColumnProperty || change.Property == SortDirectionProperty
                 || change.Property == ShowGroupsProperty || change.Property == ItemsSourceProperty)
        {
            InvalidateOrder();
            _header?.Refresh();
        }
        else if (change.Property == ShowCheckBoxesProperty || change.Property == ShowGridLinesProperty)
            RebuildContainers();
    }

    private void UpdateView()
    {
        PseudoClasses.Set(":details", View == RiceListViewMode.Details);
        PseudoClasses.Set(":largeicon", View == RiceListViewMode.LargeIcon);
        PseudoClasses.Set(":smallicon", View == RiceListViewMode.SmallIcon);
        PseudoClasses.Set(":list", View == RiceListViewMode.List);
        PseudoClasses.Set(":tile", View == RiceListViewMode.Tile);
        // The list scrolls sideways, the icon views down, the details both ways.
        ScrollViewer.SetHorizontalScrollBarVisibility(this, View is RiceListViewMode.Details or RiceListViewMode.List
            ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(this, View == RiceListViewMode.List ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto);
        if (_headerHost is not null)
            _headerHost.IsVisible = View == RiceListViewMode.Details && ShowColumnHeaders;
        RebuildContainers();
    }

    private void OnColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var column in e.OldItems?.OfType<RiceListViewColumn>() ?? [])
            column.Changed -= OnColumnChanged;
        foreach (var column in e.NewItems?.OfType<RiceListViewColumn>() ?? [])
            column.Changed += OnColumnChanged;
        if (SortColumn is not null && !Columns.Contains(SortColumn))
            SortColumn = null;
        RebuildContainers();
    }

    private void OnColumnChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != RiceListViewColumn.WidthProperty && e.Property != RiceListViewColumn.MinWidthProperty)
        {
            // Shown, hidden, another template or alignment: new cells.
            RebuildContainers();
            return;
        }
        _header?.InvalidateMeasure();
        foreach (var container in Containers())
            container.InvalidateCells();
        ItemsPanelRoot?.InvalidateMeasure();
    }

    private IEnumerable<RiceListViewItemContainer> Containers() => GetRealizedContainers().OfType<RiceListViewItemContainer>();

    // The cells of every row are made again (columns, check boxes or icons changed).
    private void RebuildContainers()
    {
        _header?.Refresh();
        foreach (var container in Containers())
            container.Rebuild();
        ItemsPanelRoot?.InvalidateMeasure();
    }

    internal RiceListViewGroupLayer? GroupLayer => _groupLayer;

    /// <summary>The visible columns, in order.</summary>
    internal IReadOnlyList<RiceListViewColumn> VisibleColumns => [.. Columns.Where(c => c.IsVisible)];

    /// <summary>The width of a row of the details view: the visible columns.</summary>
    internal double RowWidth => VisibleColumns.Sum(c => c.Width);

    // ---- values ----

    /// <summary>The value of an item's cell in a column: its selector, its binding, or the item's text / sub item.</summary>
    public object? GetCellValue(object? item, RiceListViewColumn column)
    {
        if (column.ValueSelector is { } selector)
            return selector(item);
        if (column.Binding is { } binding)
            return BindingProbe.Evaluate(binding, item);
        var index = Columns.IndexOf(column);
        return item switch
        {
            RiceListViewItem rice => rice.GetText(index),
            _ when index == 0 => item,
            _ => null,
        };
    }

    /// <summary>The text of an item's cell in a column, formatted with the column's <c>StringFormat</c>.</summary>
    public string GetCellText(object? item, RiceListViewColumn column) => Format(GetCellValue(item, column), column.StringFormat);

    internal static string Format(object? value, string? format) => value switch
    {
        null => "",
        IFormattable formattable when format is not null => formattable.ToString(format, CultureInfo.CurrentCulture),
        _ => value.ToString() ?? "",
    };

    /// <summary>The icon of an item: its <c>Icon</c> (or <c>LargeIcon</c>) or the <see cref="IconBinding"/> on it.</summary>
    internal object? GetIcon(object? item, bool large) => item switch
    {
        RiceListViewItem rice => large ? rice.LargeIcon ?? rice.Icon : rice.Icon,
        _ when IconBinding is BindingBase binding => BindingProbe.Evaluate(binding, item),
        _ => null,
    };

    private object? GetGroupKey(object? item)
    {
        if (GroupSelector is { } selector)
            return selector(item);
        if (GroupBinding is { } binding)
            return BindingProbe.Evaluate(binding, item);
        return (item as RiceListViewItem)?.Group;
    }

    // ---- checks ----

    public bool IsItemChecked(object? item) => item switch
    {
        null => false,
        RiceListViewItem rice => rice.IsChecked,
        _ => _checked.Contains(item),
    };

    public void SetItemChecked(object item, bool isChecked)
    {
        if (IsItemChecked(item) == isChecked)
            return;
        if (item is RiceListViewItem rice)
            rice.IsChecked = isChecked;
        else if (isChecked)
            _checked.Add(item);
        else
            _checked.Remove(item);
        foreach (var container in Containers().Where(c => ReferenceEquals(ItemFromContainer(c), item)))
            container.UpdateCheck();
        RaiseEvent(new RiceListViewItemCheckedEventArgs(item, isChecked));
    }

    // ---- order: groups and sorting ----

    /// <summary>Sorts the items by a column; the same column again turns the direction.</summary>
    public void Sort(RiceListViewColumn column, ListSortDirection? direction = null)
    {
        SetCurrentValue(SortDirectionProperty, direction
            ?? (SortColumn == column && SortDirection == ListSortDirection.Ascending ? ListSortDirection.Descending : ListSortDirection.Ascending));
        SetCurrentValue(SortColumnProperty, column);
    }

    /// <summary>Sorts and groups the items again (after their values changed).</summary>
    public void Refresh()
    {
        InvalidateOrder();
        foreach (var container in Containers())
            container.Rebuild();
    }

    /// <summary>Collapses or expands a group (by its key).</summary>
    public void SetGroupCollapsed(object? key, bool collapsed)
    {
        if (collapsed ? !_collapsed.Add(key) : !_collapsed.Remove(key))
            return;
        foreach (var group in _groups ?? [])
        {
            if (Equals(group.Key, key))
                group.IsCollapsed = collapsed;
        }
        ItemsPanelRoot?.InvalidateMeasure();
    }

    public bool IsGroupCollapsed(object? key) => _collapsed.Contains(key);

    private void InvalidateOrder()
    {
        _groups = null;
        ItemsPanelRoot?.InvalidateMeasure();
    }

    /// <summary>The groups (one without a header when <see cref="ShowGroups"/> is off) with their items' indexes in the order shown.</summary>
    internal List<RiceListViewGroup> GetGroups()
    {
        if (_groups is not null)
            return _groups;
        var items = Items.OfType<object?>().ToList();
        var order = Enumerable.Range(0, items.Count).ToList();
        if (SortColumn is { } column && Columns.Contains(column))
        {
            var keys = items.Select(i => column.SortValueSelector is { } sortBy ? sortBy(i) : GetCellValue(i, column)).ToList();
            var comparer = column.SortComparer ?? NaturalComparer.Instance;
            var sign = SortDirection == ListSortDirection.Descending ? -1 : 1;
            // Stable: equal values keep the items' order.
            order = [.. order.OrderBy(i => keys[i], Comparer<object?>.Create((a, b) => sign * comparer.Compare(a, b))).ThenBy(i => i)];
        }
        var groups = new List<RiceListViewGroup>();
        if (!ShowGroups)
        {
            var all = new RiceListViewGroup(null, "");
            all.ItemIndexes.AddRange(order);
            groups.Add(all);
        }
        else
        {
            // The groups in the order of their first items in Items (sorting moves the items, not the groups).
            var keys = items.Select(GetGroupKey).ToList();
            var byKey = new Dictionary<object, RiceListViewGroup>();
            RiceListViewGroup? other = null;
            foreach (var key in keys)
            {
                if (key is null)
                    other ??= new RiceListViewGroup(null, RiceStrings.ListViewOtherGroup);
                else if (!byKey.ContainsKey(key))
                {
                    var group = new RiceListViewGroup(key, Format(key, null));
                    byKey[key] = group;
                    groups.Add(group);
                }
            }
            foreach (var index in order)
                (keys[index] is { } key ? byKey[key] : other!).ItemIndexes.Add(index);
            // The items without a group come last, in a "Default" group.
            if (other is not null)
                groups.Add(other);
            foreach (var group in groups)
                group.IsCollapsed = _collapsed.Contains(group.Key);
        }
        _groups = groups;
        return groups;
    }

    /// <summary>The indexes of the items in the order shown (collapsed groups included).</summary>
    public IReadOnlyList<int> GetDisplayOrder() => [.. GetGroups().SelectMany(g => g.ItemIndexes)];

    /// <summary>The order shown differs from the order of <c>Items</c>.</summary>
    private bool IsReordered => SortColumn is not null || ShowGroups;

    // ---- columns ----

    internal void OnHeaderClicked(RiceListViewColumn column)
    {
        var args = new RiceListViewColumnEventArgs(column);
        RaiseEvent(args);
        if (!args.Handled && column.CanSort)
            Sort(column);
    }

    /// <summary>Fits a column to the widest of its header and its cells.</summary>
    public void AutoSizeColumn(RiceListViewColumn column)
    {
        var widths = Containers().Select(c => c.MeasureCell(column)).Append(_header?.MeasureHeader(column) ?? 0);
        column.Width = Math.Ceiling(widths.Max());
    }

    // ---- input ----

    // With the items sorted or grouped, Shift+click and Shift+arrow select the items between in the order shown, not
    // in the order of Items.
    public override bool UpdateSelectionFromEvent(Control container, RoutedEventArgs eventArgs)
    {
        // The focus moved by the keys below: the selection is already done.
        if (_navigating)
            return true;
        var modifiers = eventArgs switch
        {
            PointerEventArgs pointer => pointer.KeyModifiers,
            FocusChangedEventArgs focus => focus.KeyModifiers,
            KeyEventArgs key => key.KeyModifiers,
            _ => KeyModifiers.None,
        };
        var index = IndexFromContainer(container);
        if (!IsReordered || !modifiers.HasFlag(KeyModifiers.Shift) || !SelectionMode.HasFlag(SelectionMode.Multiple)
            || index < 0 || Selection.AnchorIndex < 0 || eventArgs is PointerEventArgs { Properties.IsRightButtonPressed: true })
            return base.UpdateSelectionFromEvent(container, eventArgs);
        if (eventArgs is PointerReleasedEventArgs || (eventArgs is FocusChangedEventArgs f && f.NavigationMethod != NavigationMethod.Directional))
            return false;
        var order = GetDisplayOrder();
        if (IndexOf(order, Selection.AnchorIndex) < 0 || IndexOf(order, index) < 0)
            return base.UpdateSelectionFromEvent(container, eventArgs);
        SelectRange(Selection.AnchorIndex, index, keep: modifiers.HasFlag(KeyModifiers.Control));
        container.Focus();
        eventArgs.Handled = true;
        return true;
    }

    private static int IndexOf(IReadOnlyList<int> list, int value)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] == value)
                return i;
        }
        return -1;
    }

    // On the way down, before the scroll viewer takes the arrow keys and the item containers Enter.
    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Source is TextBox or ComboBox)
            return;
        if (Navigate(e))
        {
            e.Handled = true;
            return;
        }
        if (!e.Handled && e.Key == Key.Space && ShowCheckBoxes && SelectedItems is { Count: > 0 } selected)
        {
            // Space checks the selected items (or unchecks them all when all are checked).
            var items = selected.OfType<object>().ToList();
            var check = !items.All(IsItemChecked);
            foreach (var item in items)
                SetItemChecked(item, check);
            e.Handled = true;
        }
        else if (!e.Handled && e.Key == Key.Enter && SelectedItems is { Count: > 0 } toOpen)
        {
            foreach (var item in toOpen.OfType<object>().ToList())
                RaiseEvent(new RiceListViewItemEventArgs(item));
            e.Handled = true;
        }
    }

    // The arrow keys, Home, End, Page Up and Page Down move in the layout as shown (sorted, grouped, in a grid of icons):
    // the item there is selected; with Shift the items between it and the anchor in the order shown, with Ctrl only the
    // focus moves (Space then selects).
    private bool Navigate(KeyEventArgs e)
    {
        var direction = e.Key switch
        {
            Key.Up => NavigationDirection.Up,
            Key.Down => NavigationDirection.Down,
            Key.Left => NavigationDirection.Left,
            Key.Right => NavigationDirection.Right,
            Key.Home => NavigationDirection.First,
            Key.End => NavigationDirection.Last,
            Key.PageUp => NavigationDirection.PageUp,
            Key.PageDown => NavigationDirection.PageDown,
            _ => (NavigationDirection?)null,
        };
        if (direction is null || ItemsPanelRoot is not INavigableContainer panel)
            return false;
        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Visual;
        var from = focused?.FindAncestorOfType<RiceListViewItemContainer>(includeSelf: true);
        if (from is not null && ItemsControlFromItemContainer(from) != this)
            from = null;
        if (panel.GetControl(direction.Value, from ?? (SelectedIndex >= 0 ? ContainerFromIndex(SelectedIndex) : null), false) is not Control next)
            return direction is NavigationDirection.Up or NavigationDirection.Down; // at an end: stay
        var index = IndexFromContainer(next);
        if (index < 0)
            return false;
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift) && SelectionMode.HasFlag(SelectionMode.Multiple);
        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control) && SelectionMode.HasFlag(SelectionMode.Multiple);
        if (shift && Selection.AnchorIndex >= 0)
            SelectRange(Selection.AnchorIndex, index, keep: ctrl);
        else if (!ctrl)
        {
            Selection.BeginBatchUpdate();
            try
            {
                Selection.Clear();
                Selection.Select(index);
                Selection.AnchorIndex = index;
            }
            finally
            {
                Selection.EndBatchUpdate();
            }
        }
        _navigating = true;
        try
        {
            next.Focus(NavigationMethod.Directional, e.KeyModifiers);
        }
        finally
        {
            _navigating = false;
        }
        next.BringIntoView();
        return true;
    }

    // Selects the items from the anchor to an item in the order shown; the anchor stays.
    private void SelectRange(int anchor, int index, bool keep)
    {
        var order = GetDisplayOrder();
        var from = IndexOf(order, anchor);
        var to = IndexOf(order, index);
        if (from < 0 || to < 0)
            return;
        Selection.BeginBatchUpdate();
        try
        {
            if (!keep)
                Selection.Clear();
            for (var i = Math.Min(from, to); i <= Math.Max(from, to); i++)
                Selection.Select(order[i]);
            Selection.AnchorIndex = anchor;
        }
        finally
        {
            Selection.EndBatchUpdate();
        }
    }

    internal void Activate(object item) => RaiseEvent(new RiceListViewItemEventArgs(item));
}

/// <summary>Compares numbers as numbers, dates as dates and texts in natural order ("file 2" before "file 10").</summary>
internal sealed class NaturalComparer : IComparer, IComparer<object?>
{
    public static readonly NaturalComparer Instance = new();

    public int Compare(object? x, object? y)
    {
        if (x is null || y is null)
            return x is null ? (y is null ? 0 : -1) : 1;
        if (IsNumber(x) && IsNumber(y))
            return Convert.ToDouble(x, CultureInfo.InvariantCulture).CompareTo(Convert.ToDouble(y, CultureInfo.InvariantCulture));
        if (x.GetType() == y.GetType() && x is IComparable comparable && x is not string)
            return comparable.CompareTo(y);
        var a = x.ToString() ?? "";
        var b = y.ToString() ?? "";
        if (double.TryParse(a, NumberStyles.Float, CultureInfo.CurrentCulture, out var da)
            && double.TryParse(b, NumberStyles.Float, CultureInfo.CurrentCulture, out var db))
            return da.CompareTo(db);
        return CompareNatural(a, b);
    }

    private static bool IsNumber(object value) => value is sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;

    // Digit runs are compared by their value, the rest by the current culture, ignoring case.
    internal static int CompareNatural(string a, string b)
    {
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            if (char.IsDigit(a[i]) && char.IsDigit(b[j]))
            {
                var si = i;
                var sj = j;
                while (i < a.Length && char.IsDigit(a[i]))
                    i++;
                while (j < b.Length && char.IsDigit(b[j]))
                    j++;
                var na = a[si..i].TrimStart('0');
                var nb = b[sj..j].TrimStart('0');
                var byLength = na.Length.CompareTo(nb.Length);
                if (byLength != 0)
                    return byLength;
                var byDigits = string.CompareOrdinal(na, nb);
                if (byDigits != 0)
                    return byDigits;
            }
            else
            {
                var si = i;
                var sj = j;
                while (i < a.Length && !char.IsDigit(a[i]))
                    i++;
                while (j < b.Length && !char.IsDigit(b[j]))
                    j++;
                var byText = string.Compare(a[si..i], b[sj..j], CultureInfo.CurrentCulture, CompareOptions.IgnoreCase);
                if (byText != 0)
                    return byText;
            }
        }
        return (a.Length - i).CompareTo(b.Length - j);
    }
}

/// <summary>Evaluates a binding on an object without a control in the tree (for sorting and grouping by a binding).</summary>
internal sealed class BindingProbe : Control
{
    public static readonly StyledProperty<object?> ValueProperty =
        AvaloniaProperty.Register<BindingProbe, object?>("Value");

    [ThreadStatic]
    private static BindingProbe? s_probe;

    public static object? Evaluate(BindingBase binding, object? item)
    {
        var probe = s_probe ??= new BindingProbe();
        probe.DataContext = item;
        using (probe.Bind(ValueProperty, binding))
        {
            var value = probe.GetValue(ValueProperty);
            probe.DataContext = null;
            return value;
        }
    }
}
