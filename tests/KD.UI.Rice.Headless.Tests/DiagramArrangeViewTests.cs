using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls.Markdowns;
using KD.UI.Rice.Controls.Uml;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>Boxes of a diagram put by hand: dragged with the mouse, moved with Alt + arrows, kept and forgotten.</summary>
public class DiagramArrangeViewTests
{
    private const string Source = """
        classDiagram
            Order --> Customer
            Order --> Item
        """;

    private static (Window Window, MermaidView View, UmlDiagramCanvas Canvas) Show(bool arrange)
    {
        var view = new MermaidView { Source = Source, ShowZoomControls = false, IsArrangeEnabled = arrange, ShowGrid = false };
        var window = new Window { Width = 700, Height = 500, Content = view };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var canvas = view.GetVisualDescendants().OfType<UmlDiagramCanvas>().Single();
        return (window, view, canvas);
    }

    /// <summary>The middle of a box in window coordinates.</summary>
    private static Point CenterOf(Window window, UmlDiagramCanvas canvas, string id)
    {
        var item = canvas.SceneItems.Single(i => i.NodeId == id);
        var zoom = canvas.Zoom;
        var local = new Point(item.Bounds.Center.X * zoom + canvas.ViewOffset.X, item.Bounds.Center.Y * zoom + canvas.ViewOffset.Y);
        return canvas.TranslatePoint(local, window)!.Value;
    }

    [AvaloniaFact]
    public void A_dragged_box_stays_where_it_is_dropped_and_the_others_stay_put()
    {
        var (window, view, canvas) = Show(arrange: true);
        var before = canvas.CurrentNodePositions;
        Assert.Equal(["Customer", "Item", "Order"], before.Keys.Order());
        UmlNodeMovedEventArgs? moved = null;
        view.NodeMoved += (_, e) => moved = e;

        var start = CenterOf(window, canvas, "Item");
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + new Vector(20, 10));
        window.MouseMove(start + new Vector(60 * canvas.Zoom, 30 * canvas.Zoom));
        window.MouseUp(start + new Vector(60 * canvas.Zoom, 30 * canvas.Zoom), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        var positions = view.NodePositions!;
        Assert.Equal(before["Item"] + new Vector(60, 30), positions["Item"]);
        Assert.Equal(before["Order"], positions["Order"]); // the rest is kept where it was
        Assert.Equal(before["Customer"], positions["Customer"]);
        Assert.Equal(("Item", before["Item"] + new Vector(60, 30)), (moved!.Id, moved.Position));
        Assert.Equal("Item", Assert.IsType<UmlElement>(view.SelectedElement).Id);

        // Alt + arrow moves the selected box a step, Alt + Shift one pixel
        canvas.Focus();
        window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.Alt);
        window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.Alt | RawInputModifiers.Shift);
        Assert.Equal(before["Item"] + new Vector(72, 31), view.NodePositions!["Item"]);

        // a kept arrangement given back lays out the same; forgotten, the layout is automatic again
        view.ResetArrangement();
        Dispatcher.UIThread.RunJobs();
        Assert.Null(view.NodePositions);
        Assert.Equal(before["Item"], canvas.CurrentNodePositions["Item"]);
        view.NodePositions = positions;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(positions["Item"], canvas.CurrentNodePositions["Item"]);
        window.Close();
    }

    [AvaloniaFact]
    public void Without_arranging_a_drag_pans_and_moves_no_box()
    {
        var (window, view, canvas) = Show(arrange: false);
        var before = canvas.CurrentNodePositions;
        var offset = canvas.ViewOffset;
        var start = CenterOf(window, canvas, "Item");
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + new Vector(40, 20));
        window.MouseUp(start + new Vector(40, 20), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Null(view.NodePositions);
        Assert.Equal(before, canvas.CurrentNodePositions);
        Assert.Equal(offset + new Vector(40, 20), canvas.ViewOffset);
        window.Close();
    }
}
