using System.Collections;
using System.Collections.Specialized;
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

/// <summary>Event data of <see cref="RiceCheckedListBox.ItemCheck"/>.</summary>
public sealed class RiceItemCheckEventArgs(object item, int index, bool isChecked) : RoutedEventArgs(RiceCheckedListBox.ItemCheckEvent)
{
    public object Item { get; } = item;

    /// <summary>The item's index in <c>Items</c>.</summary>
    public int Index { get; } = index;

    public bool IsChecked { get; } = isChecked;
}

/// <summary>
/// A list with a check box per item. <see cref="CheckedItems"/> (bindable both
/// ways, e.g. to an <c>ObservableCollection</c> of the view model) holds the checked items; <see cref="ItemCheck"/>
/// tells about every change. <see cref="ShowSelectAll"/> adds a "Select all" check box (three state) and
/// <see cref="ShowFilter"/> a filter box: the items whose text does not contain the filter are hidden, and "Select all"
/// then checks the shown ones only. A <c>ListBox</c> underneath, so items are also selected and focused.
/// </summary>
[TemplatePart("PART_SelectAll", typeof(CheckBox))]
[PseudoClasses(":no-matches", ":filtered")]
public class RiceCheckedListBox : ListBox
{
    /// <summary>A click on an item's text checks it too. Default true.</summary>
    public static readonly StyledProperty<bool> CheckOnClickProperty =
        AvaloniaProperty.Register<RiceCheckedListBox, bool>(nameof(CheckOnClick), true);

    public static readonly StyledProperty<bool> ShowSelectAllProperty =
        AvaloniaProperty.Register<RiceCheckedListBox, bool>(nameof(ShowSelectAll));

    public static readonly StyledProperty<bool> ShowFilterProperty =
        AvaloniaProperty.Register<RiceCheckedListBox, bool>(nameof(ShowFilter));

    public static readonly StyledProperty<string?> FilterTextProperty =
        AvaloniaProperty.Register<RiceCheckedListBox, string?>(nameof(FilterText), defaultBindingMode: BindingMode.TwoWay);

    public static readonly DirectProperty<RiceCheckedListBox, IList> CheckedItemsProperty =
        AvaloniaProperty.RegisterDirect<RiceCheckedListBox, IList>(nameof(CheckedItems), o => o.CheckedItems, (o, v) => o.CheckedItems = v,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly DirectProperty<RiceCheckedListBox, string> SelectAllTextProperty =
        AvaloniaProperty.RegisterDirect<RiceCheckedListBox, string>(nameof(SelectAllText), o => o.SelectAllText);

    public static readonly RoutedEvent<RiceItemCheckEventArgs> ItemCheckEvent =
        RoutedEvent.Register<RiceCheckedListBox, RiceItemCheckEventArgs>(nameof(ItemCheck), RoutingStrategies.Bubble);

    private readonly HashSet<object> _checked = [];
    private IList _checkedItems = new AvaloniaList<object>();
    private CheckBox? _selectAll;
    private bool _syncing;
    private string _selectAllText = RiceStrings.CheckedListSelectAll;

    public RiceCheckedListBox()
    {
        Subscribe(_checkedItems);
        Items.CollectionChanged += (_, e) => OnItemsChanged(e);
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
    }

    /// <inheritdoc cref="CheckOnClickProperty"/>
    public bool CheckOnClick
    {
        get => GetValue(CheckOnClickProperty);
        set => SetValue(CheckOnClickProperty, value);
    }

    /// <summary>A "Select all" check box above the items: checked, unchecked or in between.</summary>
    public bool ShowSelectAll
    {
        get => GetValue(ShowSelectAllProperty);
        set => SetValue(ShowSelectAllProperty, value);
    }

    /// <summary>A filter box above the items.</summary>
    public bool ShowFilter
    {
        get => GetValue(ShowFilterProperty);
        set => SetValue(ShowFilterProperty, value);
    }

    /// <summary>Only the items whose text contains this (case ignored) are shown.</summary>
    public string? FilterText
    {
        get => GetValue(FilterTextProperty);
        set => SetValue(FilterTextProperty, value);
    }

    /// <summary>The text of an item for the filter; by default its <c>DisplayMemberBinding</c> or <c>ToString()</c>.</summary>
    public Func<object?, string?>? TextSelector { get; set; }

    /// <summary>
    /// The checked items, in the order of <c>Items</c> (when the list view adds them). Set it to a collection of your own
    /// (an <c>ObservableCollection</c>): the checks follow its changes and change it.
    /// </summary>
    public IList CheckedItems
    {
        get => _checkedItems;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(value, _checkedItems))
                return;
            Unsubscribe(_checkedItems);
            SetAndRaise(CheckedItemsProperty, ref _checkedItems, value);
            Subscribe(value);
            SyncFromList();
        }
    }

    /// <summary>The indexes of the checked items in <c>Items</c>.</summary>
    public IReadOnlyList<int> CheckedIndices => [.. Items.Select((item, index) => (item, index)).Where(x => IsItemChecked(x.item)).Select(x => x.index)];

    /// <summary>The text of the "Select all" check box, with the counts.</summary>
    public string SelectAllText
    {
        get => _selectAllText;
        private set => SetAndRaise(SelectAllTextProperty, ref _selectAllText, value);
    }

    /// <summary>An item was checked or unchecked (by the user or in code).</summary>
    public event EventHandler<RiceItemCheckEventArgs>? ItemCheck
    {
        add => AddHandler(ItemCheckEvent, value);
        remove => RemoveHandler(ItemCheckEvent, value);
    }

    protected override Type StyleKeyOverride => typeof(RiceCheckedListBox);

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new RiceCheckedListBoxItem();

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) =>
        NeedsContainer<RiceCheckedListBoxItem>(item, out recycleKey);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_selectAll is not null)
            _selectAll.Click -= OnSelectAllClick;
        _selectAll = e.NameScope.Find<CheckBox>("PART_SelectAll");
        if (_selectAll is not null)
            _selectAll.Click += OnSelectAllClick;
        UpdateSelectAll();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == FilterTextProperty)
            ApplyFilter();
    }

    // ---- checks ----

    public bool IsItemChecked(object? item) => item is not null && _checked.Contains(item);

    /// <summary>Checks or unchecks an item; raises <see cref="ItemCheck"/> when that changes it.</summary>
    public void SetItemChecked(object item, bool isChecked)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (IsItemChecked(item) == isChecked)
            return;
        if (isChecked)
            _checked.Add(item);
        else
            _checked.Remove(item);
        _syncing = true;
        try
        {
            if (isChecked)
                InsertInOrder(item);
            else
                _checkedItems.Remove(item);
        }
        finally
        {
            _syncing = false;
        }
        Updated(item);
        RaiseEvent(new RiceItemCheckEventArgs(item, Items.IndexOf(item), isChecked));
    }

    public void SetItemChecked(int index, bool isChecked) => SetItemChecked(Items[index] ?? throw new ArgumentOutOfRangeException(nameof(index)), isChecked);

    /// <summary>Checks or unchecks every item shown (the ones the filter lets through).</summary>
    public void SetAllChecked(bool isChecked)
    {
        foreach (var item in ShownItems().ToList())
            SetItemChecked(item, isChecked);
    }

    /// <summary>The items the filter lets through, in order.</summary>
    public IEnumerable<object> ShownItems() => Items.OfType<object>().Where(Matches);

    // The checked items are kept in the order of Items.
    private void InsertInOrder(object item)
    {
        var index = Items.IndexOf(item);
        var position = 0;
        foreach (var other in _checkedItems)
        {
            if (Items.IndexOf(other) > index)
                break;
            position++;
        }
        _checkedItems.Insert(position, item);
    }

    private void Updated(object? item)
    {
        foreach (var container in GetRealizedContainers().OfType<RiceCheckedListBoxItem>())
        {
            if (item is null || Equals(container.Content, item))
                container.IsChecked = IsItemChecked(container.Content);
        }
        UpdateSelectAll();
    }

    private void Subscribe(IList list)
    {
        if (list is INotifyCollectionChanged observable)
            observable.CollectionChanged += OnCheckedItemsChanged;
    }

    private void Unsubscribe(IList list)
    {
        if (list is INotifyCollectionChanged observable)
            observable.CollectionChanged -= OnCheckedItemsChanged;
    }

    // The bound list changed from outside: the checks follow.
    private void OnCheckedItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!_syncing)
            SyncFromList();
    }

    private void SyncFromList()
    {
        var now = new HashSet<object>(_checkedItems.OfType<object>());
        var changed = _checked.Except(now).Concat(now.Except(_checked)).ToList();
        _checked.Clear();
        _checked.UnionWith(now);
        Updated(null);
        foreach (var item in changed)
            RaiseEvent(new RiceItemCheckEventArgs(item, Items.IndexOf(item), _checked.Contains(item)));
    }

    private void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        // A removed item is no longer checked.
        if (e.OldItems is null)
        {
            UpdateSelectAll();
            return;
        }
        foreach (var item in e.OldItems.OfType<object>().Where(i => !Items.Contains(i)).ToList())
            SetItemChecked(item, false);
        UpdateSelectAll();
    }

    // ---- select all ----

    private void OnSelectAllClick(object? sender, RoutedEventArgs e)
    {
        SetAllChecked(!ShownItems().All(IsItemChecked));
        UpdateSelectAll();
    }

    private void UpdateSelectAll()
    {
        var shown = ShownItems().ToList();
        var count = shown.Count(IsItemChecked);
        SelectAllText = string.Format(RiceStrings.CheckedListSelectAllCount, RiceStrings.CheckedListSelectAll, count, shown.Count);
        if (_selectAll is not null)
            _selectAll.IsChecked = count == 0 ? false : count == shown.Count ? true : null;
    }

    // ---- filter ----

    internal bool Matches(object? item)
    {
        if (string.IsNullOrEmpty(FilterText))
            return true;
        var text = TextSelector is { } selector ? selector(item)
            : DisplayMemberBinding is BindingBase binding ? BindingProbe.Evaluate(binding, item)?.ToString()
            : item?.ToString();
        return text?.Contains(FilterText, StringComparison.CurrentCultureIgnoreCase) == true;
    }

    private void ApplyFilter()
    {
        foreach (var container in GetRealizedContainers().OfType<RiceCheckedListBoxItem>())
            container.IsVisible = Matches(container.Content);
        PseudoClasses.Set(":filtered", !string.IsNullOrEmpty(FilterText));
        PseudoClasses.Set(":no-matches", ItemCount > 0 && !ShownItems().Any());
        // A hidden item is not selected.
        if (SelectedItems is { } selected)
        {
            foreach (var item in selected.OfType<object>().Where(i => !Matches(i)).ToList())
                selected.Remove(item);
        }
        UpdateSelectAll();
    }

    // ---- input ----

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Space || e.Source is TextBox || SelectedItems is not { Count: > 0 } selected)
            return;
        // Space checks the selected items (or unchecks them all when all are checked).
        var items = selected.OfType<object>().ToList();
        var check = !items.All(IsItemChecked);
        foreach (var item in items)
            SetItemChecked(item, check);
        e.Handled = true;
    }

    internal void OnContainerClicked(RiceCheckedListBoxItem container, bool onCheckBox)
    {
        if ((onCheckBox || CheckOnClick) && container.Content is { } item)
            SetItemChecked(item, !IsItemChecked(item));
    }
}

/// <summary>An item of a <see cref="RiceCheckedListBox"/>: a check box and the content.</summary>
[TemplatePart("PART_Check", typeof(CheckBox))]
public class RiceCheckedListBoxItem : ListBoxItem
{
    public static readonly StyledProperty<bool> IsCheckedProperty =
        AvaloniaProperty.Register<RiceCheckedListBoxItem, bool>(nameof(IsChecked));

    private CheckBox? _check;

    /// <summary>Whether the item is checked (shown by the check box; set by the list).</summary>
    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        internal set => SetValue(IsCheckedProperty, value);
    }

    private RiceCheckedListBox? Owner => ItemsControl.ItemsControlFromItemContainer(this) as RiceCheckedListBox;

    protected override Type StyleKeyOverride => typeof(RiceCheckedListBoxItem);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_check is not null)
            _check.Click -= OnCheckClick;
        _check = e.NameScope.Find<CheckBox>("PART_Check");
        if (_check is not null)
        {
            _check.Click += OnCheckClick;
            _check.IsChecked = IsChecked;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsCheckedProperty && _check is not null)
            _check.IsChecked = IsChecked;
        else if (change.Property == ContentProperty)
            Refresh();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Refresh();
    }

    private void Refresh()
    {
        if (Owner is not { } owner)
            return;
        IsChecked = owner.IsItemChecked(Content);
        IsVisible = owner.Matches(Content);
    }

    private void OnCheckClick(object? sender, RoutedEventArgs e)
    {
        Owner?.OnContainerClicked(this, onCheckBox: true);
        // The list decides: the box shows its state, not its own toggle.
        if (_check is not null)
            _check.IsChecked = IsChecked;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.InitialPressMouseButton == MouseButton.Left && e.Source is not CheckBox && new Rect(Bounds.Size).Contains(e.GetPosition(this))
            && !IsInCheckBox(e.Source))
            Owner?.OnContainerClicked(this, onCheckBox: false);
    }

    private bool IsInCheckBox(object? source) => source is Visual visual && _check is not null && (visual == _check || _check.IsVisualAncestorOf(visual));
}
