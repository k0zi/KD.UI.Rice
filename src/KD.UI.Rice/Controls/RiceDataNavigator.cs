using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Material.Icons;

namespace KD.UI.Rice.Controls;

/// <summary>Event data of <see cref="RiceDataNavigator.AddingNew"/>: set <see cref="NewItem"/> to the item to add.</summary>
public sealed class RiceAddingNewEventArgs() : RoutedEventArgs(RiceDataNavigator.AddingNewEvent)
{
    /// <summary>The item to add; nothing is added while it is null.</summary>
    public object? NewItem { get; set; }
}

/// <summary>Event data of <see cref="RiceDataNavigator.Deleting"/>: set <see cref="Cancel"/> to keep the item.</summary>
public sealed class RiceDeletingEventArgs(object item) : RoutedEventArgs(RiceDataNavigator.DeletingEvent)
{
    public object Item { get; } = item;

    public bool Cancel { get; set; }
}

/// <summary>
/// A tool bar that moves through the items of a list: first, previous, the
/// position ("3 of 120", type a number and Enter to go there), next, last, add a new item, delete the current one.
/// Bind <see cref="Source"/> to the list and <see cref="CurrentItem"/> (or <see cref="Position"/>) to the selection of a
/// list, a grid or a form. It is a <see cref="RiceToolBar"/>: buttons of the app can be added after its own, and it
/// goes into a <see cref="RiceToolBarTray"/>.
/// </summary>
public class RiceDataNavigator : RiceToolBar
{
    public static readonly StyledProperty<IEnumerable?> SourceProperty =
        AvaloniaProperty.Register<RiceDataNavigator, IEnumerable?>(nameof(Source));

    /// <summary>The index of the current item; -1 when the list is empty.</summary>
    public static readonly StyledProperty<int> PositionProperty =
        AvaloniaProperty.Register<RiceDataNavigator, int>(nameof(Position), -1, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<object?> CurrentItemProperty =
        AvaloniaProperty.Register<RiceDataNavigator, object?>(nameof(CurrentItem), defaultBindingMode: BindingMode.TwoWay);

    public static readonly DirectProperty<RiceDataNavigator, int> CountProperty =
        AvaloniaProperty.RegisterDirect<RiceDataNavigator, int>(nameof(Count), o => o.Count);

    public static readonly StyledProperty<bool> ShowAddNewProperty =
        AvaloniaProperty.Register<RiceDataNavigator, bool>(nameof(ShowAddNew), true);

    public static readonly StyledProperty<bool> ShowDeleteProperty =
        AvaloniaProperty.Register<RiceDataNavigator, bool>(nameof(ShowDelete), true);

    public static readonly RoutedEvent<RiceAddingNewEventArgs> AddingNewEvent =
        RoutedEvent.Register<RiceDataNavigator, RiceAddingNewEventArgs>(nameof(AddingNew), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<RiceDeletingEventArgs> DeletingEvent =
        RoutedEvent.Register<RiceDataNavigator, RiceDeletingEventArgs>(nameof(Deleting), RoutingStrategies.Bubble);

    private readonly RiceToolBarButton _first;
    private readonly RiceToolBarButton _previous;
    private readonly TextBox _position;
    private readonly TextBlock _countText;
    private readonly RiceToolBarButton _next;
    private readonly RiceToolBarButton _last;
    private readonly Separator _editSeparator;
    private readonly RiceToolBarButton _addNew;
    private readonly RiceToolBarButton _delete;
    private INotifyCollectionChanged? _watched;
    private int _count;
    private bool _updating;

    public RiceDataNavigator()
    {
        _first = Button(MaterialIconKind.PageFirst, RiceStrings.DataNavigatorFirst, "PART_First", MoveFirst);
        _previous = Button(MaterialIconKind.ChevronLeft, RiceStrings.DataNavigatorPrevious, "PART_Previous", MovePrevious);
        _position = new TextBox
        {
            Name = "PART_Position",
            Width = 56,
            MinWidth = 0,
            TextAlignment = TextAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        ToolTip.SetTip(_position, RiceStrings.DataNavigatorPosition);
        Avalonia.Automation.AutomationProperties.SetName(_position, RiceStrings.DataNavigatorPosition);
        SetOverflowMode(_position, RiceToolBarOverflow.Never);
        _position.KeyDown += OnPositionKeyDown;
        _position.LostFocus += (_, _) => UpdateParts();
        _countText = new TextBlock { Name = "PART_Count", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0) };
        SetOverflowMode(_countText, RiceToolBarOverflow.Never);
        _next = Button(MaterialIconKind.ChevronRight, RiceStrings.DataNavigatorNext, "PART_Next", MoveNext);
        _last = Button(MaterialIconKind.PageLast, RiceStrings.DataNavigatorLast, "PART_Last", MoveLast);
        _editSeparator = new Separator();
        _addNew = Button(MaterialIconKind.Plus, RiceStrings.DataNavigatorAddNew, "PART_AddNew", () => AddNew());
        _delete = Button(MaterialIconKind.DeleteOutline, RiceStrings.DataNavigatorDelete, "PART_Delete", () => DeleteCurrent());
        foreach (var part in new Control[] { _first, _previous, new Separator(), _position, _countText, new Separator(), _next, _last, _editSeparator, _addNew, _delete })
            Items.Add(part);
        UpdateParts();
    }

    private static RiceToolBarButton Button(MaterialIconKind icon, string text, string name, Action action)
    {
        var button = new RiceToolBarButton { Name = name, Icon = icon, Content = text, DisplayStyle = RiceToolBarDisplayStyle.Icon };
        button.Click += (_, e) =>
        {
            action();
            e.Handled = true;
        };
        return button;
    }

    /// <summary>The list to move through (its items are not shown here).</summary>
    public IEnumerable? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <inheritdoc cref="PositionProperty"/>
    public int Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    /// <summary>
    /// The current item: bind it to the selection of the list or grid that shows <see cref="Source"/>. While the list
    /// has items there is always one: a <c>null</c> from outside brings the one at <see cref="Position"/> back.
    /// </summary>
    public object? CurrentItem
    {
        get => GetValue(CurrentItemProperty);
        set => SetValue(CurrentItemProperty, value);
    }

    /// <summary>The number of items.</summary>
    public int Count
    {
        get => _count;
        private set => SetAndRaise(CountProperty, ref _count, value);
    }

    public bool ShowAddNew
    {
        get => GetValue(ShowAddNewProperty);
        set => SetValue(ShowAddNewProperty, value);
    }

    public bool ShowDelete
    {
        get => GetValue(ShowDeleteProperty);
        set => SetValue(ShowDeleteProperty, value);
    }

    /// <summary>Makes a new item for <see cref="AddNew"/> (the <see cref="AddingNew"/> event can give one too).</summary>
    public Func<object?>? NewItemFactory { get; set; }

    /// <summary>A new item is to be added: set <see cref="RiceAddingNewEventArgs.NewItem"/>.</summary>
    public event EventHandler<RiceAddingNewEventArgs>? AddingNew
    {
        add => AddHandler(AddingNewEvent, value);
        remove => RemoveHandler(AddingNewEvent, value);
    }

    /// <summary>The current item is to be deleted: <see cref="RiceDeletingEventArgs.Cancel"/> keeps it.</summary>
    public event EventHandler<RiceDeletingEventArgs>? Deleting
    {
        add => AddHandler(DeletingEvent, value);
        remove => RemoveHandler(DeletingEvent, value);
    }

    protected override Type StyleKeyOverride => typeof(RiceToolBar);

    private IList? EditableList => Source is IList { IsReadOnly: false, IsFixedSize: false } list ? list : null;

    private object? ItemAt(int index)
    {
        if (index < 0 || Source is null)
            return null;
        if (Source is IList list)
            return index < list.Count ? list[index] : null;
        return Source.Cast<object?>().ElementAtOrDefault(index);
    }

    private int IndexOf(object? item)
    {
        if (item is null || Source is null)
            return -1;
        if (Source is IList list)
            return list.IndexOf(item);
        var i = 0;
        foreach (var candidate in Source)
        {
            if (Equals(candidate, item))
                return i;
            i++;
        }
        return -1;
    }

    private int CountItems() => Source switch
    {
        null => 0,
        ICollection collection => collection.Count,
        _ => Source.Cast<object?>().Count(),
    };

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SourceProperty)
        {
            if (_watched is not null)
                _watched.CollectionChanged -= OnSourceChanged;
            _watched = Source as INotifyCollectionChanged;
            if (_watched is not null)
                _watched.CollectionChanged += OnSourceChanged;
            Count = CountItems();
            var index = IndexOf(CurrentItem);
            Go(index >= 0 ? index : Count > 0 ? 0 : -1);
        }
        else if (change.Property == ShowAddNewProperty || change.Property == ShowDeleteProperty)
            UpdateParts();
        else if (_updating)
            return;
        else if (change.Property == PositionProperty)
            Go(Position);
        else if (change.Property == CurrentItemProperty)
        {
            var index = IndexOf(CurrentItem);
            if (index >= 0)
                Go(index);
            else
            {
                // No current item from outside (a list lost its selection, e.g. its item was deleted): there is always one
                // while the list has items, so the position comes back once the list's own changes are through.
                Dispatcher.UIThread.Post(() =>
                {
                    if (IndexOf(CurrentItem) < 0)
                        Go(Position < 0 ? 0 : Position);
                });
            }
        }
    }

    private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Count = CountItems();
        // the current item stays current; a removed one hands over to the item in its place
        var index = IndexOf(CurrentItem);
        Go(index >= 0 ? index : Math.Min(Position, Count - 1));
    }

    /// <summary>Goes to a position (kept between the first and the last item).</summary>
    private void Go(int index)
    {
        index = Count == 0 ? -1 : Math.Clamp(index, 0, Count - 1);
        _updating = true;
        try
        {
            SetCurrentValue(PositionProperty, index);
            SetCurrentValue(CurrentItemProperty, ItemAt(index));
        }
        finally
        {
            _updating = false;
        }
        UpdateParts();
    }

    private void UpdateParts()
    {
        var position = Position;
        _first.IsEnabled = _previous.IsEnabled = position > 0;
        _next.IsEnabled = _last.IsEnabled = position >= 0 && position < Count - 1;
        _position.IsEnabled = Count > 0;
        _position.Text = position >= 0 ? (position + 1).ToString(CultureInfo.CurrentCulture) : "0";
        _countText.Text = string.Format(CultureInfo.CurrentCulture, RiceStrings.DataNavigatorCount, Count);
        _addNew.IsVisible = ShowAddNew;
        _delete.IsVisible = ShowDelete;
        _editSeparator.IsVisible = ShowAddNew || ShowDelete;
        _addNew.IsEnabled = EditableList is not null;
        _delete.IsEnabled = EditableList is not null && position >= 0;
    }

    public void MoveFirst() => Go(0);

    public void MovePrevious() => Go(Math.Max(0, Position - 1));

    public void MoveNext() => Go(Position + 1);

    public void MoveLast() => Go(Count - 1);

    /// <summary>Adds a new item (from <see cref="AddingNew"/> or <see cref="NewItemFactory"/>) to the end and goes to it.</summary>
    public bool AddNew()
    {
        if (EditableList is not { } list)
            return false;
        var args = new RiceAddingNewEventArgs { NewItem = NewItemFactory?.Invoke() };
        RaiseEvent(args);
        if (args.NewItem is not { } item)
            return false;
        list.Add(item);
        Go(IndexOf(item));
        return true;
    }

    /// <summary>Deletes the current item (<see cref="Deleting"/> may cancel); the next one becomes current.</summary>
    public bool DeleteCurrent()
    {
        if (EditableList is not { } list || CurrentItem is not { } item)
            return false;
        var args = new RiceDeletingEventArgs(item);
        RaiseEvent(args);
        if (args.Cancel)
            return false;
        var position = Position;
        list.Remove(item);
        if (_watched is null)
        {
            Count = CountItems();
            Go(Math.Min(position, Count - 1));
        }
        return true;
    }

    private void OnPositionKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                if (int.TryParse(_position.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var number))
                    Go(number - 1);
                else
                    UpdateParts();
                _position.SelectAll();
                e.Handled = true;
                break;
            case Key.Escape:
                UpdateParts();
                e.Handled = true;
                break;
        }
    }
}
