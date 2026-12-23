using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Headless.Tests;

public class ShrinkPanelViewTests
{
    private static (Window Window, RiceShrinkPanel Panel, Button[] Buttons) Show(double width)
    {
        var icon = new Button { Content = "⟳" };
        RiceShrinkPanel.SetKeepsWidth(icon, true);
        var buttons = new[]
        {
            new Button { Content = "Run" },
            new Button { Content = "Rebuild the whole solution and every project in it" },
            new Button { Content = "Clean output", [ToolTip.TipProperty] = "Own tip" },
            icon,
        };
        var panel = new RiceShrinkPanel { Spacing = 4, HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left };
        panel.Children.AddRange(buttons);
        var window = new Window { Width = width, Height = 120, Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        return (window, panel, buttons);
    }

    [AvaloniaFact]
    public void Buttons_are_as_wide_as_their_text_when_they_fit()
    {
        var (window, panel, buttons) = Show(1600);
        Assert.All(buttons, b => Assert.False(RiceShrinkPanel.GetIsShrunk(b)));
        Assert.All(buttons, b => Assert.Equal(b.DesiredSize.Width, b.Bounds.Width, 1));
        Assert.True(buttons[0].Bounds.Width < buttons[1].Bounds.Width);
        Assert.Equal(buttons.Sum(b => b.Bounds.Width) + 3 * 4, panel.Bounds.Width, 1);
        Assert.Null(ToolTip.GetTip(buttons[1]));
        window.Close();
    }

    [AvaloniaFact]
    public void In_a_narrow_window_the_widest_give_way_first_cut_with_their_whole_text_in_a_tip()
    {
        var (wide, _, full) = Show(1600);
        var wanted = full.Select(b => b.Bounds.Width).ToArray();
        wide.Close();

        Assert.True(wanted[0] < 60 && wanted[2] > 70, string.Join(", ", wanted));
        var room = wanted[0] + wanted[3] + 3 * 4 + 2 * 60;
        var (window, panel, buttons) = Show(room);
        Assert.False(RiceShrinkPanel.GetIsShrunk(buttons[0])); // narrow enough already
        Assert.True(RiceShrinkPanel.GetIsShrunk(buttons[1]));
        Assert.True(RiceShrinkPanel.GetIsShrunk(buttons[2]));
        Assert.False(RiceShrinkPanel.GetIsShrunk(buttons[3])); // keeps its width
        Assert.Equal(wanted[0], buttons[0].Bounds.Width, 1);
        // one cap for the shrinking ones (a cut text may end a few pixels before it)
        Assert.InRange(Math.Abs(buttons[1].Bounds.Width - buttons[2].Bounds.Width), 0, 8);
        Assert.InRange(buttons[1].Bounds.Width, 48, 61);
        Assert.True(panel.Bounds.Width <= room + 0.5);
        Assert.Equal(TextTrimming.CharacterEllipsis, buttons[1].GetVisualDescendants().OfType<ContentPresenter>().First().TextTrimming);
        Assert.Equal("Rebuild the whole solution and every project in it", ToolTip.GetTip(buttons[1]));
        Assert.Equal("Own tip", ToolTip.GetTip(buttons[2])); // a tip of its own is kept

        // wide again: the tip given goes, the own one stays
        window.Width = 1600;
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Assert.False(RiceShrinkPanel.GetIsShrunk(buttons[1]));
        Assert.Null(ToolTip.GetTip(buttons[1]));
        Assert.Equal("Own tip", ToolTip.GetTip(buttons[2]));
        window.Close();
    }
}
