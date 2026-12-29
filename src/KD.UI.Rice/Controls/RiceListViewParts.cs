using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Material.Icons;
using Material.Icons.Avalonia;

namespace KD.UI.Rice.Controls;

/// <summary>The container of an item of a <see cref="RiceListView"/>: a row of cells, an icon with its text or a tile.</summary>
[TemplatePart("PART_Cells", typeof(RiceListViewCells))]
public class RiceListViewItemContainer : ListBoxItem
{
    private RiceListViewCells? _cells;

    internal RiceListView? Owner => ItemsControl.ItemsControlFromItemContainer(this) as RiceListView;

    protected override Type StyleKeyOverride => typeof(RiceListViewItemContainer);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _cells = e.NameScope.Find<RiceListViewCells>("PART_Cells");
        Rebuild();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ContentProperty)
            Rebuild();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Rebuild();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _cells?.Clear();
    }

    protected override void OnDoubleTapped(TappedEventArgs e)
    {
        base.OnDoubleTapped(e);
        if (Owner is { } owner && Content is { } item && e.Source is not CheckBox)
            owner.Activate(item);
    }

    /// <summary>Makes the cells again (the columns, the view or the item changed).</summary>
    internal void Rebuild()
    {
        if (_cells is not null && Owner is { } owner)
            _cells.Build(owner, Content);
    }

    internal void InvalidateCells() => _cells?.InvalidateMeasure();

    internal void UpdateCheck() => _cells?.UpdateCheck();

    /// <summary>The width a column needs for this item's cell.</summary>
    internal double MeasureCell(RiceListViewColumn column) => _cells?.MeasureCell(column) ?? 0;

    internal string? CellText(int column) => _cells?.CellText(column);
}

/// <summary>
/// The inside of a <see cref="RiceListViewItemContainer"/>: a check box, an icon and a cell per column, laid out as the
/// list view's <see cref="RiceListView.View"/> says.
/// </summary>
public class RiceListViewCells : Panel
{
    private const double CellPadding = 6;
    private const double CheckWidth = 22;
    private const double LargeTileWidth = 96;
    private const double TileWidth = 250;
    private const double MaxSmallWidth = 260;

    private RiceListView? _owner;
    private object? _item;
    private CheckBox? _check;
    private RiceIconPresenter? _icon;
    private readonly List<(RiceListViewColumn Column, Control Cell)> _cellsByColumn = [];
    private readonly List<Border> _gridLines = [];
    private readonly List<IDisposable> _subscriptions = [];

    private RiceListViewMode View => _owner?.View ?? RiceListViewMode.Details;

    internal void Clear()
    {
        foreach (var subscription in _subscriptions)
            subscription.Dispose();
        _subscriptions.Clear();
        Children.Clear();
        _cellsByColumn.Clear();
        _gridLines.Clear();
        _check = null;
        _icon = null;
    }

    internal void Build(RiceListView owner, object? item)
    {
        Clear();
        _owner = owner;
        _item = item;
        var view = owner.View;
        var large = view is RiceListViewMode.LargeIcon or RiceListViewMode.Tile;
        if (owner.ShowCheckBoxes)
        {
            _check = new CheckBox { Focusable = false, MinWidth = 0, Padding = default, VerticalAlignment = VerticalAlignment.Center };
            _check.IsCheckedChanged += (_, _) =>
            {
                if (_item is not null && _check.IsChecked is { } isChecked && isChecked != owner.IsItemChecked(_item))
                    owner.SetItemChecked(_item, isChecked);
            };
            Children.Add(_check);
            UpdateCheck();
        }

        var iconSize = large ? 32 : 16;
        if (item is RiceListViewItem || owner.IconBinding is not null)
        {
            _icon = new RiceIconPresenter { Width = iconSize, Height = iconSize, VerticalAlignment = VerticalAlignment.Center };
            if (item is RiceListViewItem rice)
                _icon.Content = large ? rice.LargeIcon ?? rice.Icon : rice.Icon;
            else if (owner.IconBinding is { } binding)
                _subscriptions.Add(_icon.Bind(ContentPresenter.ContentProperty, binding));
            Children.Add(_icon);
        }

        var columns = owner.VisibleColumns;
        // The other views show the first column (the tiles the first three).
        var shown = view switch
        {
            RiceListViewMode.Details => columns.Count,
            RiceListViewMode.Tile => Math.Min(3, columns.Count),
            _ => Math.Min(1, columns.Count),
        };
        for (var i = 0; i < shown; i++)
        {
            var column = columns[i];
            var cell = CreateCell(owner, column, item, view, i);
            Children.Add(cell);
            _cellsByColumn.Add((column, cell));
        }
        if (owner.ShowGridLines && view == RiceListViewMode.Details)
        {
            // A line at the right edge of every column.
            foreach (var _ in _cellsByColumn)
            {
                var line = new Border { Width = 1, IsHitTestVisible = false };
                _subscriptions.Add(line.Bind(Border.BackgroundProperty, line.GetResourceObservable("RiceBorderBrush")));
                _gridLines.Add(line);
                Children.Add(line);
            }
        }
        if (columns.Count == 0)
        {
            // No columns: the item's text.
            var text = new TextBlock { Text = item?.ToString(), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            Children.Add(text);
        }

        if (item is RiceListViewItem observed)
        {
            NotifyCollectionChangedEventHandler subItemsChanged = (_, _) => Build(owner, item);
            EventHandler<AvaloniaPropertyChangedEventArgs> propertyChanged = (_, e) =>
            {
                if (e.Property == RiceListViewItem.IsCheckedProperty)
                    UpdateCheck();
                else if (_icon is not null && (e.Property == RiceListViewItem.IconProperty || e.Property == RiceListViewItem.LargeIconProperty))
                    _icon.Content = large ? observed.LargeIcon ?? observed.Icon : observed.Icon;
            };
            observed.SubItems.CollectionChanged += subItemsChanged;
            observed.PropertyChanged += propertyChanged;
            _subscriptions.Add(new Unsubscriber(() =>
            {
                observed.SubItems.CollectionChanged -= subItemsChanged;
                observed.PropertyChanged -= propertyChanged;
            }));
        }
        InvalidateMeasure();
        InvalidateVisual();
    }

    private Control CreateCell(RiceListView owner, RiceListViewColumn column, object? item, RiceListViewMode view, int position)
    {
        if (column.CellTemplate is { } template && view == RiceListViewMode.Details)
            return new ContentControl { Content = item, ContentTemplate = template, VerticalAlignment = VerticalAlignment.Center };
        var text = new FormattedCell
        {
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = view == RiceListViewMode.Details ? column.TextAlignment : TextAlignment.Left,
        };
        if (view == RiceListViewMode.LargeIcon)
        {
            text.TextAlignment = TextAlignment.Center;
            text.TextWrapping = TextWrapping.Wrap;
            text.MaxLines = 2;
        }
        if (view == RiceListViewMode.Tile && position > 0)
        {
            text.FontSize = 12;
            _subscriptions.Add(text.Bind(TextBlock.ForegroundProperty, text.GetResourceObservable("RiceForegroundMutedBrush")));
        }
        var index = owner.Columns.IndexOf(column);
        if (column.ValueSelector is null && column.Binding is { } binding)
        {
            // A live binding to the value, which the cell formats with the column's StringFormat.
            text.Format = column.StringFormat;
            _subscriptions.Add(text.Bind(FormattedCell.ValueProperty, binding));
        }
        else if (column.ValueSelector is null && index == 0 && item is RiceListViewItem rice)
            _subscriptions.Add(text.Bind(TextBlock.TextProperty, rice.GetObservable(RiceListViewItem.TextProperty)));
        else
            text.Text = owner.GetCellText(item, column);
        return text;
    }

    internal void UpdateCheck()
    {
        if (_check is not null && _owner is not null)
            _check.IsChecked = _owner.IsItemChecked(_item);
    }

    internal string? CellText(int column) => column < _cellsByColumn.Count ? (_cellsByColumn[column].Cell as TextBlock)?.Text : null;

    internal double MeasureCell(RiceListViewColumn column)
    {
        var position = _cellsByColumn.FindIndex(c => c.Column == column);
        if (position < 0)
            return 0;
        var cell = _cellsByColumn[position].Cell;
        cell.Measure(Size.Infinity);
        return cell.DesiredSize.Width + 2 * CellPadding + (position == 0 ? LeadWidth() : 0);
    }

    // The check box and the small icon before the first cell of a row.
    private double LeadWidth() => (_check is not null ? CheckWidth : 0) + (_icon is not null ? _icon.Width + 4 : 0);

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
            child.Measure(Size.Infinity);
        var view = View;
        var checkHeight = _check?.DesiredSize.Height ?? 0;
        var iconHeight = _icon?.DesiredSize.Height ?? 0;
        var cells = _cellsByColumn.Select(c => c.Cell).ToList();
        if (cells.Count == 0)
            cells = [.. Children.OfType<TextBlock>()];
        switch (view)
        {
            case RiceListViewMode.Details:
            {
                var height = Children.Select(c => c.DesiredSize.Height).DefaultIfEmpty(0).Max();
                return new Size(_owner?.RowWidth ?? 0, Math.Max(26, height + 4));
            }
            case RiceListViewMode.LargeIcon:
            {
                var text = cells.FirstOrDefault();
                text?.Measure(new Size(LargeTileWidth - 8, double.PositiveInfinity));
                return new Size(LargeTileWidth, 6 + iconHeight + 4 + (text?.DesiredSize.Height ?? 0) + 6);
            }
            case RiceListViewMode.Tile:
            {
                var textWidth = TileWidth - 12 - LeadWidthLarge();
                var height = 0.0;
                foreach (var cell in cells)
                {
                    cell.Measure(new Size(textWidth, double.PositiveInfinity));
                    height += cell.DesiredSize.Height;
                }
                return new Size(TileWidth, Math.Max(Math.Max(iconHeight, checkHeight), height) + 12);
            }
            default:
            {
                var width = LeadWidth() + cells.Select(c => c.DesiredSize.Width).DefaultIfEmpty(0).Max() + 2 * CellPadding;
                var height = Children.Select(c => c.DesiredSize.Height).DefaultIfEmpty(0).Max();
                return new Size(Math.Min(MaxSmallWidth, width), Math.Max(24, height + 4));
            }
        }
    }

    private double LeadWidthLarge() => (_check is not null ? CheckWidth : 0) + (_icon is not null ? _icon.Width + 8 : 0);

    protected override Size ArrangeOverride(Size finalSize)
    {
        var cells = _cellsByColumn.Select(c => c.Cell).ToList();
        if (cells.Count == 0)
            cells = [.. Children.OfType<TextBlock>()];
        var h = finalSize.Height;
        switch (View)
        {
            case RiceListViewMode.Details:
            {
                var x = 0.0;
                for (var i = 0; i < _cellsByColumn.Count; i++)
                {
                    var (column, cell) = _cellsByColumn[i];
                    var left = x + CellPadding;
                    if (i == 0)
                        left = ArrangeLead(left, h);
                    var width = Math.Max(0, x + column.Width - CellPadding - left);
                    cell.Arrange(new Rect(left, 0, width, h));
                    x += column.Width;
                }
                x = 0;
                for (var i = 0; i < _gridLines.Count && i < _cellsByColumn.Count; i++)
                {
                    x += _cellsByColumn[i].Column.Width;
                    _gridLines[i].Arrange(new Rect(x - 1, 0, 1, h));
                }
                if (_cellsByColumn.Count == 0 && cells.Count > 0)
                    cells[0].Arrange(new Rect(ArrangeLead(CellPadding, h), 0, Math.Max(0, finalSize.Width - CellPadding), h));
                break;
            }
            case RiceListViewMode.LargeIcon:
            {
                _check?.Arrange(new Rect(2, 2, _check.DesiredSize.Width, _check.DesiredSize.Height));
                var top = 6.0;
                if (_icon is not null)
                {
                    _icon.Arrange(new Rect((finalSize.Width - _icon.Width) / 2, top, _icon.Width, _icon.Height));
                    top += _icon.Height + 4;
                }
                if (cells.FirstOrDefault() is { } text)
                    text.Arrange(new Rect(4, top, finalSize.Width - 8, text.DesiredSize.Height));
                break;
            }
            case RiceListViewMode.Tile:
            {
                var left = 6.0;
                if (_check is not null)
                {
                    _check.Arrange(new Rect(left, (h - _check.DesiredSize.Height) / 2, _check.DesiredSize.Width, _check.DesiredSize.Height));
                    left += CheckWidth;
                }
                if (_icon is not null)
                {
                    _icon.Arrange(new Rect(left, (h - _icon.Height) / 2, _icon.Width, _icon.Height));
                    left += _icon.Width + 8;
                }
                var total = cells.Sum(c => c.DesiredSize.Height);
                var y = (h - total) / 2;
                foreach (var cell in cells)
                {
                    cell.Arrange(new Rect(left, y, Math.Max(0, finalSize.Width - left - 6), cell.DesiredSize.Height));
                    y += cell.DesiredSize.Height;
                }
                break;
            }
            default:
            {
                var left = ArrangeLead(CellPadding, h);
                if (cells.FirstOrDefault() is { } text)
                    text.Arrange(new Rect(left, 0, Math.Max(0, finalSize.Width - left - CellPadding), h));
                break;
            }
        }
        foreach (var cell in _cellsByColumn.Skip(View == RiceListViewMode.Details ? int.MaxValue : View == RiceListViewMode.Tile ? 3 : 1))
            cell.Cell.Arrange(default);
        return finalSize;
    }

    // Places the check box and the small icon from a left edge; returns where the text starts.
    private double ArrangeLead(double left, double height)
    {
        if (_check is not null)
        {
            _check.Arrange(new Rect(left, (height - _check.DesiredSize.Height) / 2, _check.DesiredSize.Width, _check.DesiredSize.Height));
            left += CheckWidth;
        }
        if (_icon is not null)
        {
            _icon.Arrange(new Rect(left, (height - _icon.Height) / 2, _icon.Width, _icon.Height));
            left += _icon.Width + 4;
        }
        return left;
    }

    /// <summary>The text of a cell: its bound value, formatted.</summary>
    private sealed class FormattedCell : TextBlock
    {
        public static readonly StyledProperty<object?> ValueProperty =
            AvaloniaProperty.Register<FormattedCell, object?>("Value");

        public string? Format { get; set; }

        protected override Type StyleKeyOverride => typeof(TextBlock);

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == ValueProperty)
                Text = RiceListView.Format(change.NewValue, Format);
        }
    }

    private sealed class Unsubscriber(Action action) : IDisposable
    {
        public void Dispose() => action();
    }

}

/// <summary>
/// The items panel of a <see cref="RiceListView"/>: rows (details), a grid of icons or tiles, or columns (list), in the
/// order shown (sorted, grouped); group headers drawn above their items, clicked to collapse. Arrow keys move in the
/// layout as seen.
/// </summary>
public class RiceListViewPanel : Panel, INavigableContainer
{
    private const double GroupHeaderHeight = 30;
    private const double OutOfSight = 100_000;

    private readonly Dictionary<Control, Rect> _places = [];
    private readonly List<(RiceListViewGroup Group, Rect Bounds)> _headers = [];
    private readonly List<Control> _order = [];

    private RiceListView? Owner => (this.GetVisualParent() as ItemsPresenter)?.TemplatedParent as RiceListView ?? this.FindAncestorOfType<RiceListView>();

    /// <summary>The group headers and where they are (for the tests).</summary>
    internal IReadOnlyList<(RiceListViewGroup Group, Rect Bounds)> Headers => _headers;

    /// <summary>The containers in the order shown, collapsed groups left out.</summary>
    internal IReadOnlyList<Control> DisplayedContainers => _order;

    protected override Size MeasureOverride(Size availableSize)
    {
        _places.Clear();
        _headers.Clear();
        _order.Clear();
        var owner = Owner;
        if (owner is null)
            return default;
        var view = owner.View;
        var groups = owner.GetGroups();
        var showHeaders = owner.ShowGroups && view != RiceListViewMode.List;
        var rowWidth = owner.RowWidth;
        foreach (var child in Children)
            child.Measure(view == RiceListViewMode.Details ? new Size(rowWidth, double.PositiveInfinity) : Size.Infinity);

        var containers = groups.Select(g => (Group: g, Items: g.ItemIndexes.Select(owner.ContainerFromIndex).OfType<Control>().ToList())).ToList();
        var shown = containers.Where(g => !(showHeaders && g.Group.IsCollapsed)).SelectMany(g => g.Items).ToList();
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        var y = 0.0;
        double extentWidth;
        switch (view)
        {
            case RiceListViewMode.Details:
            {
                extentWidth = Math.Max(rowWidth, width);
                foreach (var (group, items) in containers)
                {
                    if (showHeaders)
                    {
                        _headers.Add((group, new Rect(0, y, extentWidth, GroupHeaderHeight)));
                        y += GroupHeaderHeight;
                        if (group.IsCollapsed)
                            continue;
                    }
                    foreach (var item in items)
                    {
                        _places[item] = new Rect(0, y, extentWidth, item.DesiredSize.Height);
                        _order.Add(item);
                        y += item.DesiredSize.Height;
                    }
                }
                break;
            }
            case RiceListViewMode.List:
            {
                // Columns from top to bottom, as many items in a column as the height holds.
                var cellWidth = shown.Select(c => c.DesiredSize.Width).DefaultIfEmpty(0).Max();
                var cellHeight = shown.Select(c => c.DesiredSize.Height).DefaultIfEmpty(1).Max();
                var perColumn = double.IsFinite(availableSize.Height) ? Math.Max(1, (int)(availableSize.Height / cellHeight)) : int.MaxValue;
                var i = 0;
                foreach (var item in containers.SelectMany(g => g.Items))
                {
                    var column = i / perColumn;
                    var row = i % perColumn;
                    _places[item] = new Rect(column * cellWidth, row * cellHeight, cellWidth, cellHeight);
                    _order.Add(item);
                    y = Math.Max(y, (row + 1) * cellHeight);
                    i++;
                }
                extentWidth = shown.Count == 0 ? 0 : ((shown.Count - 1) / perColumn + 1) * cellWidth;
                break;
            }
            default:
            {
                // A grid of cells of one size: the widest and the highest.
                var cellWidth = shown.Select(c => c.DesiredSize.Width).DefaultIfEmpty(1).Max();
                var cellHeight = shown.Select(c => c.DesiredSize.Height).DefaultIfEmpty(1).Max();
                var perRow = width > 0 ? Math.Max(1, (int)(width / cellWidth)) : Math.Max(1, shown.Count);
                extentWidth = Math.Max(width, Math.Min(shown.Count, perRow) * cellWidth);
                foreach (var (group, items) in containers)
                {
                    if (showHeaders)
                    {
                        _headers.Add((group, new Rect(0, y, extentWidth, GroupHeaderHeight)));
                        y += GroupHeaderHeight;
                        if (group.IsCollapsed)
                            continue;
                    }
                    for (var i = 0; i < items.Count; i++)
                    {
                        _places[items[i]] = new Rect(i % perRow * cellWidth, y + i / perRow * cellHeight, cellWidth, cellHeight);
                        _order.Add(items[i]);
                    }
                    y += (items.Count + perRow - 1) / perRow * cellHeight;
                }
                break;
            }
        }
        owner.GroupLayer?.InvalidateMeasure();
        return new Size(extentWidth, y);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            if (_places.TryGetValue(child, out var place))
                child.Arrange(Owner?.View == RiceListViewMode.Details ? place.WithWidth(Math.Max(place.Width, finalSize.Width)) : place);
            else
                child.Arrange(new Rect(new Point(-OutOfSight, -OutOfSight), child.DesiredSize));
        }
        return finalSize;
    }

    /// <summary>The header of a group at a point, if any (for clicks and the tests).</summary>
    internal RiceListViewGroup? GroupHeaderAt(Point point) => _headers.FirstOrDefault(h => h.Bounds.Contains(point)).Group;

    IInputElement? INavigableContainer.GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
    {
        if (_order.Count == 0)
            return null;
        var current = from as Control;
        while (current is not null && !_places.ContainsKey(current))
            current = current.GetVisualParent() as Control;
        var index = current is null ? -1 : _order.IndexOf(current);
        switch (direction)
        {
            case NavigationDirection.First:
                return _order[0];
            case NavigationDirection.Last:
                return _order[^1];
            case NavigationDirection.Next:
                return index + 1 < _order.Count ? _order[index + 1] : wrap ? _order[0] : null;
            case NavigationDirection.Previous:
                return index > 0 ? _order[index - 1] : index < 0 ? _order[^1] : wrap ? _order[^1] : null;
            case NavigationDirection.PageUp or NavigationDirection.PageDown:
                return Page(index, direction == NavigationDirection.PageDown);
        }
        if (current is null)
            return _order[0];
        var view = Owner?.View;
        if (view == RiceListViewMode.Details && direction is NavigationDirection.Left or NavigationDirection.Right)
            return null;
        // The nearest item in that direction, the ones in line first.
        var from0 = _places[current];
        Control? best = null;
        var bestScore = double.MaxValue;
        foreach (var candidate in _order)
        {
            if (candidate == current)
                continue;
            var to = _places[candidate];
            var (main, cross) = direction switch
            {
                NavigationDirection.Down => (to.Center.Y - from0.Center.Y, Math.Abs(to.Center.X - from0.Center.X)),
                NavigationDirection.Up => (from0.Center.Y - to.Center.Y, Math.Abs(to.Center.X - from0.Center.X)),
                NavigationDirection.Right => (to.Center.X - from0.Center.X, Math.Abs(to.Center.Y - from0.Center.Y)),
                _ => (from0.Center.X - to.Center.X, Math.Abs(to.Center.Y - from0.Center.Y)),
            };
            if (main <= 0.5)
                continue;
            var score = main + cross * 4;
            if (score < bestScore)
                (best, bestScore) = (candidate, score);
        }
        return best;
    }

    // A viewport's height up or down (details), or the first / last item when that is less.
    private Control Page(int index, bool down)
    {
        var viewport = this.FindAncestorOfType<ScrollViewer>()?.Viewport.Height ?? Bounds.Height;
        if (index < 0)
            return down ? _order[0] : _order[^1];
        var y = _places[_order[index]].Y + (down ? viewport : -viewport);
        var target = down
            ? _order.Skip(index).LastOrDefault(c => _places[c].Y <= y)
            : _order.Take(index + 1).FirstOrDefault(c => _places[c].Y >= y);
        return target ?? (down ? _order[^1] : _order[0]);
    }
}

/// <summary>
/// The layer above a <see cref="RiceListView"/>'s items that shows the group headers where the
/// <see cref="RiceListViewPanel"/> left room for them.
/// </summary>
public class RiceListViewGroupLayer : Panel
{
    internal RiceListView? Owner { get; set; }

    private RiceListViewPanel? ItemsPanel => Owner?.ItemsPanelRoot as RiceListViewPanel;

    /// <summary>The group headers (for the tests).</summary>
    internal IReadOnlyList<RiceListViewGroupHeader> Headers => [.. Children.OfType<RiceListViewGroupHeader>()];

    protected override Size MeasureOverride(Size availableSize)
    {
        var headers = ItemsPanel?.Headers ?? [];
        while (Children.Count > headers.Count)
            Children.RemoveAt(Children.Count - 1);
        while (Children.Count < headers.Count)
            Children.Add(new RiceListViewGroupHeader { Layer = this });
        for (var i = 0; i < headers.Count; i++)
        {
            var header = (RiceListViewGroupHeader)Children[i];
            header.Group = headers[i].Group;
            header.Measure(headers[i].Bounds.Size);
        }
        return default;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var panel = ItemsPanel;
        var headers = panel?.Headers ?? [];
        var origin = panel?.TranslatePoint(default, this) ?? default;
        for (var i = 0; i < headers.Count && i < Children.Count; i++)
        {
            // As wide as the rows, or the view when that is wider.
            var bounds = headers[i].Bounds.Translate(origin);
            Children[i].Arrange(bounds.WithWidth(Math.Max(bounds.Width, finalSize.Width - bounds.X - origin.X)));
        }
        return finalSize;
    }

    internal void Toggle(RiceListViewGroup group) => Owner?.SetGroupCollapsed(group.Key, !group.IsCollapsed);
}

/// <summary>The header of a group of a <see cref="RiceListView"/>: a chevron, the group's name, its count and a line; a click collapses or expands it.</summary>
[PseudoClasses(":collapsed")]
public class RiceListViewGroupHeader : TemplatedControl
{
    public static readonly DirectProperty<RiceListViewGroupHeader, string?> HeaderProperty =
        AvaloniaProperty.RegisterDirect<RiceListViewGroupHeader, string?>(nameof(Header), o => o.Header);

    public static readonly DirectProperty<RiceListViewGroupHeader, string?> CountTextProperty =
        AvaloniaProperty.RegisterDirect<RiceListViewGroupHeader, string?>(nameof(CountText), o => o.CountText);

    private RiceListViewGroup? _group;
    private string? _header;
    private string? _countText;

    internal RiceListViewGroupLayer? Layer { get; set; }

    public RiceListViewGroup? Group
    {
        get => _group;
        internal set
        {
            _group = value;
            SetAndRaise(HeaderProperty, ref _header, value?.Header);
            SetAndRaise(CountTextProperty, ref _countText, value is null ? null : $"({value.Indexes.Count})");
            PseudoClasses.Set(":collapsed", value?.IsCollapsed == true);
        }
    }

    public string? Header => _header;

    public string? CountText => _countText;

    protected override Type StyleKeyOverride => typeof(RiceListViewGroupHeader);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_group is not null && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            Layer?.Toggle(_group);
            e.Handled = true;
        }
    }
}

/// <summary>
/// The column headers of a <see cref="RiceListView"/>'s details view: a click sorts by the column (an arrow shows the
/// direction), dragging an edge resizes the column, a double click on an edge fits it to its cells.
/// </summary>
public class RiceListViewHeader : Panel
{
    private const double GripWidth = 8;

    public static readonly StyledProperty<double> HorizontalOffsetProperty =
        AvaloniaProperty.Register<RiceListViewHeader, double>(nameof(HorizontalOffset));

    private RiceListView? _owner;
    private RiceListViewColumn? _resizing;
    private double _resizeStartX;
    private double _resizeStartWidth;

    static RiceListViewHeader()
    {
        AffectsArrange<RiceListViewHeader>(HorizontalOffsetProperty);
    }

    public RiceListViewHeader()
    {
        ClipToBounds = true;
        Background = Brushes.Transparent;
    }

    /// <summary>The horizontal scroll of the rows, which the headers follow.</summary>
    public double HorizontalOffset
    {
        get => GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    internal RiceListView? Owner
    {
        get => _owner;
        set
        {
            _owner = value;
            Refresh();
        }
    }

    /// <summary>The header cells, one per visible column (for the tests).</summary>
    internal IReadOnlyList<RiceListViewColumnHeader> Cells => [.. Children.OfType<RiceListViewColumnHeader>()];

    internal void Refresh()
    {
        Children.Clear();
        if (_owner is null)
            return;
        foreach (var column in _owner.VisibleColumns)
        {
            var cell = new RiceListViewColumnHeader
            {
                Column = column,
                Content = column.Header,
                SortDirection = _owner.SortColumn == column ? _owner.SortDirection : null,
            };
            Children.Add(cell);
        }
        InvalidateMeasure();
    }

    internal double MeasureHeader(RiceListViewColumn column)
    {
        var cell = Children.OfType<RiceListViewColumnHeader>().FirstOrDefault(c => c.Column == column);
        if (cell is null)
            return 0;
        cell.Measure(Size.Infinity);
        return cell.DesiredSize.Width;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var height = 0.0;
        foreach (var cell in Children.OfType<RiceListViewColumnHeader>())
        {
            cell.Measure(new Size(cell.Column?.Width ?? 0, double.PositiveInfinity));
            height = Math.Max(height, cell.DesiredSize.Height);
        }
        return new Size(0, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var x = -HorizontalOffset;
        foreach (var cell in Children.OfType<RiceListViewColumnHeader>())
        {
            var width = cell.Column?.Width ?? 0;
            cell.Arrange(new Rect(x, 0, width, finalSize.Height));
            x += width;
        }
        return finalSize;
    }

    /// <summary>The column whose right edge is at a point, if any.</summary>
    internal RiceListViewColumn? EdgeAt(Point point)
    {
        var x = -HorizontalOffset;
        foreach (var cell in Children.OfType<RiceListViewColumnHeader>())
        {
            x += cell.Column?.Width ?? 0;
            if (Math.Abs(point.X - x) <= GripWidth / 2)
                return cell.Column;
        }
        return null;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var point = e.GetPosition(this);
        if (_resizing is not null)
        {
            _resizing.Width = Math.Max(_resizing.MinWidth, _resizeStartWidth + point.X - _resizeStartX);
            e.Handled = true;
            return;
        }
        Cursor = EdgeAt(point) is not null ? new Cursor(StandardCursorType.SizeWestEast) : null;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetPosition(this);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || EdgeAt(point) is not { } column)
            return;
        if (e.ClickCount == 2)
        {
            _owner?.AutoSizeColumn(column);
            e.Handled = true;
            return;
        }
        _resizing = column;
        _resizeStartX = point.X;
        _resizeStartWidth = column.Width;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_resizing is null)
            return;
        _resizing = null;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _resizing = null;
    }

    internal void OnCellClicked(RiceListViewColumnHeader cell)
    {
        if (cell.Column is { } column)
            _owner?.OnHeaderClicked(column);
    }
}

/// <summary>The header of one column: its title and, when the items are sorted by it, an arrow.</summary>
[PseudoClasses(":ascending", ":descending", ":pressed")]
public class RiceListViewColumnHeader : ContentControl
{
    private ListSortDirection? _sortDirection;

    public RiceListViewColumn? Column { get; internal set; }

    /// <summary>The direction the items are sorted by this column, <c>null</c> when not by this one.</summary>
    public ListSortDirection? SortDirection
    {
        get => _sortDirection;
        internal set
        {
            _sortDirection = value;
            PseudoClasses.Set(":ascending", value == ListSortDirection.Ascending);
            PseudoClasses.Set(":descending", value == ListSortDirection.Descending);
        }
    }

    protected override Type StyleKeyOverride => typeof(RiceListViewColumnHeader);

    private bool _isPressed;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        // Near an edge the header resizes the column instead.
        if (e.Handled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
            || this.GetVisualParent() is RiceListViewHeader header && header.EdgeAt(e.GetPosition(header)) is not null)
            return;
        _isPressed = true;
        PseudoClasses.Set(":pressed", true);
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_isPressed)
            return;
        _isPressed = false;
        PseudoClasses.Set(":pressed", false);
        e.Pointer.Capture(null);
        if (new Rect(Bounds.Size).Contains(e.GetPosition(this)) && this.GetVisualParent() is RiceListViewHeader header)
            header.OnCellClicked(this);
        e.Handled = true;
    }

    /// <summary>Acts as a click on the header (sorts by the column).</summary>
    public void PerformClick()
    {
        if (this.GetVisualParent() is RiceListViewHeader header)
            header.OnCellClicked(this);
    }
}
