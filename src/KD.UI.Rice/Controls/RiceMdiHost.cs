using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Metadata;
using Avalonia.VisualTree;

namespace KD.UI.Rice.Controls;

/// <summary>The state of a <see cref="RiceMdiWindow"/>.</summary>
public enum RiceMdiWindowState
{
    Normal,
    /// <summary>Only the title bar, in a row at the bottom of the host.</summary>
    Minimized,
    /// <summary>Fills the host.</summary>
    Maximized,
}

/// <summary>Event data of a <see cref="RiceMdiWindow"/>'s event that tells the window.</summary>
public sealed class RiceMdiWindowEventArgs(RoutedEvent routedEvent, RiceMdiWindow window) : RoutedEventArgs(routedEvent)
{
    public RiceMdiWindow Window { get; } = window;
}

/// <summary>Event data of <see cref="RiceMdiWindow.Closing"/>: set <see cref="Cancel"/> to keep the window open.</summary>
public sealed class RiceMdiWindowClosingEventArgs(RiceMdiWindow window) : RoutedEventArgs(RiceMdiWindow.ClosingEvent)
{
    public RiceMdiWindow Window { get; } = window;

    public bool Cancel { get; set; }
}

/// <summary>
/// A host of child windows inside a window (MDI): <see cref="RiceMdiWindow"/>s are
/// moved by their title bars, resized by their edges, minimized to the bottom of the host, maximized to fill it and
/// closed. <see cref="Cascade"/>, <see cref="TileHorizontally"/>, <see cref="TileVertically"/> and
/// <see cref="ArrangeIcons"/> arrange them, <see cref="AttachWindowMenu"/> fills a "Window" menu (with the list of the
/// windows). Ctrl+F6 / Ctrl+Tab activates the next window, Ctrl+Shift+F6 the previous one, Ctrl+F4 closes the active
/// one. Add <see cref="RiceMdiWindow"/>s to <c>Items</c>, or bind <c>ItemsSource</c> to view models with an
/// <c>ItemTemplate</c> and <see cref="TitleBinding"/>.
/// </summary>
public class RiceMdiHost : ItemsControl
{
    public static readonly DirectProperty<RiceMdiHost, RiceMdiWindow?> ActiveWindowProperty =
        AvaloniaProperty.RegisterDirect<RiceMdiHost, RiceMdiWindow?>(nameof(ActiveWindow), o => o.ActiveWindow, (o, v) => o.Activate(v));

    /// <summary>How far each window of <see cref="Cascade"/> (and each new window) is from the previous one. Default 28.</summary>
    public static readonly StyledProperty<double> CascadeOffsetProperty =
        AvaloniaProperty.Register<RiceMdiHost, double>(nameof(CascadeOffset), 28);

    /// <summary>The width of a minimized window. Default 200.</summary>
    public static readonly StyledProperty<double> MinimizedWidthProperty =
        AvaloniaProperty.Register<RiceMdiHost, double>(nameof(MinimizedWidth), 200);

    public static readonly RoutedEvent<RiceMdiWindowEventArgs> WindowClosedEvent =
        RoutedEvent.Register<RiceMdiHost, RiceMdiWindowEventArgs>(nameof(WindowClosed), RoutingStrategies.Bubble);

    private RiceMdiWindow? _activeWindow;
    private int _zOrder;
    private int _placed;
    private int _minimizedOrder;

    static RiceMdiHost()
    {
        ItemsPanelProperty.OverrideDefaultValue<RiceMdiHost>(new FuncTemplate<Panel?>(() => new RiceMdiPanel()));
        FocusableProperty.OverrideDefaultValue<RiceMdiHost>(true);
    }

    public RiceMdiHost()
    {
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>The window in front, that has the focus.</summary>
    public RiceMdiWindow? ActiveWindow
    {
        get => _activeWindow;
        set => Activate(value);
    }

    /// <inheritdoc cref="CascadeOffsetProperty"/>
    public double CascadeOffset
    {
        get => GetValue(CascadeOffsetProperty);
        set => SetValue(CascadeOffsetProperty, value);
    }

    /// <inheritdoc cref="MinimizedWidthProperty"/>
    public double MinimizedWidth
    {
        get => GetValue(MinimizedWidthProperty);
        set => SetValue(MinimizedWidthProperty, value);
    }

    /// <summary>The title of the window of a data item (with <c>ItemsSource</c>): a binding on the item.</summary>
    [AssignBinding]
    [InheritDataTypeFromItems(nameof(ItemsSource))]
    public BindingBase? TitleBinding { get; set; }

    /// <summary>The windows, in the order of the items.</summary>
    public IReadOnlyList<RiceMdiWindow> Windows =>
        [.. Enumerable.Range(0, ItemCount).Select(ContainerFromIndex).OfType<RiceMdiWindow>()];

    /// <summary>The windows from the back to the front.</summary>
    public IReadOnlyList<RiceMdiWindow> WindowsInZOrder => [.. Windows.OrderBy(w => w.ZIndex)];

    /// <summary>A window was closed: its item is taken from the items.</summary>
    public event EventHandler<RiceMdiWindowEventArgs>? WindowClosed
    {
        add => AddHandler(WindowClosedEvent, value);
        remove => RemoveHandler(WindowClosedEvent, value);
    }

    protected override Type StyleKeyOverride => typeof(RiceMdiHost);

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new RiceMdiWindow();

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) =>
        NeedsContainer<RiceMdiWindow>(item, out recycleKey);

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        if (container is RiceMdiWindow window && !ReferenceEquals(window, item) && TitleBinding is { } binding)
            window.Bind(RiceMdiWindow.TitleProperty, binding);
    }

    protected override void ContainerForItemPreparedOverride(Control container, object? item, int index)
    {
        base.ContainerForItemPreparedOverride(container, item, index);
        if (container is not RiceMdiWindow window)
            return;
        if (double.IsNaN(window.Left) || double.IsNaN(window.Top))
        {
            // a new window: the next cascade place
            var step = CascadeOffset * (_placed++ % 8);
            window.Left = double.IsNaN(window.Left) ? step : window.Left;
            window.Top = double.IsNaN(window.Top) ? step : window.Top;
        }
        Activate(window);
    }

    protected override void ClearContainerForItemOverride(Control container)
    {
        base.ClearContainerForItemOverride(container);
        if (ReferenceEquals(container, _activeWindow))
        {
            // taken out of the items: the window behind it goes on
            ((RiceMdiWindow)container).IsActive = false;
            _activeWindow = null;
            Activate(WindowsInZOrder.LastOrDefault(w => !ReferenceEquals(w, container) && w.WindowState != RiceMdiWindowState.Minimized)
                ?? WindowsInZOrder.LastOrDefault(w => !ReferenceEquals(w, container)));
        }
    }

    /// <summary>Brings a window to the front and gives it the focus. A maximized active window hands its state over.</summary>
    public void Activate(RiceMdiWindow? window)
    {
        if (window is not null && ItemsControlFromItemContainer(window) != this)
            return;
        var old = _activeWindow;
        if (window is not null)
        {
            window.ZIndex = ++_zOrder;
            if (old is { WindowState: RiceMdiWindowState.Maximized } && !ReferenceEquals(old, window) && window.WindowState == RiceMdiWindowState.Normal)
            {
                // the maximized state goes to the new active window
                old.WindowState = RiceMdiWindowState.Normal;
                window.WindowState = RiceMdiWindowState.Maximized;
            }
        }
        if (ReferenceEquals(old, window))
        {
            FocusInto(window);
            return;
        }
        if (old is not null)
            old.IsActive = false;
        _activeWindow = window;
        if (window is not null)
            window.IsActive = true;
        RaisePropertyChanged(ActiveWindowProperty, old, window);
        FocusInto(window);
    }

    private static void FocusInto(RiceMdiWindow? window)
    {
        if (window is null || window.IsKeyboardFocusWithin || !window.IsAttachedToVisualTree())
            return;
        var first = window.GetVisualDescendants().OfType<InputElement>()
            .FirstOrDefault(c => c.Focusable && c.IsEffectivelyVisible && c.IsEffectivelyEnabled && c is not Button && c.FindAncestorOfType<RiceMdiWindow>() == window
                && c.GetVisualAncestors().OfType<Control>().All(a => a.Name != "PART_TitleBar"));
        if (first is not null)
            first.Focus();
        else
            window.Focus();
    }

    /// <summary>Activates the next window (by the order they were last active), or the previous one.</summary>
    public void ActivateNext(bool previous = false)
    {
        var windows = WindowsInZOrder;
        if (windows.Count < 2)
            return;
        // front to back: the next is the one behind the front, the previous is the one at the back
        if (previous)
            Activate(windows[0]);
        else
        {
            var front = windows[^1];
            // the front goes to the back
            front.ZIndex = windows[0].ZIndex - 1;
            Activate(windows[^2]);
        }
    }

    /// <summary>Closes a window (its <see cref="RiceMdiWindow.Closing"/> may cancel); true when it was closed.</summary>
    public bool CloseWindow(RiceMdiWindow window)
    {
        if (ItemsControlFromItemContainer(window) != this)
            return false;
        var closing = new RiceMdiWindowClosingEventArgs(window);
        window.RaiseEvent(closing);
        if (closing.Cancel)
            return false;
        var item = ItemFromContainer(window) ?? window;
        // the window behind it goes on
        var next = WindowsInZOrder.LastOrDefault(w => !ReferenceEquals(w, window) && w.WindowState != RiceMdiWindowState.Minimized)
            ?? WindowsInZOrder.LastOrDefault(w => !ReferenceEquals(w, window));
        var wasActive = ReferenceEquals(window, _activeWindow);
        if (ItemsSource is IList list && !list.IsReadOnly && !list.IsFixedSize)
            list.Remove(item);
        else if (ItemsSource is null)
            Items.Remove(item);
        else
            return false;
        window.IsActive = false;
        if (wasActive)
        {
            _activeWindow = null;
            Activate(next);
            if (next is null)
                RaisePropertyChanged(ActiveWindowProperty, window, null);
        }
        window.RaiseEvent(new RiceMdiWindowEventArgs(RiceMdiWindow.ClosedEvent, window));
        RaiseEvent(new RiceMdiWindowEventArgs(WindowClosedEvent, window));
        return true;
    }

    /// <summary>Closes every window (each may cancel).</summary>
    public void CloseAll()
    {
        foreach (var window in WindowsInZOrder.Reverse())
            CloseWindow(window);
    }

    /// <summary>Minimizes every window.</summary>
    public void MinimizeAll()
    {
        foreach (var window in WindowsInZOrder)
            window.WindowState = RiceMdiWindowState.Minimized;
    }

    private Size HostSize => ItemsPanelRoot?.Bounds.Size ?? Bounds.Size;

    // The windows to arrange: not minimized, from the back to the front, restored.
    private List<RiceMdiWindow> Arrangeable()
    {
        var windows = WindowsInZOrder.Where(w => w.WindowState != RiceMdiWindowState.Minimized).ToList();
        foreach (var window in windows)
            window.WindowState = RiceMdiWindowState.Normal;
        return windows;
    }

    /// <summary>Puts the windows one behind the other, each a step lower and to the right, the active one in front.</summary>
    public void Cascade()
    {
        var windows = Arrangeable();
        if (windows.Count == 0)
            return;
        var host = HostSize;
        var offset = CascadeOffset;
        var width = Math.Max(240, host.Width * 0.6);
        var height = Math.Max(160, host.Height * 0.6);
        var fit = Math.Max(1, (int)Math.Min((host.Width - width) / offset, (host.Height - height) / offset) + 1);
        for (var i = 0; i < windows.Count; i++)
        {
            var step = offset * (i % fit);
            windows[i].Left = step;
            windows[i].Top = step;
            windows[i].Size = new Size(width, height);
        }
        _placed = windows.Count;
    }

    /// <summary>Puts the windows one above the other, each as wide as the host (a grid from four windows).</summary>
    public void TileHorizontally() => Tile(rowsFirst: true);

    /// <summary>Puts the windows side by side, each as tall as the host (a grid from four windows).</summary>
    public void TileVertically() => Tile(rowsFirst: false);

    private void Tile(bool rowsFirst)
    {
        // the active window first, top left
        var windows = Arrangeable();
        windows.Reverse();
        if (windows.Count == 0)
            return;
        var host = HostSize;
        var bottom = host.Height - MinimizedRowsHeight();
        int columns, rows;
        if (windows.Count <= 3)
            (columns, rows) = rowsFirst ? (1, windows.Count) : (windows.Count, 1);
        else
        {
            columns = (int)Math.Ceiling(Math.Sqrt(windows.Count));
            rows = (int)Math.Ceiling(windows.Count / (double)columns);
            if (rowsFirst)
                (columns, rows) = (rows, columns);
        }
        var width = host.Width / columns;
        var height = Math.Max(0, bottom) / rows;
        for (var i = 0; i < windows.Count; i++)
        {
            int column, row;
            if (rowsFirst)
                (column, row) = (i / rows, i % rows);
            else
                (column, row) = (i % columns, i / columns);
            // the last row (or column) fills what is left
            var count = rowsFirst ? Math.Min(rows, windows.Count - column * rows) : Math.Min(columns, windows.Count - row * columns);
            var w = rowsFirst ? width : host.Width / count;
            var h = rowsFirst ? Math.Max(0, bottom) / count : height;
            windows[i].Left = rowsFirst ? column * width : column * w;
            windows[i].Top = rowsFirst ? row * h : row * height;
            windows[i].Size = new Size(w, h);
        }
    }

    private double MinimizedRowsHeight() =>
        ItemsPanelRoot is RiceMdiPanel panel ? panel.MinimizedHeight : 0;

    /// <summary>Lines the minimized windows up at the bottom, in the order of the items.</summary>
    public void ArrangeIcons()
    {
        foreach (var window in Windows.Where(w => w.WindowState == RiceMdiWindowState.Minimized))
            window.MinimizedOrder = ++_minimizedOrder;
        ItemsPanelRoot?.InvalidateArrange();
    }

    internal int NextMinimizedOrder() => ++_minimizedOrder;

    /// <summary>
    /// The items of a "Window" menu: Cascade, Tile horizontally / vertically, Arrange icons, Close all, then the windows
    /// (the active one checked).
    /// </summary>
    public IReadOnlyList<Control> BuildWindowMenu()
    {
        var items = new List<Control>
        {
            MenuItem(RiceStrings.MdiCascade, Cascade, Windows.Count > 0),
            MenuItem(RiceStrings.MdiTileHorizontally, TileHorizontally, Windows.Count > 0),
            MenuItem(RiceStrings.MdiTileVertically, TileVertically, Windows.Count > 0),
            MenuItem(RiceStrings.MdiArrangeIcons, ArrangeIcons, Windows.Any(w => w.WindowState == RiceMdiWindowState.Minimized)),
            MenuItem(RiceStrings.MdiCloseAll, CloseAll, Windows.Count > 0),
        };
        var windows = Windows;
        if (windows.Count > 0)
            items.Add(new Separator());
        for (var i = 0; i < windows.Count; i++)
        {
            var window = windows[i];
            var item = MenuItem($"{(i < 9 ? $"_{i + 1} " : "")}{window.Title}", () =>
            {
                if (window.WindowState == RiceMdiWindowState.Minimized)
                    window.WindowState = RiceMdiWindowState.Normal;
                Activate(window);
            }, true);
            item.ToggleType = MenuItemToggleType.Radio;
            item.IsChecked = ReferenceEquals(window, _activeWindow);
            items.Add(item);
        }
        return items;
    }

    private static MenuItem MenuItem(string header, Action action, bool enabled)
    {
        var item = new MenuItem { Header = header, IsEnabled = enabled };
        item.Click += (_, _) => action();
        return item;
    }

    /// <summary>Fills a menu with <see cref="BuildWindowMenu"/> each time it opens.</summary>
    public void AttachWindowMenu(MenuItem menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        void Fill()
        {
            menu.Items.Clear();
            foreach (var item in BuildWindowMenu())
                menu.Items.Add(item);
        }
        Fill();
        menu.SubmenuOpened += (_, e) =>
        {
            if (ReferenceEquals(e.Source, menu))
                Fill();
        };
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || !e.KeyModifiers.HasFlag(KeyModifiers.Control))
            return;
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        switch (e.Key)
        {
            case Key.F6:
            case Key.Tab:
                ActivateNext(shift);
                break;
            case Key.F4 when _activeWindow is { CanClose: true } active:
                CloseWindow(active);
                break;
            default:
                return;
        }
        e.Handled = true;
    }
}

/// <summary>
/// A child window of a <see cref="RiceMdiHost"/>: a title bar with an icon, the title and the minimize, maximize and
/// close buttons, and the content. Drag the title bar to move it, an edge or a corner to resize it; a double click on
/// the title bar maximizes or restores it.
/// </summary>
[TemplatePart("PART_TitleBar", typeof(Control))]
[TemplatePart("PART_MinimizeButton", typeof(Button))]
[TemplatePart("PART_MaximizeButton", typeof(Button))]
[TemplatePart("PART_CloseButton", typeof(Button))]
[PseudoClasses(":active", ":minimized", ":maximized")]
public class RiceMdiWindow : ContentControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<RiceMdiWindow, string?>(nameof(Title));

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<RiceMdiWindow, object?>(nameof(Icon));

    /// <summary>The left edge in the host (normal state); NaN places a new window by the cascade.</summary>
    public static readonly StyledProperty<double> LeftProperty =
        AvaloniaProperty.Register<RiceMdiWindow, double>(nameof(Left), double.NaN, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>The top edge in the host (normal state); NaN places a new window by the cascade.</summary>
    public static readonly StyledProperty<double> TopProperty =
        AvaloniaProperty.Register<RiceMdiWindow, double>(nameof(Top), double.NaN, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>The size in the normal state. Default 420 × 300.</summary>
    public static readonly StyledProperty<Size> SizeProperty =
        AvaloniaProperty.Register<RiceMdiWindow, Size>(nameof(Size), new Size(420, 300), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>The smallest size the user can resize to. Default 160 × 90.</summary>
    public static readonly StyledProperty<Size> MinSizeProperty =
        AvaloniaProperty.Register<RiceMdiWindow, Size>(nameof(MinSize), new Size(160, 90));

    public static readonly StyledProperty<RiceMdiWindowState> WindowStateProperty =
        AvaloniaProperty.Register<RiceMdiWindow, RiceMdiWindowState>(nameof(WindowState), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> CanResizeProperty =
        AvaloniaProperty.Register<RiceMdiWindow, bool>(nameof(CanResize), true);

    public static readonly StyledProperty<bool> CanMinimizeProperty =
        AvaloniaProperty.Register<RiceMdiWindow, bool>(nameof(CanMinimize), true);

    public static readonly StyledProperty<bool> CanMaximizeProperty =
        AvaloniaProperty.Register<RiceMdiWindow, bool>(nameof(CanMaximize), true);

    public static readonly StyledProperty<bool> CanCloseProperty =
        AvaloniaProperty.Register<RiceMdiWindow, bool>(nameof(CanClose), true);

    public static readonly DirectProperty<RiceMdiWindow, bool> IsActiveProperty =
        AvaloniaProperty.RegisterDirect<RiceMdiWindow, bool>(nameof(IsActive), o => o.IsActive);

    public static readonly RoutedEvent<RiceMdiWindowClosingEventArgs> ClosingEvent =
        RoutedEvent.Register<RiceMdiWindow, RiceMdiWindowClosingEventArgs>(nameof(Closing), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<RiceMdiWindowEventArgs> ClosedEvent =
        RoutedEvent.Register<RiceMdiWindow, RiceMdiWindowEventArgs>(nameof(Closed), RoutingStrategies.Direct);

    /// <summary>How far from an edge the pointer resizes.</summary>
    internal const double ResizeBorder = 6;

    private bool _isActive;
    private Control? _titleBar;
    private Button? _minimizeButton;
    private Button? _maximizeButton;
    private Button? _closeButton;
    private (bool Left, bool Top, bool Right, bool Bottom)? _drag; // null: none; all false: move
    private Point _dragStart;
    private Rect _dragFrom;

    static RiceMdiWindow()
    {
        FocusableProperty.OverrideDefaultValue<RiceMdiWindow>(true);
    }

    public RiceMdiWindow()
    {
        AddHandler(PointerPressedEvent, OnPreviewPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>An <c>IImage</c>, a <c>MaterialIconKind</c> or a string (e.g. an emoji).</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <inheritdoc cref="LeftProperty"/>
    public double Left
    {
        get => GetValue(LeftProperty);
        set => SetValue(LeftProperty, value);
    }

    /// <inheritdoc cref="TopProperty"/>
    public double Top
    {
        get => GetValue(TopProperty);
        set => SetValue(TopProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public Size Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="MinSizeProperty"/>
    public Size MinSize
    {
        get => GetValue(MinSizeProperty);
        set => SetValue(MinSizeProperty, value);
    }

    public RiceMdiWindowState WindowState
    {
        get => GetValue(WindowStateProperty);
        set => SetValue(WindowStateProperty, value);
    }

    public bool CanResize
    {
        get => GetValue(CanResizeProperty);
        set => SetValue(CanResizeProperty, value);
    }

    public bool CanMinimize
    {
        get => GetValue(CanMinimizeProperty);
        set => SetValue(CanMinimizeProperty, value);
    }

    public bool CanMaximize
    {
        get => GetValue(CanMaximizeProperty);
        set => SetValue(CanMaximizeProperty, value);
    }

    public bool CanClose
    {
        get => GetValue(CanCloseProperty);
        set => SetValue(CanCloseProperty, value);
    }

    /// <summary>The window is the host's active one.</summary>
    public bool IsActive
    {
        get => _isActive;
        internal set
        {
            if (SetAndRaise(IsActiveProperty, ref _isActive, value))
                PseudoClasses.Set(":active", value);
        }
    }

    /// <summary>The order among the minimized windows at the bottom of the host.</summary>
    internal int MinimizedOrder { get; set; }

    /// <summary>The window is about to close: <see cref="RiceMdiWindowClosingEventArgs.Cancel"/> keeps it.</summary>
    public event EventHandler<RiceMdiWindowClosingEventArgs>? Closing
    {
        add => AddHandler(ClosingEvent, value);
        remove => RemoveHandler(ClosingEvent, value);
    }

    /// <summary>The window was closed.</summary>
    public event EventHandler<RiceMdiWindowEventArgs>? Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    /// <summary>The host of the window.</summary>
    public RiceMdiHost? Host => ItemsControl.ItemsControlFromItemContainer(this) as RiceMdiHost;

    /// <summary>Closes the window (<see cref="Closing"/> may cancel); true when it was closed.</summary>
    public bool Close() => Host?.CloseWindow(this) ?? false;

    /// <summary>Activates the window in its host.</summary>
    public void Activate() => Host?.Activate(this);

    protected override Type StyleKeyOverride => typeof(RiceMdiWindow);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_titleBar is not null)
            _titleBar.DoubleTapped -= OnTitleDoubleTapped;
        if (_minimizeButton is not null)
            _minimizeButton.Click -= OnMinimizeClick;
        if (_maximizeButton is not null)
            _maximizeButton.Click -= OnMaximizeClick;
        if (_closeButton is not null)
            _closeButton.Click -= OnCloseClick;
        _titleBar = e.NameScope.Find<Control>("PART_TitleBar");
        _minimizeButton = e.NameScope.Find<Button>("PART_MinimizeButton");
        _maximizeButton = e.NameScope.Find<Button>("PART_MaximizeButton");
        _closeButton = e.NameScope.Find<Button>("PART_CloseButton");
        if (_titleBar is not null)
            _titleBar.DoubleTapped += OnTitleDoubleTapped;
        if (_minimizeButton is not null)
            _minimizeButton.Click += OnMinimizeClick;
        if (_maximizeButton is not null)
            _maximizeButton.Click += OnMaximizeClick;
        if (_closeButton is not null)
            _closeButton.Click += OnCloseClick;
        UpdateButtons();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty)
        {
            PseudoClasses.Set(":minimized", WindowState == RiceMdiWindowState.Minimized);
            PseudoClasses.Set(":maximized", WindowState == RiceMdiWindowState.Maximized);
            if (WindowState == RiceMdiWindowState.Minimized)
                MinimizedOrder = Host?.NextMinimizedOrder() ?? MinimizedOrder;
            UpdateButtons();
        }
    }

    private void UpdateButtons()
    {
        if (_minimizeButton is not null)
            ToolTip.SetTip(_minimizeButton, WindowState == RiceMdiWindowState.Minimized ? RiceStrings.MdiRestore : RiceStrings.MdiMinimize);
        if (_maximizeButton is not null)
            ToolTip.SetTip(_maximizeButton, WindowState == RiceMdiWindowState.Maximized ? RiceStrings.MdiRestore : RiceStrings.MdiMaximize);
        if (_closeButton is not null)
            ToolTip.SetTip(_closeButton, RiceStrings.MdiClose);
    }

    private void OnMinimizeClick(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState == RiceMdiWindowState.Minimized ? RiceMdiWindowState.Normal : RiceMdiWindowState.Minimized;
        e.Handled = true;
    }

    private void OnMaximizeClick(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState == RiceMdiWindowState.Maximized ? RiceMdiWindowState.Normal : RiceMdiWindowState.Maximized;
        Activate();
        e.Handled = true;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        Close();
        e.Handled = true;
    }

    private void OnTitleDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Visual source && source.FindAncestorOfType<Button>(includeSelf: true) is not null)
            return;
        if (WindowState != RiceMdiWindowState.Normal)
            WindowState = RiceMdiWindowState.Normal;
        else if (CanMaximize)
            WindowState = RiceMdiWindowState.Maximized;
        e.Handled = true;
    }

    // The edges under the pointer (normal state, resizable).
    private (bool Left, bool Top, bool Right, bool Bottom) EdgesAt(Point point)
    {
        if (!CanResize || WindowState != RiceMdiWindowState.Normal)
            return default;
        var size = Bounds.Size;
        return (point.X < ResizeBorder, point.Y < ResizeBorder, point.X > size.Width - ResizeBorder, point.Y > size.Height - ResizeBorder);
    }

    private static Cursor? CursorFor((bool Left, bool Top, bool Right, bool Bottom) edges) => edges switch
    {
        (true, true, _, _) or (_, _, true, true) => new Cursor(StandardCursorType.TopLeftCorner),
        (_, true, true, _) => new Cursor(StandardCursorType.TopRightCorner),
        (true, _, _, true) => new Cursor(StandardCursorType.BottomLeftCorner),
        (true, _, _, _) or (_, _, true, _) => new Cursor(StandardCursorType.SizeWestEast),
        (_, true, _, _) or (_, _, _, true) => new Cursor(StandardCursorType.SizeNorthSouth),
        _ => null,
    };

    private void OnPreviewPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        Activate();
        var point = e.GetCurrentPoint(this);
        if (!point.Properties.IsLeftButtonPressed || this.GetVisualParent() is not Visual parent)
            return;
        var edges = EdgesAt(point.Position);
        var onTitle = e.Source is Visual source && _titleBar is not null && source.FindAncestorOfType<Button>(includeSelf: true) is null
            && (ReferenceEquals(source, _titleBar) || source.GetVisualAncestors().Contains(_titleBar));
        if (edges == default && !(onTitle && WindowState != RiceMdiWindowState.Maximized && e.ClickCount == 1))
            return;
        _drag = edges;
        _dragStart = e.GetPosition(parent);
        _dragFrom = new Rect(Bounds.X, Bounds.Y, Bounds.Width, Bounds.Height);
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_drag is not { } drag)
        {
            Cursor = CursorFor(EdgesAt(e.GetPosition(this)));
            return;
        }
        if (this.GetVisualParent() is not Visual parent)
            return;
        var host = parent.Bounds.Size;
        var point = e.GetPosition(parent);
        var dx = point.X - _dragStart.X;
        var dy = point.Y - _dragStart.Y;
        if (drag == default)
        {
            if (WindowState == RiceMdiWindowState.Minimized)
                WindowState = RiceMdiWindowState.Normal;
            // keep a part of the title bar in the host
            Left = Math.Clamp(_dragFrom.X + dx, 48 - _dragFrom.Width, Math.Max(0, host.Width - 48));
            Top = Math.Clamp(_dragFrom.Y + dy, 0, Math.Max(0, host.Height - 24));
        }
        else
        {
            var min = MinSize;
            double left = _dragFrom.X, top = _dragFrom.Y, right = _dragFrom.Right, bottom = _dragFrom.Bottom;
            if (drag.Left)
                left = Math.Min(_dragFrom.X + dx, right - min.Width);
            if (drag.Right)
                right = Math.Max(_dragFrom.Right + dx, left + min.Width);
            if (drag.Top)
                top = Math.Clamp(_dragFrom.Y + dy, 0, bottom - min.Height);
            if (drag.Bottom)
                bottom = Math.Max(_dragFrom.Bottom + dy, top + min.Height);
            Left = left;
            Top = top;
            Size = new Size(right - left, bottom - top);
        }
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_drag is null)
            return;
        _drag = null;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _drag = null;
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        if (!IsActive)
            Activate();
    }
}

/// <summary>
/// Lays out the windows of a <see cref="RiceMdiHost"/>: a normal window at its <see cref="RiceMdiWindow.Left"/> /
/// <see cref="RiceMdiWindow.Top"/> and <see cref="RiceMdiWindow.Size"/>, a maximized one over the whole host, minimized
/// ones in rows at the bottom.
/// </summary>
public class RiceMdiPanel : Panel
{
    /// <summary>The height of a minimized window (its title bar).</summary>
    public const double MinimizedTitleHeight = 32;

    /// <summary>The height of the rows of minimized windows.</summary>
    internal double MinimizedHeight { get; private set; }

    static RiceMdiPanel()
    {
        AffectsParentMeasure<RiceMdiPanel>(RiceMdiWindow.SizeProperty, RiceMdiWindow.WindowStateProperty, RiceMdiWindow.MinSizeProperty);
        AffectsParentArrange<RiceMdiPanel>(RiceMdiWindow.LeftProperty, RiceMdiWindow.TopProperty, RiceMdiWindow.SizeProperty,
            RiceMdiWindow.WindowStateProperty);
    }

    private RiceMdiHost? Host => this.FindAncestorOfType<RiceMdiHost>();

    private double MinimizedWidth => Host?.MinimizedWidth ?? 200;

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        var height = double.IsFinite(availableSize.Height) ? availableSize.Height : 0;
        foreach (var child in Children)
        {
            if (child is not RiceMdiWindow window)
            {
                child.Measure(availableSize);
                continue;
            }
            var size = SizeOf(window, availableSize);
            window.Measure(size);
            if (window.WindowState == RiceMdiWindowState.Normal)
            {
                width = Math.Max(width, Left(window) + size.Width);
                height = Math.Max(height, Top(window) + size.Height);
            }
        }
        return new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : width, double.IsFinite(availableSize.Height) ? availableSize.Height : height);
    }

    private Size SizeOf(RiceMdiWindow window, Size host) => window.WindowState switch
    {
        RiceMdiWindowState.Maximized => host,
        RiceMdiWindowState.Minimized => new Size(MinimizedWidth, MinimizedTitleHeight),
        _ => new Size(Math.Max(window.MinSize.Width, window.Size.Width), Math.Max(window.MinSize.Height, window.Size.Height)),
    };

    private static double Left(RiceMdiWindow window) => double.IsFinite(window.Left) ? window.Left : 0;

    private static double Top(RiceMdiWindow window) => double.IsFinite(window.Top) ? window.Top : 0;

    protected override Size ArrangeOverride(Size finalSize)
    {
        var minimized = Children.OfType<RiceMdiWindow>().Where(w => w.WindowState == RiceMdiWindowState.Minimized)
            .OrderBy(w => w.MinimizedOrder).ToList();
        var perRow = Math.Max(1, (int)(finalSize.Width / MinimizedWidth));
        var rows = (minimized.Count + perRow - 1) / perRow;
        MinimizedHeight = rows * MinimizedTitleHeight;
        foreach (var child in Children)
        {
            if (child is not RiceMdiWindow window)
            {
                child.Arrange(new Rect(finalSize));
                continue;
            }
            switch (window.WindowState)
            {
                case RiceMdiWindowState.Maximized:
                    window.Arrange(new Rect(finalSize));
                    break;
                case RiceMdiWindowState.Minimized:
                    var index = minimized.IndexOf(window);
                    var row = index / perRow;
                    window.Arrange(new Rect(index % perRow * MinimizedWidth, finalSize.Height - (row + 1) * MinimizedTitleHeight,
                        MinimizedWidth, MinimizedTitleHeight));
                    break;
                default:
                    window.Arrange(new Rect(new Point(Left(window), Top(window)), SizeOf(window, finalSize)));
                    break;
            }
        }
        return finalSize;
    }
}
