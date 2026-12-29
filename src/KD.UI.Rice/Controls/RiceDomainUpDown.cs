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
using Avalonia.Media;
using Avalonia.Metadata;

namespace KD.UI.Rice.Controls;

/// <summary>
/// Steps through a list of texts with up / down buttons ("Small", "Medium",
/// "Large"). The up button and the Up key go up the list (to the previous item), the down button and Down to the next
/// one; the mouse wheel and Page Up / Page Down step too. With <see cref="Wrap"/> the list goes round. When it is not
/// <see cref="IsReadOnly"/> any text may be typed: one that matches an item selects it on Enter (or when the focus
/// leaves), another one is kept with no item selected. Read only, the typed letters find the next item that starts
/// with them.
/// </summary>
[TemplatePart("PART_Spinner", typeof(ButtonSpinner))]
[TemplatePart("PART_TextBox", typeof(TextBox))]
public class RiceDomainUpDown : TemplatedControl
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<RiceDomainUpDown, IEnumerable?>(nameof(ItemsSource));

    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<RiceDomainUpDown, int>(nameof(SelectedIndex), -1, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<RiceDomainUpDown, object?>(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<RiceDomainUpDown, string?>(nameof(Text), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<RiceDomainUpDown, bool>(nameof(IsReadOnly));

    public static readonly StyledProperty<bool> WrapProperty =
        AvaloniaProperty.Register<RiceDomainUpDown, bool>(nameof(Wrap));

    public static readonly StyledProperty<bool> IsSortedProperty =
        AvaloniaProperty.Register<RiceDomainUpDown, bool>(nameof(IsSorted));

    public static readonly StyledProperty<Location> ButtonSpinnerLocationProperty =
        AvaloniaProperty.Register<RiceDomainUpDown, Location>(nameof(ButtonSpinnerLocation), Location.Right);

    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<RiceDomainUpDown, string?>(nameof(PlaceholderText));

    public static readonly StyledProperty<TextAlignment> TextAlignmentProperty =
        AvaloniaProperty.Register<RiceDomainUpDown, TextAlignment>(nameof(TextAlignment));

    public static readonly RoutedEvent<RoutedEventArgs> SelectedItemChangedEvent =
        RoutedEvent.Register<RiceDomainUpDown, RoutedEventArgs>(nameof(SelectedItemChanged), RoutingStrategies.Bubble);

    private ButtonSpinner? _spinner;
    private TextBox? _textBox;
    private List<object> _shown = [];
    private INotifyCollectionChanged? _watched;
    private bool _updating;
    private string _typed = "";
    private DateTime _typedAt;

    static RiceDomainUpDown()
    {
        FocusableProperty.OverrideDefaultValue<RiceDomainUpDown>(true);
    }

    public RiceDomainUpDown()
    {
        Items.CollectionChanged += (_, _) => Refresh();
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
        AddHandler(TextInputEvent, OnPreviewTextInput, RoutingStrategies.Tunnel);
    }

    /// <summary>The items, when <see cref="ItemsSource"/> is not set (in XAML: the content).</summary>
    [Content]
    public AvaloniaList<object> Items { get; } = [];

    /// <summary>The items to step through (in place of <see cref="Items"/>).</summary>
    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>The index of the selected item in <see cref="ShownItems"/> (sorted with <see cref="IsSorted"/>); -1 when none.</summary>
    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>The text shown: the selected item's, or any text typed when not <see cref="IsReadOnly"/>.</summary>
    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Only the items can be chosen; typed letters find an item.</summary>
    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>After the last item comes the first one, and before the first the last.</summary>
    public bool Wrap
    {
        get => GetValue(WrapProperty);
        set => SetValue(WrapProperty, value);
    }

    /// <summary>The items in the order of their texts.</summary>
    public bool IsSorted
    {
        get => GetValue(IsSortedProperty);
        set => SetValue(IsSortedProperty, value);
    }

    /// <summary>The buttons on the right (default) or on the left.</summary>
    public Location ButtonSpinnerLocation
    {
        get => GetValue(ButtonSpinnerLocationProperty);
        set => SetValue(ButtonSpinnerLocationProperty, value);
    }

    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    /// <summary>The alignment of the text in the box.</summary>
    public TextAlignment TextAlignment
    {
        get => GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <summary>The text of an item: a binding on it; its <c>ToString()</c> when not set.</summary>
    [AssignBinding]
    [InheritDataTypeFromItems(nameof(ItemsSource))]
    public BindingBase? DisplayMemberBinding { get; set; }

    /// <summary>The items in the order they are stepped through.</summary>
    public IReadOnlyList<object> ShownItems => _shown;

    public event EventHandler<RoutedEventArgs>? SelectedItemChanged
    {
        add => AddHandler(SelectedItemChangedEvent, value);
        remove => RemoveHandler(SelectedItemChangedEvent, value);
    }

    /// <summary>The text of an item.</summary>
    public string TextOf(object? item) => item is null ? ""
        : DisplayMemberBinding is { } binding ? BindingProbe.Evaluate(binding, item)?.ToString() ?? ""
        : item.ToString() ?? "";

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_spinner is not null)
            _spinner.Spin -= OnSpin;
        if (_textBox is not null)
            _textBox.LostFocus -= OnTextLostFocus;
        _spinner = e.NameScope.Find<ButtonSpinner>("PART_Spinner");
        _textBox = e.NameScope.Find<TextBox>("PART_TextBox");
        if (_spinner is not null)
            _spinner.Spin += OnSpin;
        if (_textBox is not null)
            _textBox.LostFocus += OnTextLostFocus;
        Refresh();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty)
        {
            if (_watched is not null)
                _watched.CollectionChanged -= OnSourceChanged;
            _watched = ItemsSource as INotifyCollectionChanged;
            if (_watched is not null)
                _watched.CollectionChanged += OnSourceChanged;
            Refresh();
        }
        else if (change.Property == IsSortedProperty)
            Refresh();
        else if (_updating)
            return;
        else if (change.Property == SelectedIndexProperty)
            Select(SelectedIndex);
        else if (change.Property == SelectedItemProperty)
            Select(IndexOf(SelectedItem));
        else if (change.Property == TextProperty)
        {
            // a text from outside: the item with that text, if any
            var index = FindText(Text, exact: true);
            Select(index, keepText: index < 0);
        }
        else if (change.Property == WrapProperty)
            UpdateSpinDirections();
    }

    private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs e) => Refresh();

    // The shown items from the source; the selection stays on its item.
    private void Refresh()
    {
        var items = (ItemsSource ?? Items).Cast<object>().ToList();
        if (IsSorted)
            items = [.. items.OrderBy(TextOf, StringComparer.CurrentCultureIgnoreCase)];
        var selected = SelectedItem;
        _shown = items;
        var index = selected is null ? (SelectedIndex >= 0 && SelectedIndex < _shown.Count && Text is null ? SelectedIndex : -1) : IndexOf(selected);
        if (index < 0 && selected is null && Text is { } text)
            index = FindText(text, exact: true);
        Select(index, keepText: index < 0);
    }

    private int IndexOf(object? item)
    {
        if (item is null)
            return -1;
        for (var i = 0; i < _shown.Count; i++)
        {
            if (Equals(_shown[i], item))
                return i;
        }
        return -1;
    }

    // The first item (from start) whose text is the text, or starts with it.
    private int FindText(string? text, bool exact, int start = 0)
    {
        if (string.IsNullOrEmpty(text) || _shown.Count == 0)
            return -1;
        for (var n = 0; n < _shown.Count; n++)
        {
            var i = (start + n) % _shown.Count;
            var itemText = TextOf(_shown[i]);
            if (exact ? string.Equals(itemText, text, StringComparison.CurrentCultureIgnoreCase)
                : itemText.StartsWith(text, StringComparison.CurrentCultureIgnoreCase))
                return i;
        }
        return -1;
    }

    // Selects an index (-1: none) and shows its text; keepText keeps a typed text that is no item.
    private void Select(int index, bool keepText = false)
    {
        if (index >= _shown.Count)
            index = _shown.Count - 1;
        var item = index >= 0 ? _shown[index] : null;
        var changed = !Equals(item, SelectedItem) || index != SelectedIndex;
        _updating = true;
        try
        {
            SetCurrentValue(SelectedIndexProperty, index);
            SetCurrentValue(SelectedItemProperty, item);
            if (index >= 0 || !keepText)
                SetCurrentValue(TextProperty, index >= 0 ? TextOf(item) : null);
            if (_textBox is not null && _textBox.Text != Text)
            {
                _textBox.Text = Text;
                _textBox.CaretIndex = _textBox.Text?.Length ?? 0;
            }
        }
        finally
        {
            _updating = false;
        }
        UpdateSpinDirections();
        if (changed)
            RaiseEvent(new RoutedEventArgs(SelectedItemChangedEvent));
    }

    private void UpdateSpinDirections()
    {
        if (_spinner is null)
            return;
        var index = SelectedIndex;
        var directions = ValidSpinDirections.None;
        if (_shown.Count > 0)
        {
            // up: the previous item; down: the next one
            if (Wrap || index != 0)
                directions |= ValidSpinDirections.Increase;
            if (Wrap || index < _shown.Count - 1)
                directions |= ValidSpinDirections.Decrease;
        }
        _spinner.ValidSpinDirection = directions;
    }

    /// <summary>Goes up the list (<paramref name="delta"/> &lt; 0, the previous item) or down it; with no item selected, to the first.</summary>
    public void Step(int delta)
    {
        if (_shown.Count == 0)
            return;
        var index = SelectedIndex;
        int next;
        if (index < 0)
            next = delta > 0 ? 0 : _shown.Count - 1;
        else if (Wrap)
            next = ((index + delta) % _shown.Count + _shown.Count) % _shown.Count;
        else
            next = Math.Clamp(index + delta, 0, _shown.Count - 1);
        Select(next);
        _textBox?.SelectAll();
    }

    private void OnSpin(object? sender, SpinEventArgs e)
    {
        // the up button goes up the list
        Step(e.Direction == SpinDirection.Increase ? -1 : 1);
        e.Handled = true;
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled)
            return;
        switch (e.Key)
        {
            case Key.Up:
                Step(-1);
                break;
            case Key.Down:
                Step(1);
                break;
            case Key.PageUp:
                Step(-Math.Max(1, _shown.Count / 10));
                break;
            case Key.PageDown:
                Step(Math.Max(1, _shown.Count / 10));
                break;
            case Key.Enter when !IsReadOnly:
                Commit();
                _textBox?.SelectAll();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    // Read only: typed letters find the next item that starts with them.
    private void OnPreviewTextInput(object? sender, TextInputEventArgs e)
    {
        if (!IsReadOnly || string.IsNullOrEmpty(e.Text))
            return;
        var now = DateTime.UtcNow;
        _typed = (now - _typedAt).TotalSeconds < 1 ? _typed + e.Text : e.Text;
        _typedAt = now;
        // a repeated single letter steps through the items that start with it
        var start = _typed.Length == 1 ? SelectedIndex + 1 : Math.Max(0, SelectedIndex);
        var index = FindText(_typed, exact: false, Math.Max(0, start));
        if (index < 0 && _typed.Length > 1)
        {
            _typed = e.Text;
            index = FindText(_typed, exact: false, Math.Max(0, SelectedIndex + 1));
        }
        if (index >= 0)
            Select(index);
        e.Handled = true;
    }

    private void OnTextLostFocus(object? sender, RoutedEventArgs e) => Commit();

    /// <summary>Takes the typed text: the item with that text, or the text alone.</summary>
    private void Commit()
    {
        if (IsReadOnly || _textBox is null)
            return;
        var text = _textBox.Text;
        if (text == Text && (SelectedIndex < 0 || TextOf(SelectedItem) == text))
            return;
        var index = FindText(text, exact: true);
        if (index >= 0)
        {
            Select(index);
            return;
        }
        _updating = true;
        try
        {
            SetCurrentValue(TextProperty, string.IsNullOrEmpty(text) ? null : text);
        }
        finally
        {
            _updating = false;
        }
        Select(-1, keepText: true);
    }
}
