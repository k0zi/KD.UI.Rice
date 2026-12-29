using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>The checked list box: a check box per item, "Select all", a filter and a bindable list of the checked items.</summary>
public class CheckedListBoxViewTests
{
    private static readonly string[] Fruits = ["Apple", "Banana", "Cherry", "Date", "Elderberry", "Fig"];

    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, RiceCheckedListBox List) Show(Action<RiceCheckedListBox>? setup = null)
    {
        var list = new RiceCheckedListBox { ItemsSource = Fruits };
        setup?.Invoke(list);
        var window = new Window { Width = 400, Height = 500, Content = list };
        window.Show();
        Layout(window);
        return (window, list);
    }

    private static RiceCheckedListBoxItem Item(RiceCheckedListBox list, int index) => (RiceCheckedListBoxItem)list.ContainerFromIndex(index)!;

    private static CheckBox Box(RiceCheckedListBoxItem item) => item.GetVisualDescendants().OfType<CheckBox>().Single();

    private static void Click(Window window, Visual target)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Layout(window);
    }

    [AvaloniaFact]
    public void A_click_on_the_box_or_the_text_checks_the_item_in_the_order_of_the_items()
    {
        var (window, list) = Show();
        var events = new List<string>();
        list.ItemCheck += (_, e) => events.Add($"{e.Item} {e.Index} {e.IsChecked}");
        Click(window, Box(Item(list, 3)));
        Click(window, Item(list, 1).GetVisualDescendants().OfType<TextBlock>().First());
        Assert.Equal(["Banana", "Date"], list.CheckedItems.Cast<string>());
        Assert.Equal([1, 3], list.CheckedIndices);
        Assert.True(Item(list, 1).IsChecked);
        Assert.True(Box(Item(list, 3)).IsChecked);
        Click(window, Box(Item(list, 3)));
        Assert.Equal(["Banana"], list.CheckedItems.Cast<string>());
        Assert.False(Box(Item(list, 3)).IsChecked);
        Assert.Equal(["Date 3 True", "Banana 1 True", "Date 3 False"], events);
    }

    [AvaloniaFact]
    public void Without_check_on_click_only_the_box_checks()
    {
        var (window, list) = Show(l => l.CheckOnClick = false);
        Click(window, Item(list, 1).GetVisualDescendants().OfType<TextBlock>().First());
        Assert.Empty(list.CheckedItems);
        Assert.Equal("Banana", list.SelectedItem);
        Click(window, Box(Item(list, 1)));
        Assert.Equal(["Banana"], list.CheckedItems.Cast<string>());
    }

    [AvaloniaFact]
    public void Space_checks_the_selected_items()
    {
        var (window, list) = Show(l => l.CheckOnClick = false);
        Click(window, Item(list, 2).GetVisualDescendants().OfType<TextBlock>().First());
        window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        Assert.Equal(["Cherry"], list.CheckedItems.Cast<string>());
        window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        Assert.Empty(list.CheckedItems);
    }

    [AvaloniaFact]
    public void A_bound_collection_follows_the_checks_and_the_checks_follow_it()
    {
        var chosen = new ObservableCollection<string> { "Fig", "Apple" };
        var (window, list) = Show(l => l.CheckedItems = chosen);
        Assert.True(Item(list, 0).IsChecked);
        Assert.True(Item(list, 5).IsChecked);
        Click(window, Box(Item(list, 2)));
        Assert.Contains("Cherry", chosen);
        chosen.Remove("Fig");
        Assert.False(Item(list, 5).IsChecked);
        chosen.Add("Date");
        Assert.True(Item(list, 3).IsChecked);
        Assert.Equal(["Apple", "Cherry", "Date"], list.CheckedIndices.Select(i => Fruits[i]));
    }

    [AvaloniaFact]
    public void Select_all_checks_and_unchecks_all_and_shows_the_state_and_counts()
    {
        var (window, list) = Show(l => l.ShowSelectAll = true);
        var all = list.GetVisualDescendants().OfType<CheckBox>().Single(c => c.Name == "PART_SelectAll");
        Assert.True(all.IsVisible);
        Assert.False(all.IsChecked);
        list.SetItemChecked(0, true);
        Assert.Null(all.IsChecked);
        Assert.Equal(string.Format(RiceStrings.CheckedListSelectAllCount, RiceStrings.CheckedListSelectAll, 1, 6), list.SelectAllText);
        Click(window, all);
        Assert.Equal(6, list.CheckedItems.Count);
        Assert.True(all.IsChecked);
        Click(window, all);
        Assert.Empty(list.CheckedItems);
        Assert.False(all.IsChecked);
    }

    [AvaloniaFact]
    public void The_filter_hides_items_and_select_all_checks_the_shown_ones_only()
    {
        var (window, list) = Show(l =>
        {
            l.ShowFilter = true;
            l.ShowSelectAll = true;
        });
        var filter = list.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "PART_Filter");
        Assert.True(filter.IsVisible);
        filter.Text = "e";
        Layout(window);
        Assert.Equal("e", list.FilterText);
        Assert.Equal(["Apple", "Cherry", "Date", "Elderberry"], list.ShownItems().Cast<string>());
        Assert.False(Item(list, 1).IsVisible);
        Assert.True(Item(list, 0).IsVisible);
        list.SetAllChecked(true);
        Assert.Equal(["Apple", "Cherry", "Date", "Elderberry"], list.CheckedItems.Cast<string>());
        Assert.False(list.IsItemChecked("Banana"));

        filter.Text = "zzz";
        Layout(window);
        Assert.Contains(":no-matches", list.Classes);
        Assert.True(list.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_NoMatches").IsVisible);

        filter.Text = "";
        Layout(window);
        Assert.All(Enumerable.Range(0, 6), i => Assert.True(Item(list, i).IsVisible));
        Assert.DoesNotContain(":no-matches", list.Classes);
    }

    [AvaloniaFact]
    public void A_removed_item_is_no_longer_checked()
    {
        var items = new ObservableCollection<string>(Fruits);
        var (_, list) = Show(l => l.ItemsSource = items);
        list.SetItemChecked("Cherry", true);
        list.SetItemChecked("Fig", true);
        items.Remove("Cherry");
        Assert.Equal(["Fig"], list.CheckedItems.Cast<string>());
    }
}
