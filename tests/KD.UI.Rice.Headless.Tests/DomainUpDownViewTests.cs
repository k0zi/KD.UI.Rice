using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>Stepping through a list of texts: buttons, keys, wrapping, typing and sorting.</summary>
public class DomainUpDownViewTests
{
    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, RiceDomainUpDown UpDown) Show(Action<RiceDomainUpDown>? setup = null)
    {
        var upDown = new RiceDomainUpDown();
        foreach (var size in new[] { "Small", "Medium", "Large", "Extra large" })
            upDown.Items.Add(size);
        setup?.Invoke(upDown);
        var window = new Window { Width = 400, Height = 300, Content = new StackPanel { Children = { upDown, new Button() } } };
        window.Show();
        Layout(window);
        return (window, upDown);
    }

    private static TextBox Box(RiceDomainUpDown upDown) => upDown.GetVisualDescendants().OfType<TextBox>().Single();

    private static RepeatButton SpinButton(RiceDomainUpDown upDown, string name) =>
        upDown.GetVisualDescendants().OfType<RepeatButton>().Single(b => b.Name == name);

    private static void Click(Window window, Visual target)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Layout(window);
    }

    [AvaloniaFact]
    public void The_down_button_goes_to_the_next_item_and_up_to_the_previous()
    {
        var (window, upDown) = Show(u => u.SelectedIndex = 1);
        Assert.Equal("Medium", Box(upDown).Text);
        Assert.Equal("Medium", upDown.Text);
        Click(window, SpinButton(upDown, "PART_DecreaseButton"));
        Assert.Equal("Large", upDown.SelectedItem);
        Assert.Equal(2, upDown.SelectedIndex);
        Click(window, SpinButton(upDown, "PART_IncreaseButton"));
        Click(window, SpinButton(upDown, "PART_IncreaseButton"));
        Assert.Equal("Small", upDown.SelectedItem);
        // no wrap: the first item stops it
        Assert.False(SpinButton(upDown, "PART_IncreaseButton").IsEffectivelyEnabled);
        Click(window, SpinButton(upDown, "PART_IncreaseButton"));
        Assert.Equal("Small", Box(upDown).Text);
    }

    [AvaloniaFact]
    public void The_keys_step_and_wrap_goes_round()
    {
        var (window, upDown) = Show(u => u.Wrap = true);
        Box(upDown).Focus();
        var changes = 0;
        upDown.SelectedItemChanged += (_, _) => changes++;
        window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
        Assert.Equal("Small", upDown.SelectedItem); // from no item: the first
        window.KeyPress(Key.Up, RawInputModifiers.None, PhysicalKey.ArrowUp, null);
        Assert.Equal("Extra large", upDown.SelectedItem);
        window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
        Assert.Equal("Small", upDown.SelectedItem);
        Assert.Equal(3, changes);
    }

    [AvaloniaFact]
    public void A_typed_text_selects_its_item_or_stays_alone()
    {
        var (window, upDown) = Show();
        var box = Box(upDown);
        box.Focus();
        window.KeyTextInput("large");
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Layout(window);
        Assert.Equal("Large", upDown.SelectedItem);
        Assert.Equal("Large", box.Text);

        box.SelectAll();
        window.KeyTextInput("Huge");
        // the focus leaves: the text stays, with no item
        window.GetVisualDescendants().OfType<Button>().First(b => b is not RepeatButton && b.FindAncestorOfType<RiceDomainUpDown>() is null).Focus();
        Layout(window);
        Assert.Equal(-1, upDown.SelectedIndex);
        Assert.Null(upDown.SelectedItem);
        Assert.Equal("Huge", upDown.Text);
        // stepping from a free text goes to the first item
        upDown.Step(1);
        Assert.Equal("Small", upDown.Text);
    }

    [AvaloniaFact]
    public void Read_only_letters_find_the_items()
    {
        var (window, upDown) = Show(u => u.IsReadOnly = true);
        Box(upDown).Focus();
        window.KeyTextInput("m");
        Assert.Equal("Medium", upDown.SelectedItem);
        window.KeyTextInput("e");
        Assert.Equal("Medium", upDown.SelectedItem); // "me"
        upDown.SelectedIndex = 0;
        // "mee" matches nothing: the last letter alone finds the next item
        window.KeyTextInput("e");
        Assert.Equal("Extra large", upDown.SelectedItem);
        Assert.Equal("Extra large", Box(upDown).Text);
    }

    [AvaloniaFact]
    public void A_bound_source_is_sorted_and_followed()
    {
        var sizes = new ObservableCollection<string> { "M", "XL", "S", "L" };
        var (window, upDown) = Show(u =>
        {
            u.Items.Clear();
            u.ItemsSource = sizes;
            u.IsSorted = true;
            u.SelectedItem = "S";
        });
        Assert.Equal(["L", "M", "S", "XL"], upDown.ShownItems);
        Assert.Equal(2, upDown.SelectedIndex);
        sizes.Add("A");
        Layout(window);
        Assert.Equal("S", upDown.SelectedItem);
        Assert.Equal(3, upDown.SelectedIndex);
        sizes.Remove("S");
        Assert.Equal(-1, upDown.SelectedIndex);
        upDown.Text = "xl";
        Assert.Equal("XL", upDown.SelectedItem);
        Assert.Equal("XL", Box(upDown).Text);
    }
}
