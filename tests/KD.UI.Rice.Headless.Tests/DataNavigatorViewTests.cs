using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>The data navigator: moving through a list, the position box, adding and deleting.</summary>
public class DataNavigatorViewTests
{
    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, RiceDataNavigator Navigator, ObservableCollection<string> Items, ListBox List) Show()
    {
        var items = new ObservableCollection<string> { "Anna", "Béla", "Cecília", "Dénes", "Edit" };
        var list = new ListBox { ItemsSource = items };
        var navigator = new RiceDataNavigator { Source = items, NewItemFactory = () => "New" };
        // the navigator and the list follow each other
        navigator.Bind(RiceDataNavigator.CurrentItemProperty, new Avalonia.Data.Binding(nameof(ListBox.SelectedItem)) { Source = list, Mode = Avalonia.Data.BindingMode.TwoWay });
        var window = new Window { Width = 700, Height = 400, Content = new DockPanel { Children = { navigator, list } } };
        DockPanel.SetDock(navigator, Dock.Top);
        window.Show();
        Layout(window);
        return (window, navigator, items, list);
    }

    private static Control Part(RiceDataNavigator navigator, string name) =>
        navigator.GetVisualDescendants().OfType<Control>().First(c => c.Name == name);

    private static void Click(Window window, Visual target)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Layout(window);
    }

    [AvaloniaFact]
    public void It_starts_on_the_first_item_and_moves_with_the_buttons()
    {
        var (window, navigator, _, list) = Show();
        Assert.Equal(0, navigator.Position);
        Assert.Equal("Anna", list.SelectedItem);
        Assert.Equal("1", ((TextBox)Part(navigator, "PART_Position")).Text);
        Assert.Equal("of 5", ((TextBlock)Part(navigator, "PART_Count")).Text);
        Assert.False(Part(navigator, "PART_First").IsEffectivelyEnabled);
        Click(window, Part(navigator, "PART_Next"));
        Assert.Equal("Béla", list.SelectedItem);
        Click(window, Part(navigator, "PART_Last"));
        Assert.Equal(4, navigator.Position);
        Assert.False(Part(navigator, "PART_Next").IsEffectivelyEnabled);
        Click(window, Part(navigator, "PART_Previous"));
        Assert.Equal("Dénes", navigator.CurrentItem);
        Click(window, Part(navigator, "PART_First"));
        Assert.Equal("Anna", navigator.CurrentItem);
    }

    [AvaloniaFact]
    public void The_list_selection_moves_the_navigator()
    {
        var (_, navigator, _, list) = Show();
        list.SelectedIndex = 3;
        Assert.Equal(3, navigator.Position);
        Assert.Equal("4", ((TextBox)Part(navigator, "PART_Position")).Text);
    }

    [AvaloniaFact]
    public void A_typed_position_goes_there()
    {
        var (window, navigator, _, _) = Show();
        var box = (TextBox)Part(navigator, "PART_Position");
        box.Focus();
        box.Text = "3";
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Assert.Equal("Cecília", navigator.CurrentItem);
        box.Text = "99";
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Assert.Equal(4, navigator.Position);
        box.Text = "x";
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Assert.Equal("5", box.Text);
    }

    [AvaloniaFact]
    public void Add_new_and_delete_change_the_list()
    {
        var (window, navigator, items, _) = Show();
        Click(window, Part(navigator, "PART_AddNew"));
        Assert.Equal(6, items.Count);
        Assert.Equal("New", navigator.CurrentItem);
        Assert.Equal(5, navigator.Position);
        Assert.Equal("of 6", ((TextBlock)Part(navigator, "PART_Count")).Text);

        navigator.Position = 1;
        var cancel = true;
        navigator.Deleting += (_, e) => e.Cancel = cancel;
        Click(window, Part(navigator, "PART_Delete"));
        Assert.Contains("Béla", items);
        cancel = false;
        Click(window, Part(navigator, "PART_Delete"));
        Assert.DoesNotContain("Béla", items);
        Assert.Equal("Cecília", navigator.CurrentItem); // the next one takes its place
        Assert.Equal(1, navigator.Position);
    }

    [AvaloniaFact]
    public void Changes_of_the_list_keep_the_current_item()
    {
        var (_, navigator, items, _) = Show();
        navigator.Position = 2;
        items.Insert(0, "Aladár");
        Assert.Equal("Cecília", navigator.CurrentItem);
        Assert.Equal(3, navigator.Position);
        items.Clear();
        Assert.Equal(-1, navigator.Position);
        Assert.Null(navigator.CurrentItem);
        Assert.Equal("0", ((TextBox)Part(navigator, "PART_Position")).Text);
        Assert.False(Part(navigator, "PART_Delete").IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void A_read_only_source_has_no_add_and_delete()
    {
        var navigator = new RiceDataNavigator { Source = new[] { 1, 2, 3 }, ShowDelete = false };
        var window = new Window { Width = 700, Height = 200, Content = navigator };
        window.Show();
        Layout(window);
        Assert.Equal(1, navigator.CurrentItem);
        Assert.False(Part(navigator, "PART_AddNew").IsEffectivelyEnabled);
        Assert.False(Part(navigator, "PART_Delete").IsVisible);
        Assert.False(navigator.AddNew());
    }
}
