using System.Collections;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Metadata;

namespace KD.UI.Rice.Controls;

/// <summary>
/// A column of a <see cref="RiceListView"/> in the details view. The cells show
/// <see cref="Binding"/> on the item (or <see cref="ValueSelector"/>, or, for a <see cref="RiceListViewItem"/>, its
/// text and sub items in column order); <see cref="CellTemplate"/> shows any control instead.
/// </summary>
public class RiceListViewColumn : AvaloniaObject
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<RiceListViewColumn, object?>(nameof(Header));

    public static readonly StyledProperty<double> WidthProperty =
        AvaloniaProperty.Register<RiceListViewColumn, double>(nameof(Width), 120, defaultBindingMode: BindingMode.TwoWay,
            coerce: (o, v) => Math.Max(((RiceListViewColumn)o).MinWidth, double.IsFinite(v) ? v : 120));

    public static readonly StyledProperty<double> MinWidthProperty =
        AvaloniaProperty.Register<RiceListViewColumn, double>(nameof(MinWidth), 32);

    public static readonly StyledProperty<TextAlignment> TextAlignmentProperty =
        AvaloniaProperty.Register<RiceListViewColumn, TextAlignment>(nameof(TextAlignment));

    /// <summary>The header can be clicked to sort the items by this column. Default true.</summary>
    public static readonly StyledProperty<bool> CanSortProperty =
        AvaloniaProperty.Register<RiceListViewColumn, bool>(nameof(CanSort), true);

    public static readonly StyledProperty<bool> IsVisibleProperty =
        AvaloniaProperty.Register<RiceListViewColumn, bool>(nameof(IsVisible), true);

    /// <summary>Shows the cells: the item is the data context.</summary>
    public static readonly StyledProperty<IDataTemplate?> CellTemplateProperty =
        AvaloniaProperty.Register<RiceListViewColumn, IDataTemplate?>(nameof(CellTemplate));

    /// <summary>The cell's value: a binding on the item (use <c>x:DataType</c> or a <c>ReflectionBinding</c>).</summary>
    [AssignBinding]
    [InheritDataTypeFromItems(nameof(RiceListView.ItemsSource), AncestorType = typeof(RiceListView))]
    public BindingBase? Binding { get; set; }

    /// <summary>The cell's value from the item, in code (also what the column sorts by). Wins over <see cref="Binding"/>.</summary>
    public Func<object?, object?>? ValueSelector { get; set; }

    /// <summary>What the column sorts by, in code (e.g. the bytes of a size shown as "2.4 MB"); the cell's value when not set.</summary>
    public Func<object?, object?>? SortValueSelector { get; set; }

    /// <summary>Formats the value of a cell (e.g. <c>"N2"</c>, <c>"yyyy-MM-dd"</c>), when it is <see cref="IFormattable"/>.</summary>
    public string? StringFormat { get; set; }

    /// <summary>Compares the values of two cells when sorting; by default numbers, dates and texts (natural order).</summary>
    public IComparer? SortComparer { get; set; }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public double Width
    {
        get => GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    public double MinWidth
    {
        get => GetValue(MinWidthProperty);
        set => SetValue(MinWidthProperty, value);
    }

    public TextAlignment TextAlignment
    {
        get => GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <inheritdoc cref="CanSortProperty"/>
    public bool CanSort
    {
        get => GetValue(CanSortProperty);
        set => SetValue(CanSortProperty, value);
    }

    public bool IsVisible
    {
        get => GetValue(IsVisibleProperty);
        set => SetValue(IsVisibleProperty, value);
    }

    /// <inheritdoc cref="CellTemplateProperty"/>
    public IDataTemplate? CellTemplate
    {
        get => GetValue(CellTemplateProperty);
        set => SetValue(CellTemplateProperty, value);
    }

    internal event EventHandler<AvaloniaPropertyChangedEventArgs>? Changed;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        Changed?.Invoke(this, change);
    }
}

/// <summary>
/// An item of a <see cref="RiceListView"/> made in XAML or code: <see cref="Text"/>
/// in the first column and <see cref="SubItems"/> in the next ones, an <see cref="Icon"/>, a <see cref="Group"/> and a
/// check. Data items of any type work too, with the columns' bindings.
/// </summary>
public class RiceListViewItem : AvaloniaObject
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<RiceListViewItem, string?>(nameof(Text));

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<RiceListViewItem, object?>(nameof(Icon));

    /// <summary>The icon of the large icon and tile views; <see cref="Icon"/> when not set.</summary>
    public static readonly StyledProperty<object?> LargeIconProperty =
        AvaloniaProperty.Register<RiceListViewItem, object?>(nameof(LargeIcon));

    public static readonly StyledProperty<string?> GroupProperty =
        AvaloniaProperty.Register<RiceListViewItem, string?>(nameof(Group));

    public static readonly StyledProperty<bool> IsCheckedProperty =
        AvaloniaProperty.Register<RiceListViewItem, bool>(nameof(IsChecked), defaultBindingMode: BindingMode.TwoWay);

    public RiceListViewItem()
    {
    }

    public RiceListViewItem(string text, params string[] subItems)
    {
        Text = text;
        SubItems.AddRange(subItems);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>The texts of the columns after the first.</summary>
    [Content]
    public AvaloniaList<string> SubItems { get; } = [];

    /// <summary>An <c>IImage</c>, a <c>MaterialIconKind</c> or a string (e.g. an emoji).</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <inheritdoc cref="LargeIconProperty"/>
    public object? LargeIcon
    {
        get => GetValue(LargeIconProperty);
        set => SetValue(LargeIconProperty, value);
    }

    /// <summary>The group the item is shown in when <see cref="RiceListView.ShowGroups"/> is on.</summary>
    public string? Group
    {
        get => GetValue(GroupProperty);
        set => SetValue(GroupProperty, value);
    }

    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>Any data of the app.</summary>
    public object? Tag { get; set; }

    /// <summary>The text of a column: 0 is <see cref="Text"/>, then the sub items.</summary>
    public string? GetText(int column) => column == 0 ? Text : column - 1 < SubItems.Count ? SubItems[column - 1] : null;

    public override string ToString() => Text ?? "";
}

/// <summary>A group of a <see cref="RiceListView"/>: its key, its items (indexes into <c>Items</c>) and whether it is collapsed.</summary>
public sealed class RiceListViewGroup
{
    internal RiceListViewGroup(object? key, string header)
    {
        Key = key;
        Header = header;
    }

    /// <summary>The group's key (<c>null</c> for the items without a group).</summary>
    public object? Key { get; }

    public string Header { get; }

    /// <summary>The indexes of the group's items in <c>Items</c>, in the order shown.</summary>
    public IReadOnlyList<int> Indexes => ItemIndexes;

    internal List<int> ItemIndexes { get; } = [];

    public bool IsCollapsed { get; internal set; }
}
