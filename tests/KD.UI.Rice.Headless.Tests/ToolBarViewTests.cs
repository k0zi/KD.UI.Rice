using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;
using Material.Icons;
using Material.Icons.Avalonia;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>The tool bar: flat buttons in a row, the ones without room in a "»" menu; tool bars in rows of a tray.</summary>
public class ToolBarViewTests
{
    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, RiceToolBar Bar) Show(double width, params Control[] items)
    {
        var bar = new RiceToolBar();
        foreach (var item in items)
            bar.Items.Add(item);
        var window = new Window { Width = width, Height = 300, Content = new DockPanel { LastChildFill = false, Children = { bar } } };
        DockPanel.SetDock(bar, Dock.Top);
        window.Show();
        Layout(window);
        return (window, bar);
    }

    private static Control[] EditorItems() =>
    [
        new RiceToolBarButton { Name = "New", Icon = MaterialIconKind.FileOutline, Content = "New", DisplayStyle = RiceToolBarDisplayStyle.Icon },
        new RiceToolBarButton { Name = "Open", Icon = MaterialIconKind.FolderOpenOutline, Content = "Open" },
        new RiceToolBarButton { Name = "Save", Icon = MaterialIconKind.ContentSaveOutline, Content = "Save" },
        new Separator { Name = "Sep1" },
        new TextBox { Name = "Search", Width = 140, PlaceholderText = "Search" },
        new RiceToolBarButton { Name = "Bold", Icon = MaterialIconKind.FormatBold, Content = "Bold", IsCheckable = true },
        new Separator { Name = "Sep2" },
        new RiceToolBarButton
        {
            Name = "Export", Icon = MaterialIconKind.Export, Content = "Export",
            Flyout = new MenuFlyout { Items = { new MenuItem { Header = "PDF" }, new MenuItem { Header = "HTML" } } },
        },
        new RiceToolBarSplitButton
        {
            Name = "Undo", Icon = MaterialIconKind.Undo, Content = "Undo",
            Flyout = new MenuFlyout { Items = { new MenuItem { Header = "Undo typing" } } },
        },
    ];

    private static Button More(RiceToolBar bar) => bar.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");

    private static RiceToolBarPanel Panel(RiceToolBar bar) => bar.GetVisualDescendants().OfType<RiceToolBarPanel>().Single();

    [AvaloniaFact]
    public void With_room_every_item_shows_in_a_row_and_there_is_no_menu_button()
    {
        var (_, bar) = Show(1400, EditorItems());
        Assert.Empty(bar.OverflowItems);
        Assert.False(More(bar).IsVisible);
        var items = bar.Items.Cast<Control>().ToList();
        Assert.All(items, i => Assert.True(i.Bounds.Width > 0, i.Name));
        var xs = items.Select(i => i.TranslatePoint(default, bar)!.Value.X).ToList();
        Assert.Equal(xs.OrderBy(x => x), xs);
        var ys = items.OfType<Button>().Select(i => i.TranslatePoint(default, bar)!.Value.Y).Distinct().ToList();
        Assert.Single(ys);
    }

    [AvaloniaFact]
    public void Short_of_room_the_last_buttons_leave_for_the_menu_and_the_text_box_stays()
    {
        var (window, bar) = Show(420, EditorItems());
        Assert.True(More(bar).IsVisible);
        Assert.Contains(":overflow", bar.Classes);
        var names = bar.OverflowItems.Select(i => i.Name).ToList();
        // the last ones first; the text box never leaves
        Assert.Contains("Undo", names);
        Assert.Contains("Export", names);
        Assert.DoesNotContain("Search", names);
        Assert.DoesNotContain("New", names);
        Assert.All(bar.OverflowItems, i => Assert.True(Panel(bar).IsLeftOut(i)));
        Assert.All(bar.OverflowItems, i => Assert.True(i.TranslatePoint(default, bar)!.Value.X < -1000));
        var search = bar.Items.Cast<Control>().Single(i => i.Name == "Search");
        Assert.True(search.Bounds.Width > 0);
        // everything that is shown fits in the bar
        var right = More(bar).TranslatePoint(default, bar)!.Value.X;
        Assert.All(bar.Items.Cast<Control>().Where(i => !Panel(bar).IsLeftOut(i)),
            i => Assert.True(i.TranslatePoint(new Point(i.Bounds.Width, 0), bar)!.Value.X <= right + 0.5, i.Name));

        window.Width = 1400;
        Layout(window);
        Assert.Empty(bar.OverflowItems);
        Assert.False(More(bar).IsVisible);
    }

    [AvaloniaFact]
    public void A_separator_at_the_end_of_the_bar_or_after_another_is_not_shown()
    {
        var sepA = new Separator { Name = "A" };
        var sepB = new Separator { Name = "B" };
        var sepC = new Separator { Name = "C" };
        var (_, bar) = Show(800, sepA, new Button { Content = "One" }, sepB, sepC, new Button { Content = "Two" });
        var panel = Panel(bar);
        Assert.True(panel.IsSuppressed(sepA));
        Assert.False(panel.IsSuppressed(sepB));
        Assert.True(panel.IsSuppressed(sepC));
        Assert.True(sepA.TranslatePoint(default, bar)!.Value.X < -1000);
        Assert.Equal(1, sepB.Bounds.Width);
    }

    [AvaloniaFact]
    public void The_menu_stands_for_the_items_left_out()
    {
        var items = EditorItems();
        var (_, bar) = Show(1400, items);
        foreach (var item in items.Where(i => i.Name is "Save" or "Sep1" or "Bold" or "Export" or "Undo"))
            RiceToolBar.SetOverflowMode(item, RiceToolBarOverflow.Always);
        Dispatcher.UIThread.RunJobs();
        bar.UpdateLayout();
        Assert.Equal(["Save", "Sep1", "Bold", "Export", "Undo"], bar.OverflowItems.Select(i => i.Name));

        var clicks = new List<string>();
        foreach (var button in items.OfType<Button>())
            button.Click += (_, _) => clicks.Add(button.Name!);
        var undo = (RiceToolBarSplitButton)items.Single(i => i.Name == "Undo");
        undo.Click += (_, _) => clicks.Add("Undo");
        var undoTyping = (MenuItem)((MenuFlyout)undo.Flyout!).Items[0]!;
        undoTyping.Click += (_, _) => clicks.Add("Undo typing");

        var menu = bar.BuildOverflowMenu();
        var entries = menu.Items.Cast<Control>().ToList();
        Assert.Equal(5, entries.Count);
        Assert.IsType<Separator>(entries[1]);

        var save = (MenuItem)entries[0];
        Assert.Equal("Save", save.Header);
        Assert.IsType<MaterialIcon>(save.Icon);
        save.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(["Save"], clicks);

        var bold = (MenuItem)entries[2];
        Assert.Equal(MenuItemToggleType.CheckBox, bold.ToggleType);
        Assert.False(bold.IsChecked);
        bold.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.True(((RiceToolBarButton)items.Single(i => i.Name == "Bold")).IsChecked);

        var export = (MenuItem)entries[3];
        Assert.Equal(["PDF", "HTML"], export.Items.Cast<MenuItem>().Select(m => m.Header));

        var split = (MenuItem)entries[4];
        var splitItems = split.Items.Cast<Control>().ToList();
        Assert.Equal("Undo", ((MenuItem)splitItems[0]).Header);
        Assert.IsType<Separator>(splitItems[1]);
        splitItems[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        splitItems[2].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(["Save", "Bold", "Undo", "Undo typing"], clicks);
    }

    [AvaloniaFact]
    public void A_plain_icon_button_is_named_in_the_menu_by_its_tool_tip_and_a_toggle_button_is_toggled()
    {
        var copy = new Button { Content = new MaterialIcon { Kind = MaterialIconKind.ContentCopy } };
        ToolTip.SetTip(copy, "Copy");
        var wrap = new ToggleButton { Content = "Wrap" };
        RiceToolBar.SetOverflowMode(copy, RiceToolBarOverflow.Always);
        RiceToolBar.SetOverflowMode(wrap, RiceToolBarOverflow.Always);
        var (_, bar) = Show(800, copy, wrap);
        var copied = 0;
        copy.Click += (_, _) => copied++;
        var menu = bar.BuildOverflowMenu();
        var copyEntry = (MenuItem)menu.Items[0]!;
        Assert.Equal("Copy", copyEntry.Header);
        Assert.IsType<MaterialIcon>(copyEntry.Icon);
        copyEntry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(1, copied);
        var wrapEntry = (MenuItem)menu.Items[1]!;
        wrapEntry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.True(wrap.IsChecked);
    }

    [AvaloniaFact]
    public void An_icon_only_button_shows_its_text_as_a_tool_tip_and_checkable_buttons_of_a_group_are_radio_buttons()
    {
        var left = new RiceToolBarButton { Content = "Left", Icon = MaterialIconKind.FormatAlignLeft, DisplayStyle = RiceToolBarDisplayStyle.Icon, IsCheckable = true, GroupName = "Align", IsChecked = true };
        var center = new RiceToolBarButton { Content = "Center", Icon = MaterialIconKind.FormatAlignCenter, DisplayStyle = RiceToolBarDisplayStyle.Icon, IsCheckable = true, GroupName = "Align" };
        var (_, _) = Show(800, left, center);
        Assert.Equal("Left", ToolTip.GetTip(left));
        Assert.Contains(":icon-only", left.Classes);
        Assert.Contains(":checked", left.Classes);
        center.PerformClick();
        Assert.True(center.IsChecked);
        Assert.False(left.IsChecked);
        center.PerformClick();
        Assert.True(center.IsChecked); // a radio button stays checked
        left.DisplayStyle = RiceToolBarDisplayStyle.IconAndText;
        Assert.Null(ToolTip.GetTip(left));
    }

    [AvaloniaFact]
    public void The_display_style_hides_the_icon_or_the_text()
    {
        var text = new RiceToolBarButton { Content = "File", Icon = MaterialIconKind.File, DisplayStyle = RiceToolBarDisplayStyle.Text };
        var icon = new RiceToolBarButton { Content = "Save", Icon = MaterialIconKind.ContentSave, DisplayStyle = RiceToolBarDisplayStyle.Icon };
        var both = new RiceToolBarButton { Content = "Open", Icon = MaterialIconKind.FolderOpen };
        Show(800, text, icon, both);
        static bool Shows(Control button, string part) => button.GetVisualDescendants().OfType<Control>().Single(c => c.Name == part).IsVisible;
        Assert.False(Shows(text, "PART_IconPresenter"));
        Assert.True(Shows(text, "PART_ContentPresenter"));
        Assert.True(Shows(icon, "PART_IconPresenter"));
        Assert.False(Shows(icon, "PART_ContentPresenter"));
        Assert.True(Shows(both, "PART_IconPresenter"));
        Assert.True(Shows(both, "PART_ContentPresenter"));
        Assert.True(text.Bounds.Width < both.Bounds.Width);
    }

    [AvaloniaFact]
    public void A_vertical_bar_is_a_column_and_leaves_out_by_height()
    {
        var buttons = Enumerable.Range(1, 12).Select(i => (Control)new RiceToolBarButton { Name = $"B{i}", Icon = MaterialIconKind.Star, Content = $"B{i}" }).ToArray();
        var bar = new RiceToolBar { Orientation = Orientation.Vertical };
        foreach (var b in buttons)
            bar.Items.Add(b);
        var window = new Window { Width = 400, Height = 200, Content = bar };
        window.Show();
        Layout(window);
        Assert.Contains(":vertical", bar.Classes);
        Assert.NotEmpty(bar.OverflowItems);
        Assert.Equal("B12", bar.OverflowItems[^1].Name);
        var shown = buttons.Where(b => !Panel(bar).IsLeftOut(b)).ToList();
        Assert.Single(shown.Select(b => b.TranslatePoint(default, bar)!.Value.X).Distinct());
        var ys = shown.Select(b => b.TranslatePoint(default, bar)!.Value.Y).ToList();
        Assert.Equal(ys.OrderBy(y => y), ys);
    }

    // ---- tray ----

    private static (Window Window, RiceToolBarTray Tray, RiceToolBar[] Bars) ShowTray(double width)
    {
        RiceToolBar Bar(string header, int band, int index, int buttons)
        {
            var bar = new RiceToolBar { Header = header, Name = header, Band = band, BandIndex = index };
            for (var i = 0; i < buttons; i++)
                bar.Items.Add(new RiceToolBarButton { Icon = MaterialIconKind.Star, Content = $"{header} {i}" });
            return bar;
        }
        var bars = new[] { Bar("Standard", 0, 0, 3), Bar("Format", 0, 1, 2), Bar("Debug", 1, 0, 2) };
        var tray = new RiceToolBarTray();
        foreach (var bar in bars)
            tray.Children.Add(bar);
        var window = new Window { Width = width, Height = 300, Content = new DockPanel { LastChildFill = false, Children = { tray } } };
        DockPanel.SetDock(tray, Dock.Top);
        window.Show();
        Layout(window);
        return (window, tray, bars);
    }

    [AvaloniaFact]
    public void A_tray_puts_its_bars_in_rows_with_grips()
    {
        var (_, tray, bars) = ShowTray(1200);
        Assert.Equal([["Standard", "Format"], ["Debug"]], tray.Bands.Select(r => r.Select(b => b.Header!).ToArray()));
        Assert.Equal(bars[0].Bounds.Y, bars[1].Bounds.Y);
        Assert.True(bars[1].Bounds.X >= bars[0].Bounds.Right - 0.5);
        Assert.True(bars[2].Bounds.Y >= bars[0].Bounds.Bottom - 0.5);
        Assert.All(bars, b => Assert.Contains(":gripped", b.Classes));
        Assert.All(bars, b => Assert.True(b.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "PART_Grip").IsVisible));

        tray.IsLocked = true;
        Assert.All(bars, b => Assert.DoesNotContain(":gripped", b.Classes));
    }

    [AvaloniaFact]
    public void A_bar_moves_to_another_row_or_a_new_one()
    {
        var (window, tray, bars) = ShowTray(1200);
        var (standard, format, debug) = (bars[0], bars[1], bars[2]);
        // into the second row, before Debug
        tray.MoveTo(format, new Point(1, debug.Bounds.Center.Y));
        Layout(window);
        Assert.Equal([["Standard"], ["Format", "Debug"]], tray.Bands.Select(r => r.Select(b => b.Header!).ToArray()));
        // below the last row: a new row
        tray.MoveTo(standard, new Point(10, tray.Bounds.Height + 5));
        Layout(window);
        Assert.Equal([["Format", "Debug"], ["Standard"]], tray.Bands.Select(r => r.Select(b => b.Header!).ToArray()));
        Assert.Equal((0, 1), (debug.Band, debug.BandIndex));
        Assert.Equal((1, 0), (standard.Band, standard.BandIndex));
        // at the end of the first row
        tray.MoveTo(standard, new Point(1100, format.Bounds.Center.Y));
        Layout(window);
        Assert.Equal([["Format", "Debug", "Standard"]], tray.Bands.Select(r => r.Select(b => b.Header!).ToArray()));
        // alone in its row, out of it next to itself: stays
        tray.MoveTo(debug, new Point(10, -5));
        Layout(window);
        Assert.Equal([["Debug"], ["Format", "Standard"]], tray.Bands.Select(r => r.Select(b => b.Header!).ToArray()));
        tray.MoveTo(debug, new Point(10, -5));
        Assert.Equal([["Debug"], ["Format", "Standard"]], tray.Bands.Select(r => r.Select(b => b.Header!).ToArray()));
    }

    [AvaloniaFact]
    public void A_full_row_cuts_its_last_bar_which_shows_its_menu()
    {
        var (window, tray, bars) = ShowTray(1200);
        window.Width = 300;
        Layout(window);
        Assert.True(bars[0].Bounds.Width + bars[1].Bounds.Width <= 300.5);
        Assert.NotEmpty(bars[1].OverflowItems);
        Assert.True(bars[1].Bounds.Width >= tray.MinBarWidth - 0.5);
    }

    [AvaloniaFact]
    public void The_tray_menu_hides_and_shows_bars_and_locks_them()
    {
        var (window, tray, bars) = ShowTray(1200);
        var menu = tray.BuildMenu();
        var entries = menu.Items.OfType<MenuItem>().ToList();
        Assert.Equal(["Standard", "Format", "Debug", RiceStrings.ToolBarLock], entries.Select(e => (string)e.Header!));
        Assert.All(entries.Take(3), e => Assert.True(e.IsChecked));
        entries[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Layout(window);
        Assert.False(bars[1].IsVisible);
        Assert.Equal([["Standard"], ["Debug"]], tray.Bands.Select(r => r.Select(b => b.Header!).ToArray()));
        entries[3].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.True(tray.IsLocked);
    }

    [AvaloniaFact]
    public void Dragging_a_grip_moves_the_bar()
    {
        var (window, tray, bars) = ShowTray(1200);
        var debug = bars[2];
        var grip = debug.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "PART_Grip");
        var start = grip.TranslatePoint(new Point(grip.Bounds.Width / 2, grip.Bounds.Height / 2), window)!.Value;
        window.MouseDown(start, MouseButton.Left);
        Assert.Same(debug, tray.DraggedToolBar);
        var target = bars[0].TranslatePoint(new Point(2, bars[0].Bounds.Height / 2), window)!.Value;
        window.MouseMove(target);
        window.MouseUp(target, MouseButton.Left);
        Layout(window);
        Assert.Null(tray.DraggedToolBar);
        Assert.Equal([["Debug", "Standard", "Format"]], tray.Bands.Select(r => r.Select(b => b.Header!).ToArray()));
    }
}
