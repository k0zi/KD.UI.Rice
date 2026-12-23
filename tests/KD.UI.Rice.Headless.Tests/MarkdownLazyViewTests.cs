using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls.Markdowns;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>A long document makes only the blocks near the view; scrolling, a find and an anchor make the rest.</summary>
public class MarkdownLazyViewTests
{
    private static string LongDocument()
    {
        var text = new StringBuilder();
        for (var i = 1; i <= 150; i++)
            text.Append($"## Section {i}\n\nParagraph {i} of the long document, with some words in it.\n\n");
        text.Append("Last needle here.\n");
        return text.ToString();
    }

    private static void Settle(Window window)
    {
        for (var i = 0; i < 6; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
    }

    [AvaloniaFact]
    public void A_long_document_makes_its_blocks_as_they_scroll_into_view()
    {
        var view = new MarkdownView { Markdown = LongDocument() };
        var window = new Window { Width = 600, Height = 500, Content = view };
        window.Show();
        Settle(window);

        var total = view.Document!.Blocks.Count;
        Assert.Equal(301, total);
        var first = view.RealizedBlockCount;
        Assert.InRange(first, 4, total / 3);
        var scroller = view.GetVisualDescendants().OfType<ScrollViewer>().First();
        Assert.True(scroller.Extent.Height > scroller.Viewport.Height * 10); // the rest has room of its guessed height

        scroller.Offset = new Vector(0, scroller.Offset.Y + scroller.Viewport.Height * 3);
        Settle(window);
        Assert.True(view.RealizedBlockCount > first);
        Assert.True(view.RealizedBlockCount < total);

        // a heading far below: the blocks up to it are made, and it is scrolled to
        Assert.True(view.ScrollToHeading("section-120"));
        Settle(window);
        Assert.InRange(view.RealizedBlockCount, 239, total - 1);
        Assert.True(scroller.Offset.Y > scroller.Viewport.Height * 10);

        // a find counts every place: everything is made
        view.HighlightText = "needle";
        Settle(window);
        Assert.Equal(total, view.RealizedBlockCount);
        Assert.Equal(1, view.HighlightCount);
        window.Close();
    }

    [AvaloniaFact]
    public void A_short_document_is_made_whole_at_once()
    {
        var view = new MarkdownView { Markdown = "# Title\n\nText\n\n- a\n- b\n" };
        var window = new Window { Width = 600, Height = 500, Content = view };
        window.Show();
        Settle(window);
        Assert.Equal(3, view.RealizedBlockCount);
        Assert.Empty(view.GetVisualDescendants().OfType<MarkdownLazyPanel>());
        window.Close();
    }
}
