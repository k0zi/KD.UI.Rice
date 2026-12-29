using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>The MDI host: placing, activating, moving, resizing, minimizing, maximizing, arranging and closing windows.</summary>
public class MdiHostViewTests
{
    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, RiceMdiHost Host, RiceMdiWindow[] Windows) Show(int count = 3)
    {
        var host = new RiceMdiHost();
        var windows = Enumerable.Range(1, count).Select(i => new RiceMdiWindow { Title = $"Document {i}", Content = new TextBox() }).ToArray();
        foreach (var w in windows)
            host.Items.Add(w);
        var window = new Window { Width = 800, Height = 600, Content = host };
        window.Show();
        Layout(window);
        return (window, host, windows);
    }

    private static Control Part(RiceMdiWindow window, string name) =>
        window.GetVisualDescendants().OfType<Control>().First(c => c.Name == name);

    private static Point Center(Visual visual, Window window) =>
        visual.TranslatePoint(new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2), window)!.Value;

    private static void Click(Window window, Visual target)
    {
        var point = Center(target, window);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Layout(window);
    }

    [AvaloniaFact]
    public void New_windows_are_cascaded_and_the_last_one_is_active()
    {
        var (_, host, windows) = Show();
        Assert.Equal(new Rect(0, 0, 420, 300), windows[0].Bounds);
        Assert.Equal(new Rect(28, 28, 420, 300), windows[1].Bounds);
        Assert.Equal(new Rect(56, 56, 420, 300), windows[2].Bounds);
        Assert.Same(windows[2], host.ActiveWindow);
        Assert.True(windows[2].IsActive);
        Assert.Contains(":active", windows[2].Classes);
        Assert.Equal([windows[0], windows[1], windows[2]], host.WindowsInZOrder);
        Assert.True(windows[2].IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public void A_click_in_a_window_brings_it_to_the_front()
    {
        var (window, host, windows) = Show();
        // the part of the first window the others leave free
        window.MouseDown(new Point(14, 150), MouseButton.Left);
        window.MouseUp(new Point(14, 150), MouseButton.Left);
        Layout(window);
        Assert.Same(windows[0], host.ActiveWindow);
        Assert.False(windows[2].IsActive);
        Assert.Same(windows[0], host.WindowsInZOrder[^1]);
        Assert.True(windows[0].IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public void The_title_bar_moves_the_window_and_an_edge_resizes_it()
    {
        var (window, _, windows) = Show(1);
        var title = Part(windows[0], "PART_Title");
        var start = Center(title, window);
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + new Point(100, 50), RawInputModifiers.LeftMouseButton);
        window.MouseUp(start + new Point(100, 50), MouseButton.Left);
        Layout(window);
        Assert.Equal(new Rect(100, 50, 420, 300), windows[0].Bounds);

        // the bottom right corner
        var corner = new Point(100 + 420 - 4, 50 + 300 - 4);
        window.MouseDown(corner, MouseButton.Left);
        window.MouseMove(corner + new Point(80, -500), RawInputModifiers.LeftMouseButton);
        window.MouseUp(corner + new Point(80, -500), MouseButton.Left);
        Layout(window);
        Assert.Equal(new Size(500, 90), windows[0].Size); // not below the min size
        Assert.Equal(new Point(100, 50), windows[0].Bounds.Position);
        // the left edge
        var left = new Point(102, 100);
        window.MouseDown(left, MouseButton.Left);
        window.MouseMove(left + new Point(-60, 0), RawInputModifiers.LeftMouseButton);
        window.MouseUp(left + new Point(-60, 0), MouseButton.Left);
        Layout(window);
        Assert.Equal(new Rect(40, 50, 560, 90), windows[0].Bounds);
    }

    [AvaloniaFact]
    public void Maximize_fills_the_host_and_goes_on_to_the_next_active_window()
    {
        var (window, host, windows) = Show();
        Click(window, Part(windows[2], "PART_MaximizeButton"));
        Assert.Equal(RiceMdiWindowState.Maximized, windows[2].WindowState);
        Assert.Equal(new Rect(0, 0, 800, 600), windows[2].Bounds);
        host.Activate(windows[0]);
        Layout(window);
        Assert.Equal(RiceMdiWindowState.Maximized, windows[0].WindowState);
        Assert.Equal(RiceMdiWindowState.Normal, windows[2].WindowState);
        Assert.Equal(new Rect(56, 56, 420, 300), windows[2].Bounds); // restored to its place
        // a double click on the title restores
        var title = Center(Part(windows[0], "PART_Title"), window);
        window.MouseDown(title, MouseButton.Left);
        window.MouseUp(title, MouseButton.Left);
        window.MouseDown(title, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(title, MouseButton.Left);
        Layout(window);
        Assert.Equal(RiceMdiWindowState.Normal, windows[0].WindowState);
    }

    [AvaloniaFact]
    public void Minimized_windows_line_up_at_the_bottom()
    {
        var (window, host, windows) = Show();
        Click(window, Part(windows[1], "PART_MinimizeButton"));
        windows[0].WindowState = RiceMdiWindowState.Minimized;
        Layout(window);
        Assert.Equal(new Rect(0, 568, 200, 32), windows[1].Bounds);
        Assert.Equal(new Rect(200, 568, 200, 32), windows[0].Bounds);
        Assert.False(Part(windows[1], "PART_ContentPresenter").IsVisible);
        host.ArrangeIcons();
        Layout(window);
        Assert.Equal(new Rect(0, 568, 200, 32), windows[0].Bounds);
        // tiling leaves the minimized row free
        host.TileHorizontally();
        Layout(window);
        Assert.Equal(new Rect(0, 0, 800, 568), windows[2].Bounds);
    }

    [AvaloniaFact]
    public void Tile_and_cascade_arrange_the_windows()
    {
        var (window, host, windows) = Show();
        host.TileVertically();
        Layout(window);
        // the active window first
        Assert.Equal((0, 0, new Size(800 / 3.0, 600)), (windows[2].Left, windows[2].Top, windows[2].Size));
        Assert.Equal(800 / 3.0, windows[1].Left);
        host.TileHorizontally();
        Layout(window);
        Assert.Equal(new Rect(0, 200, 800, 200), windows[1].Bounds);
        host.Items.Add(new RiceMdiWindow { Title = "Document 4" });
        Layout(window);
        host.TileVertically();
        Layout(window);
        Assert.All(host.Windows, w => Assert.Equal(new Size(400, 300), w.Bounds.Size));
        host.Cascade();
        Layout(window);
        Assert.Equal(new Rect(0, 0, 480, 360), host.WindowsInZOrder[0].Bounds);
        Assert.Equal(new Rect(84, 84, 480, 360), host.WindowsInZOrder[^1].Bounds);
    }

    [AvaloniaFact]
    public void The_keys_switch_and_close_windows()
    {
        var (window, host, windows) = Show();
        window.KeyPress(Key.F6, RawInputModifiers.Control, PhysicalKey.F6, null);
        Assert.Same(windows[1], host.ActiveWindow);
        window.KeyPress(Key.F6, RawInputModifiers.Control, PhysicalKey.F6, null);
        Assert.Same(windows[0], host.ActiveWindow);
        window.KeyPress(Key.F6, RawInputModifiers.Control, PhysicalKey.F6, null);
        Assert.Same(windows[2], host.ActiveWindow);
        window.KeyPress(Key.F6, RawInputModifiers.Control | RawInputModifiers.Shift, PhysicalKey.F6, null);
        Assert.Same(windows[0], host.ActiveWindow);
        window.KeyPress(Key.F4, RawInputModifiers.Control, PhysicalKey.F4, null);
        Layout(window);
        Assert.Equal(2, host.ItemCount);
        Assert.Same(windows[2], host.ActiveWindow);
    }

    [AvaloniaFact]
    public void Closing_can_be_cancelled()
    {
        var (window, host, windows) = Show(2);
        var keep = true;
        windows[1].Closing += (_, e) => e.Cancel = keep;
        var closed = new List<RiceMdiWindow>();
        host.WindowClosed += (_, e) => closed.Add(e.Window);
        Click(window, Part(windows[1], "PART_CloseButton"));
        Assert.Equal(2, host.ItemCount);
        keep = false;
        Assert.True(windows[1].Close());
        Layout(window);
        Assert.Equal(1, host.ItemCount);
        Assert.Equal([windows[1]], closed);
        Assert.Same(windows[0], host.ActiveWindow);
    }

    public sealed record Doc(string Name);

    [AvaloniaFact]
    public void View_models_get_windows_and_closing_takes_them_out()
    {
        var docs = new ObservableCollection<Doc> { new("Report"), new("Budget") };
        var host = new RiceMdiHost
        {
            ItemsSource = docs,
            TitleBinding = new Avalonia.Data.Binding(nameof(Doc.Name)),
            ItemTemplate = new FuncDataTemplate<Doc>((d, _) => new TextBlock { Text = "Content of " + d.Name }),
        };
        var window = new Window { Width = 800, Height = 600, Content = host };
        window.Show();
        Layout(window);
        Assert.Equal(["Report", "Budget"], host.Windows.Select(w => w.Title));
        host.Windows[0].Close();
        Layout(window);
        Assert.Equal([new Doc("Budget")], docs);
    }

    [AvaloniaFact]
    public void The_window_menu_arranges_and_lists_the_windows()
    {
        var (window, host, windows) = Show();
        var items = host.BuildWindowMenu();
        var entries = items.OfType<MenuItem>().ToList();
        Assert.Equal(["_Cascade", "Tile _horizontally", "Tile _vertically", "_Arrange icons", "Close a_ll", "_1 Document 1", "_2 Document 2", "_3 Document 3"],
            entries.Select(e => (string)e.Header!));
        Assert.False(entries[3].IsEnabled); // nothing minimized
        Assert.True(entries[7].IsChecked);
        windows[0].WindowState = RiceMdiWindowState.Minimized;
        Layout(window);
        entries = host.BuildWindowMenu().OfType<MenuItem>().ToList();
        entries[5].RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Layout(window);
        Assert.Equal(RiceMdiWindowState.Normal, windows[0].WindowState);
        Assert.Same(windows[0], host.ActiveWindow);
    }
}
