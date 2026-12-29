using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>Two panels and a splitter: dragging, keys, fixed panels, minimum sizes and collapsing.</summary>
public class SplitContainerViewTests
{
    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, RiceSplitContainer Split, Border Left, Border Right) Show(Action<RiceSplitContainer>? setup = null, double width = 606)
    {
        var left = new Border();
        var right = new Border();
        var split = new RiceSplitContainer { Panel1 = left, Panel2 = right };
        setup?.Invoke(split);
        var window = new Window { Width = width, Height = 300, Content = split };
        window.Show();
        Layout(window);
        return (window, split, left, right);
    }

    private static RiceSplitter Splitter(RiceSplitContainer split) =>
        split.GetVisualDescendants().OfType<RiceSplitter>().Single();

    private static Point Center(Visual visual, Window window) =>
        visual.TranslatePoint(new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2), window)!.Value;

    [AvaloniaFact]
    public void The_panels_share_the_room_half_and_half_by_default()
    {
        var (_, split, left, right) = Show();
        Assert.Equal(300, left.Bounds.Width);
        Assert.Equal(300, right.Bounds.Width);
        Assert.Equal(306, right.TranslatePoint(default, split)!.Value.X);
        Assert.Equal(300, split.SplitterDistance);
        Assert.Equal(0.5, split.SplitterRatio);
    }

    [AvaloniaFact]
    public void Dragging_the_splitter_moves_it_between_the_minimum_sizes()
    {
        var (window, split, left, right) = Show(s => s.Panel2MinSize = 100);
        var moved = 0;
        split.SplitterMoved += (_, _) => moved++;
        var start = Center(Splitter(split), window);
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + new Point(-120, 0), RawInputModifiers.LeftMouseButton);
        Layout(window);
        Assert.Equal(180, left.Bounds.Width);
        Assert.Equal(420, right.Bounds.Width);
        window.MouseMove(start + new Point(500, 0), RawInputModifiers.LeftMouseButton);
        window.MouseUp(start + new Point(500, 0), MouseButton.Left);
        Layout(window);
        Assert.Equal(100, right.Bounds.Width);
        Assert.Equal(500, split.SplitterDistance);
        Assert.True(moved >= 2);
    }

    [AvaloniaFact]
    public void The_arrow_keys_move_a_focused_splitter()
    {
        var (window, split, left, _) = Show(s => s.SplitterIncrement = 20);
        Splitter(split).Focus();
        window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        Layout(window);
        Assert.Equal(320, left.Bounds.Width);
        window.KeyPress(Key.Home, RawInputModifiers.None, PhysicalKey.Home, null);
        Layout(window);
        Assert.Equal(split.Panel1MinSize, left.Bounds.Width);
    }

    [AvaloniaFact]
    public void A_resize_keeps_the_ratio_or_the_fixed_panel()
    {
        var (window, split, left, right) = Show();
        window.Width = 1006;
        Layout(window);
        Assert.Equal(500, left.Bounds.Width);

        split.FixedPanel = RiceFixedPanel.Panel1;
        split.SplitterDistance = 200;
        Layout(window);
        window.Width = 606;
        Layout(window);
        Assert.Equal(200, left.Bounds.Width);

        split.FixedPanel = RiceFixedPanel.Panel2;
        window.Width = 806;
        Layout(window);
        Assert.Equal(400, right.Bounds.Width);
        Assert.Equal(400, left.Bounds.Width);
    }

    [AvaloniaFact]
    public void The_ratio_can_be_bound_and_is_restored()
    {
        var (_, split, left, _) = Show(s => s.SplitterRatio = 0.25);
        Assert.Equal(150, left.Bounds.Width);
        Assert.Equal(150, split.SplitterDistance);
    }

    [AvaloniaFact]
    public void The_button_collapses_a_panel_and_brings_it_back()
    {
        var (window, split, left, right) = Show(s => s.CollapsiblePanel = RiceCollapsiblePanel.Panel1);
        var button = Splitter(split).GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_CollapseButton");
        Assert.True(button.IsEffectivelyVisible);
        Assert.Contains(":toward-start", Splitter(split).Classes);
        var at = Center(button, window);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Layout(window);
        Assert.True(split.IsPanel1Collapsed);
        Assert.False(left.IsEffectivelyVisible);
        Assert.Equal(600, right.Bounds.Width);
        Assert.DoesNotContain(":toward-start", Splitter(split).Classes);

        split.IsPanel1Collapsed = false;
        Layout(window);
        Assert.Equal(300, left.Bounds.Width);
    }

    [AvaloniaFact]
    public void A_collapsed_panel_without_a_button_hides_the_splitter()
    {
        var (window, split, left, right) = Show(s => s.Orientation = Orientation.Vertical);
        Assert.Equal(147, left.Bounds.Height);
        Assert.Equal(606, left.Bounds.Width);
        split.IsPanel2Collapsed = true;
        Layout(window);
        Assert.Equal(300, left.Bounds.Height);
        Assert.False(Splitter(split).IsVisible);
        Assert.False(right.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void A_fixed_splitter_does_not_move()
    {
        var (window, split, left, _) = Show(s => s.IsSplitterFixed = true);
        var start = Center(Splitter(split), window);
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + new Point(-100, 0), RawInputModifiers.LeftMouseButton);
        window.MouseUp(start + new Point(-100, 0), MouseButton.Left);
        Layout(window);
        Assert.Equal(300, left.Bounds.Width);
    }
}
