using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls.Markdowns;

namespace KD.UI.Rice.Headless.Tests;

public class MarkdownDetailsViewTests
{
    [AvaloniaFact]
    public void A_details_element_shows_its_summary_and_opens_and_closes_its_content()
    {
        var view = new MarkdownView { Markdown = "<details>\n<summary>More</summary>\n\nHidden **text**\n\n</details>\n\n<details open><summary>Open</summary>Shown</details>\n" };
        var window = new Window { Width = 500, Height = 400, Content = view };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var toggles = view.GetVisualDescendants().OfType<ToggleButton>().Where(t => t.Classes.Contains("rice-markdown-summary")).ToList();
        Assert.Equal(2, toggles.Count);
        bool Visible(string text) => view.GetVisualDescendants().OfType<TextBlock>()
            .Any(t => (t.Inlines?.Text ?? t.Text)?.Contains(text, StringComparison.Ordinal) == true && t.IsEffectivelyVisible);

        Assert.True(Visible("More"));
        Assert.False(Visible("Hidden"));
        Assert.True(Visible("Shown")); // open at first
        toggles[0].IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(Visible("Hidden"));
        toggles[0].IsChecked = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(Visible("Hidden"));
        Assert.Equal("More", global::Avalonia.Automation.AutomationProperties.GetName(toggles[0]));
        window.Close();
    }
}
