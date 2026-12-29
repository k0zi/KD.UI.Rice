using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;
using Material.Icons;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>The list view: details, icons, list and tiles; sorting, groups, check boxes and the keyboard.</summary>
public class ListViewViewTests
{
    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, RiceListView List) Show(Action<RiceListView>? setup = null, double width = 800, double height = 500)
    {
        var list = new RiceListView();
        list.Columns.Add(new RiceListViewColumn { Header = "Name", Width = 180 });
        list.Columns.Add(new RiceListViewColumn { Header = "Size", Width = 90, TextAlignment = Avalonia.Media.TextAlignment.Right });
        list.Columns.Add(new RiceListViewColumn { Header = "Type", Width = 120 });
        foreach (var (name, size, type, group) in new[]
                 {
                     ("file 10.txt", "12", "Text", "Documents"),
                     ("file 2.txt", "3", "Text", "Documents"),
                     ("photo.png", "2048", "Image", "Pictures"),
                     ("notes.md", "7", "Markdown", "Documents"),
                     ("setup.exe", "512", "Program", (string?)null),
                     ("avatar.jpg", "96", "Image", "Pictures"),
                 })
        {
            list.Items.Add(new RiceListViewItem(name, size, type) { Group = group, Icon = MaterialIconKind.FileOutline });
        }
        setup?.Invoke(list);
        var window = new Window { Width = width, Height = height, Content = list };
        window.Show();
        Layout(window);
        return (window, list);
    }

    private static RiceListViewPanel Panel(RiceListView list) => (RiceListViewPanel)list.ItemsPanelRoot!;

    private static List<string> Shown(RiceListView list) =>
        [.. Panel(list).DisplayedContainers.Select(c => ((RiceListViewItem)((ListBoxItem)c).Content!).Text!)];

    private static RiceListViewHeader Header(RiceListView list) => list.GetVisualDescendants().OfType<RiceListViewHeader>().Single();

    [AvaloniaFact]
    public void The_details_view_shows_a_row_per_item_with_the_columns()
    {
        var (_, list) = Show();
        Assert.Contains(":details", list.Classes);
        Assert.Equal(["Name", "Size", "Type"], Header(list).Cells.Select(c => (string)c.Content!));
        var first = (RiceListViewItemContainer)list.ContainerFromIndex(0)!;
        Assert.Equal("file 10.txt", first.CellText(0));
        Assert.Equal("12", first.CellText(1));
        Assert.Equal("Text", first.CellText(2));
        var second = list.ContainerFromIndex(1)!;
        Assert.True(second.Bounds.Y >= first.Bounds.Bottom - 0.5);
        Assert.Equal(first.Bounds.X, second.Bounds.X);
        // the header cells sit over their columns
        var headerCells = Header(list).Cells;
        Assert.Equal(180, headerCells[1].Bounds.X);
        Assert.Equal(270, headerCells[2].Bounds.X);
    }

    [AvaloniaFact]
    public void A_header_click_sorts_in_natural_order_and_again_the_other_way_without_touching_the_items()
    {
        var (window, list) = Show();
        var clicked = new List<string>();
        list.ColumnClick += (_, e) => clicked.Add((string)e.Column.Header!);
        Header(list).Cells[0].PerformClick();
        Layout(window);
        Assert.Equal(list.Columns[0], list.SortColumn);
        Assert.Equal(["avatar.jpg", "file 2.txt", "file 10.txt", "notes.md", "photo.png", "setup.exe"], Shown(list));
        Assert.Contains(":ascending", Header(list).Cells[0].Classes);
        // the items keep their order
        Assert.Equal("file 10.txt", ((RiceListViewItem)list.Items[0]!).Text);

        Header(list).Cells[0].PerformClick();
        Layout(window);
        Assert.Equal(ListSortDirection.Descending, list.SortDirection);
        Assert.Equal("setup.exe", Shown(list)[0]);
        Assert.Contains(":descending", Header(list).Cells[0].Classes);

        // numbers sort as numbers
        Header(list).Cells[1].PerformClick();
        Layout(window);
        Assert.Equal(["file 2.txt", "notes.md", "file 10.txt", "avatar.jpg", "setup.exe", "photo.png"], Shown(list));
        Assert.Equal(["Name", "Name", "Size"], clicked);
        // rows are placed in the order shown
        var ys = Panel(list).DisplayedContainers.Select(c => c.Bounds.Y).ToList();
        Assert.Equal(ys.OrderBy(y => y), ys);
    }

    [AvaloniaFact]
    public void Groups_show_headers_with_counts_the_items_without_one_last_and_collapse()
    {
        var (window, list) = Show(l => l.ShowGroups = true);
        var groups = list.Groups;
        Assert.Equal(["Documents", "Pictures", RiceStrings.ListViewOtherGroup], groups.Select(g => g.Header));
        Assert.Equal([3, 2, 1], groups.Select(g => g.Indexes.Count));
        Assert.Equal(["file 10.txt", "file 2.txt", "notes.md", "photo.png", "avatar.jpg", "setup.exe"], Shown(list));
        var layer = list.GetVisualDescendants().OfType<RiceListViewGroupLayer>().Single();
        Assert.Equal(3, layer.Headers.Count);
        Assert.Equal("(3)", layer.Headers[0].CountText);
        // the first header is above the first row of its group
        var firstRow = list.ContainerFromIndex(0)!;
        Assert.True(layer.Headers[0].TranslatePoint(default, list)!.Value.Y < firstRow.TranslatePoint(default, list)!.Value.Y);

        // a click on the header collapses the group
        layer.Headers[0].RaiseEvent(new PointerPressedEventArgs(layer.Headers[0], new Pointer(0, PointerType.Mouse, true), layer.Headers[0],
            default, 0, new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed), KeyModifiers.None));
        Layout(window);
        Assert.True(list.IsGroupCollapsed("Documents"));
        Assert.Equal(["photo.png", "avatar.jpg", "setup.exe"], Shown(list));
        Assert.True(list.ContainerFromIndex(0)!.TranslatePoint(default, list)!.Value.Y < -1000);
        Assert.Contains(":collapsed", list.GetVisualDescendants().OfType<RiceListViewGroupHeader>().First().Classes);

        list.SetGroupCollapsed("Documents", false);
        Layout(window);
        Assert.Equal(6, Shown(list).Count);
    }

    [AvaloniaFact]
    public void Sorting_works_inside_the_groups()
    {
        var (window, list) = Show(l => l.ShowGroups = true);
        list.Sort(list.Columns[0], ListSortDirection.Descending);
        Layout(window);
        Assert.Equal(["notes.md", "file 10.txt", "file 2.txt", "photo.png", "avatar.jpg", "setup.exe"], Shown(list));
    }

    [AvaloniaFact]
    public void Check_boxes_check_items_with_a_click_or_space()
    {
        var (window, list) = Show(l => l.ShowCheckBoxes = true);
        var changes = new List<(string, bool)>();
        list.ItemCheckChanged += (_, e) => changes.Add((((RiceListViewItem)e.Item).Text!, e.IsChecked));
        var checks = list.GetVisualDescendants().OfType<CheckBox>().ToList();
        Assert.Equal(6, checks.Count);
        checks[2].IsChecked = true;
        Assert.Equal(["photo.png"], list.CheckedItems.Select(i => ((RiceListViewItem)i).Text));
        Assert.True(((RiceListViewItem)list.Items[2]!).IsChecked);

        list.SelectedItems!.Add(list.Items[0]);
        list.SelectedItems.Add(list.Items[1]);
        list.Focus();
        window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        Layout(window);
        Assert.Equal(["file 10.txt", "file 2.txt", "photo.png"], list.CheckedItems.Select(i => ((RiceListViewItem)i).Text));
        Assert.True(checks[0].IsChecked);
        Assert.Equal([("photo.png", true), ("file 10.txt", true), ("file 2.txt", true)], changes);

        // the item's own property checks the box too
        ((RiceListViewItem)list.Items[5]!).IsChecked = true;
        Assert.True(checks[5].IsChecked);
    }

    [AvaloniaFact]
    public void The_icon_views_put_the_items_in_rows_and_the_list_in_columns()
    {
        var (window, list) = Show(l => l.View = RiceListViewMode.LargeIcon, 400);
        Assert.Contains(":largeicon", list.Classes);
        Assert.False(list.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "PART_HeaderHost").IsVisible);
        var c0 = list.ContainerFromIndex(0)!;
        var c1 = list.ContainerFromIndex(1)!;
        Assert.Equal(c0.Bounds.Y, c1.Bounds.Y);
        Assert.True(c1.Bounds.X > c0.Bounds.X);
        // more items than fit in a row go on to the next
        Assert.Contains(Enumerable.Range(0, 6), i => list.ContainerFromIndex(i)!.Bounds.Y > c0.Bounds.Y);
        Assert.True(c0.Bounds.Width < 120);

        list.View = RiceListViewMode.List;
        window.Height = 120;
        Layout(window);
        c0 = list.ContainerFromIndex(0)!;
        c1 = list.ContainerFromIndex(1)!;
        Assert.Equal(c0.Bounds.X, c1.Bounds.X);
        Assert.True(c1.Bounds.Y > c0.Bounds.Y);
        Assert.Contains(Enumerable.Range(0, 6), i => list.ContainerFromIndex(i)!.Bounds.X > c0.Bounds.X);

        list.View = RiceListViewMode.Tile;
        window.Height = 500;
        Layout(window);
        var tile = (RiceListViewItemContainer)list.ContainerFromIndex(2)!;
        Assert.Equal("photo.png", tile.CellText(0));
        Assert.Equal("2048", tile.CellText(1));
        Assert.Equal("Image", tile.CellText(2));
        Assert.True(tile.Bounds.Width >= 200);
    }

    public sealed record Track(string Title, TimeSpan Length, int Year);

    [AvaloniaFact]
    public void Data_items_show_and_sort_by_the_columns_bindings_selectors_and_formats()
    {
        var tracks = new[]
        {
            new Track("Gamma", TimeSpan.FromSeconds(200), 1999),
            new Track("alpha", TimeSpan.FromSeconds(65), 2021),
            new Track("Beta", TimeSpan.FromSeconds(330), 2005),
        };
        var (window, list) = Show(l =>
        {
            l.Items.Clear();
            l.Columns.Clear();
            l.Columns.Add(new RiceListViewColumn { Header = "Title", Binding = new ReflectionBinding(nameof(Track.Title)) });
            l.Columns.Add(new RiceListViewColumn { Header = "Length", ValueSelector = t => ((Track)t!).Length, StringFormat = @"m\:ss" });
            l.Columns.Add(new RiceListViewColumn { Header = "Year", Binding = new ReflectionBinding(nameof(Track.Year)), StringFormat = "0000.0" });
            l.GroupSelector = t => ((Track)t!).Year < 2000 ? "Old" : "New";
            l.ItemsSource = tracks;
        });
        var row = (RiceListViewItemContainer)list.ContainerFromIndex(0)!;
        Assert.Equal("Gamma", row.CellText(0));
        Assert.Equal("3:20", row.CellText(1));
        Assert.Equal(1999.0.ToString("0000.0"), row.CellText(2));

        list.Sort(list.Columns[0]);
        Layout(window);
        Assert.Equal([1, 2, 0], list.GetDisplayOrder());
        list.Sort(list.Columns[1]);
        Assert.Equal([1, 0, 2], list.GetDisplayOrder());
        list.Sort(list.Columns[2], ListSortDirection.Descending);
        Assert.Equal([1, 2, 0], list.GetDisplayOrder());

        list.ShowGroups = true;
        Assert.Equal(["Old", "New"], list.Groups.Select(g => g.Header));
    }

    [AvaloniaFact]
    public void Shift_click_and_shift_arrows_select_in_the_order_shown()
    {
        var (window, list) = Show();
        list.Sort(list.Columns[0]);
        Layout(window);
        // shown: avatar(5), file 2(1), file 10(0), notes(3), photo(2), setup(4)
        var avatar = list.ContainerFromIndex(5)!;
        var notes = list.ContainerFromIndex(3)!;
        window.MouseDown(avatar.TranslatePoint(new Point(40, 10), window)!.Value, MouseButton.Left);
        window.MouseUp(avatar.TranslatePoint(new Point(40, 10), window)!.Value, MouseButton.Left);
        window.MouseDown(notes.TranslatePoint(new Point(40, 10), window)!.Value, MouseButton.Left, RawInputModifiers.Shift);
        window.MouseUp(notes.TranslatePoint(new Point(40, 10), window)!.Value, MouseButton.Left, RawInputModifiers.Shift);
        Layout(window);
        Assert.Equal(["avatar.jpg", "file 10.txt", "file 2.txt", "notes.md"],
            list.SelectedItems!.Cast<RiceListViewItem>().Select(i => i.Text!).Order());

        // the arrow keys follow the order shown
        window.MouseDown(avatar.TranslatePoint(new Point(40, 10), window)!.Value, MouseButton.Left);
        window.MouseUp(avatar.TranslatePoint(new Point(40, 10), window)!.Value, MouseButton.Left);
        window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
        Layout(window);
        Assert.Equal("file 2.txt", ((RiceListViewItem)list.SelectedItem!).Text);
        window.KeyPress(Key.Down, RawInputModifiers.Shift, PhysicalKey.ArrowDown, null);
        Layout(window);
        Assert.Equal(["file 10.txt", "file 2.txt"], list.SelectedItems!.Cast<RiceListViewItem>().Select(i => i.Text!).Order());
        // End selects the last one shown
        window.KeyPress(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
        Layout(window);
        Assert.Equal("setup.exe", ((RiceListViewItem)list.SelectedItem!).Text);
        Assert.Single(list.SelectedItems!);
    }

    [AvaloniaFact]
    public void Arrows_move_in_the_grid_of_icons()
    {
        var (window, list) = Show(l => l.View = RiceListViewMode.LargeIcon, 330);
        var perRow = Enumerable.Range(0, 6).Count(i => list.ContainerFromIndex(i)!.Bounds.Y == list.ContainerFromIndex(0)!.Bounds.Y);
        Assert.InRange(perRow, 2, 5);
        list.SelectedIndex = 0;
        list.ContainerFromIndex(0)!.Focus(NavigationMethod.Tab);
        window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        Layout(window);
        Assert.Equal(1, list.SelectedIndex);
        window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
        Layout(window);
        Assert.Equal(1 + perRow, list.SelectedIndex);
    }

    [AvaloniaFact]
    public void Dragging_a_header_edge_resizes_the_column_and_a_double_click_fits_it()
    {
        var (window, list) = Show();
        var header = Header(list);
        var edge = header.TranslatePoint(new Point(180, 10), window)!.Value;
        window.MouseDown(edge, MouseButton.Left);
        window.MouseMove(edge + new Point(60, 0));
        window.MouseUp(edge + new Point(60, 0), MouseButton.Left);
        Layout(window);
        Assert.Equal(240, list.Columns[0].Width);
        Assert.Equal(240, header.Cells[1].Bounds.X);
        var sizeCell = list.ContainerFromIndex(0)!.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == "12");
        Assert.InRange(sizeCell.TranslatePoint(default, list.ContainerFromIndex(0)!)!.Value.X, 240, 330);

        list.Columns[2].Width = 300;
        list.AutoSizeColumn(list.Columns[2]);
        Assert.InRange(list.Columns[2].Width, 40, 140);
        // not below the minimum
        list.Columns[1].Width = 5;
        Assert.Equal(list.Columns[1].MinWidth, list.Columns[1].Width);
    }

    [AvaloniaFact]
    public void Enter_and_a_double_click_activate_items()
    {
        var (window, list) = Show();
        var activated = new List<string>();
        list.ItemActivated += (_, e) => activated.Add(((RiceListViewItem)e.Item).Text!);
        var notes = list.ContainerFromIndex(3)!.TranslatePoint(new Point(40, 10), window)!.Value;
        window.MouseDown(notes, MouseButton.Left);
        window.MouseUp(notes, MouseButton.Left);
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        var row = list.ContainerFromIndex(2)!;
        var point = row.TranslatePoint(new Point(40, 10), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Layout(window);
        Assert.Equal(["notes.md", "photo.png"], activated);
    }

    [AvaloniaFact]
    public void Grid_lines_and_hidden_columns()
    {
        var (window, list) = Show(l => l.ShowGridLines = true);
        var row = (RiceListViewItemContainer)list.ContainerFromIndex(0)!;
        Assert.Equal(3, row.GetVisualDescendants().OfType<Border>().Count(b => b.Width == 1));
        list.Columns[1].IsVisible = false;
        Layout(window);
        row = (RiceListViewItemContainer)list.ContainerFromIndex(0)!;
        Assert.Equal(["Name", "Type"], Header(list).Cells.Select(c => (string)c.Content!));
        Assert.Equal("Text", row.CellText(1));
    }
}
