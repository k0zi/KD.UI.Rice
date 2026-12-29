using System.Collections;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Metadata;
using Avalonia.VisualTree;

namespace KD.UI.Rice.Controls;

/// <summary>
/// A node of a <see cref="RiceCheckTreeView"/>: <see cref="Header"/>, <see cref="Icon"/>,
/// <see cref="Children"/> and a check (<see cref="IsChecked"/>: <c>true</c>, <c>false</c> or <c>null</c> for "some of
/// the children").
/// </summary>
public class RiceCheckTreeNode : AvaloniaObject
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<RiceCheckTreeNode, object?>(nameof(Header));

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<RiceCheckTreeNode, object?>(nameof(Icon));

    public static readonly StyledProperty<bool?> IsCheckedProperty =
        AvaloniaProperty.Register<RiceCheckTreeNode, bool?>(nameof(IsChecked), false, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<RiceCheckTreeNode, bool>(nameof(IsExpanded), defaultBindingMode: BindingMode.TwoWay);

    public RiceCheckTreeNode()
    {
    }

    public RiceCheckTreeNode(object? header, params RiceCheckTreeNode[] children)
    {
        Header = header;
        Children.AddRange(children);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>An <c>IImage</c>, a <c>MaterialIconKind</c> or a string (e.g. an emoji).</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// The node's check. Set it through <see cref="RiceCheckTreeView.SetItemChecked"/> to check the children and update
    /// the parents too; set directly it changes this node only.
    /// </summary>
    public bool? IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    [Content]
    public AvaloniaList<RiceCheckTreeNode> Children { get; } = [];

    /// <summary>Any data of the app.</summary>
    public object? Tag { get; set; }

    public override string ToString() => Header?.ToString() ?? "";
}

/// <summary>Event data of <see cref="RiceCheckTreeView.ItemCheckChanged"/>.</summary>
public sealed class RiceTreeCheckEventArgs(object item, bool? isChecked, IReadOnlyList<object> changed)
    : RoutedEventArgs(RiceCheckTreeView.ItemCheckChangedEvent)
{
    /// <summary>The item the user (or the code) checked or unchecked.</summary>
    public object Item { get; } = item;

    public bool? IsChecked { get; } = isChecked;

    /// <summary>Every item whose check changed with it: the item, its descendants and its ancestors.</summary>
    public IReadOnlyList<object> ChangedItems { get; } = changed;
}

/// <summary>
/// A tree view with a check box before every node. With
/// <see cref="IsCascading"/> (the default) checking a node checks all below it, and a node whose children are checked in
/// part shows the third state. The items are <see cref="RiceCheckTreeNode"/>s (shown without a template) or data objects
/// with a <c>TreeDataTemplate</c> and a <see cref="ChildrenSelector"/>. Space checks the selected node.
/// </summary>
public class RiceCheckTreeView : TreeView
{
    public static readonly StyledProperty<bool> IsCascadingProperty =
        AvaloniaProperty.Register<RiceCheckTreeView, bool>(nameof(IsCascading), true);

    public static readonly RoutedEvent<RiceTreeCheckEventArgs> ItemCheckChangedEvent =
        RoutedEvent.Register<RiceCheckTreeView, RiceTreeCheckEventArgs>(nameof(ItemCheckChanged), RoutingStrategies.Bubble);

    private readonly Dictionary<object, bool?> _states = new(ReferenceEqualityComparer.Instance);

    public RiceCheckTreeView()
    {
        // RiceCheckTreeNodes need no template of the app.
        DataTemplates.Add(new FuncTreeDataTemplate<RiceCheckTreeNode>((node, _) => new ContentControl
        {
            [!ContentControl.ContentProperty] = node.GetObservable(RiceCheckTreeNode.HeaderProperty).ToBinding(),
        }, node => node.Children));
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>A check goes down to the children and up to the parents (three state). Default true.</summary>
    public bool IsCascading
    {
        get => GetValue(IsCascadingProperty);
        set => SetValue(IsCascadingProperty, value);
    }

    /// <summary>The children of a data item (for the checks of nodes not shown); <see cref="RiceCheckTreeNode"/>s need none.</summary>
    public Func<object, IEnumerable?>? ChildrenSelector { get; set; }

    /// <summary>A check changed: the item and all the ones that changed with it.</summary>
    public event EventHandler<RiceTreeCheckEventArgs>? ItemCheckChanged
    {
        add => AddHandler(ItemCheckChangedEvent, value);
        remove => RemoveHandler(ItemCheckChangedEvent, value);
    }

    protected override Type StyleKeyOverride => typeof(TreeView);

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new RiceCheckTreeViewItem();

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) =>
        NeedsContainer<RiceCheckTreeViewItem>(item, out recycleKey);

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        (container as RiceCheckTreeViewItem)?.Attach(item);
    }

    /// <summary>The children of an item: a node's children, an item control's items or <see cref="ChildrenSelector"/>.</summary>
    public IEnumerable<object> GetChildren(object item) => item switch
    {
        RiceCheckTreeNode node => node.Children,
        ItemsControl control => control.Items.OfType<object>(),
        _ => ChildrenSelector?.Invoke(item)?.OfType<object>() ?? [],
    };

    /// <summary>All items of the tree, depth first.</summary>
    public IEnumerable<object> AllItems() => Items.OfType<object>().SelectMany(Descendants);

    private IEnumerable<object> Descendants(object item) => GetChildren(item).SelectMany(Descendants).Prepend(item);

    public bool? GetItemChecked(object item) => item is RiceCheckTreeNode node ? node.IsChecked : _states.GetValueOrDefault(item, false);

    private void SetState(object item, bool? value, List<object> changed)
    {
        if (GetItemChecked(item) == value)
            return;
        if (item is RiceCheckTreeNode node)
            node.IsChecked = value;
        else
            _states[item] = value;
        changed.Add(item);
    }

    /// <summary>
    /// Checks or unchecks an item; with <see cref="IsCascading"/> its descendants too, and its ancestors become checked,
    /// unchecked or in between.
    /// </summary>
    public void SetItemChecked(object item, bool isChecked)
    {
        ArgumentNullException.ThrowIfNull(item);
        var changed = new List<object>();
        SetState(item, isChecked, changed);
        if (IsCascading)
        {
            foreach (var descendant in Descendants(item).Skip(1))
                SetState(descendant, isChecked, changed);
            foreach (var ancestor in Ancestors(item))
            {
                var states = GetChildren(ancestor).Select(GetItemChecked).Distinct().ToList();
                SetState(ancestor, states.Count == 1 ? states[0] : null, changed);
            }
        }
        if (changed.Count == 0)
            return;
        UpdateContainers();
        RaiseEvent(new RiceTreeCheckEventArgs(item, GetItemChecked(item), changed));
    }

    // The parents of an item, nearest first.
    private List<object> Ancestors(object item)
    {
        var path = new List<object>();
        foreach (var root in Items.OfType<object>())
        {
            if (FindPath(root, item, path))
                break;
        }
        path.Reverse();
        return path.Skip(1).ToList();
    }

    private bool FindPath(object current, object target, List<object> path)
    {
        path.Add(current);
        if (ReferenceEquals(current, target))
            return true;
        foreach (var child in GetChildren(current))
        {
            if (FindPath(child, target, path))
                return true;
        }
        path.RemoveAt(path.Count - 1);
        return false;
    }

    /// <summary>The checked items, depth first; with <paramref name="leavesOnly"/> only the ones without children.</summary>
    public IReadOnlyList<object> GetCheckedItems(bool leavesOnly = false) =>
        [.. AllItems().Where(i => GetItemChecked(i) == true && (!leavesOnly || !GetChildren(i).Any()))];

    /// <summary>Checks or unchecks every item.</summary>
    public void SetAllChecked(bool isChecked)
    {
        var changed = new List<object>();
        foreach (var item in AllItems().ToList())
            SetState(item, isChecked, changed);
        UpdateContainers();
        if (changed.Count > 0)
            RaiseEvent(new RiceTreeCheckEventArgs(changed[0], isChecked, changed));
    }

    internal void UpdateContainers()
    {
        foreach (var container in this.GetLogicalDescendants().OfType<RiceCheckTreeViewItem>())
            container.UpdateCheck();
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Space || e.Source is TextBox || SelectedItem is not { } item)
            return;
        SetItemChecked(item, GetItemChecked(item) != true);
        e.Handled = true;
    }
}

/// <summary>A node of a <see cref="RiceCheckTreeView"/>: the expander, a check box, the icon and the header.</summary>
[TemplatePart("PART_Check", typeof(CheckBox))]
[PseudoClasses(":has-children")]
public class RiceCheckTreeViewItem : TreeViewItem
{
    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<RiceCheckTreeViewItem, object?>(nameof(Icon));

    private CheckBox? _check;
    private IDisposable? _expandedLink;

    /// <summary>An <c>IImage</c>, a <c>MaterialIconKind</c> or a string; a <see cref="RiceCheckTreeNode"/>'s own when not set.</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    internal RiceCheckTreeView? Owner => this.FindLogicalAncestorOfType<RiceCheckTreeView>();

    /// <summary>The item this container shows: the data item, or itself when made in XAML.</summary>
    internal object DataItem => ItemsControl.ItemsControlFromItemContainer(this)?.ItemFromContainer(this) ?? this;

    protected override Type StyleKeyOverride => typeof(RiceCheckTreeViewItem);

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new RiceCheckTreeViewItem();

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) =>
        NeedsContainer<RiceCheckTreeViewItem>(item, out recycleKey);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_check is not null)
            _check.Click -= OnCheckClick;
        _check = e.NameScope.Find<CheckBox>("PART_Check");
        if (_check is not null)
            _check.Click += OnCheckClick;
        UpdateCheck();
    }

    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        UpdateCheck();
    }

    // A RiceCheckTreeNode's icon and expansion go to its container.
    internal void Attach(object? item)
    {
        _expandedLink?.Dispose();
        _expandedLink = null;
        if (item is not RiceCheckTreeNode node)
            return;
        if (!IsSet(IconProperty))
            SetCurrentValue(IconProperty, node.Icon);
        _expandedLink = Bind(IsExpandedProperty, node.GetObservable(RiceCheckTreeNode.IsExpandedProperty), BindingPriority.Style);
        UpdateCheck();
    }

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        (container as RiceCheckTreeViewItem)?.Attach(item);
    }

    protected override void OnDetachedFromLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromLogicalTree(e);
        _expandedLink?.Dispose();
        _expandedLink = null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemCountProperty)
            PseudoClasses.Set(":has-children", ItemCount > 0);
        if (change.Property == IsExpandedProperty && DataItem is RiceCheckTreeNode node && node.IsExpanded != IsExpanded)
            node.IsExpanded = IsExpanded;
    }

    internal void UpdateCheck()
    {
        if (_check is not null && Owner is { } owner)
            _check.IsChecked = owner.GetItemChecked(DataItem);
    }

    private void OnCheckClick(object? sender, RoutedEventArgs e)
    {
        if (Owner is { } owner)
            owner.SetItemChecked(DataItem, owner.GetItemChecked(DataItem) != true);
        // The tree decides: the box shows its state, not its own toggle.
        UpdateCheck();
    }
}
