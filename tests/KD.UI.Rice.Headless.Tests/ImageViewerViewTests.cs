using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>The image viewer: size modes, zoom around the pointer, panning, the tool bar and the keys.</summary>
public class ImageViewerViewTests
{
    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    // a 200 × 100 image in a 400 × 400 viewer
    private static (Window Window, RiceImageViewer Viewer) Show(Action<RiceImageViewer>? setup = null)
    {
        var bitmap = new WriteableBitmap(new PixelSize(200, 100), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        var viewer = new RiceImageViewer { Source = bitmap };
        setup?.Invoke(viewer);
        var window = new Window { Width = 400, Height = 400, Content = viewer };
        window.Show();
        Layout(window);
        return (window, viewer);
    }

    private static void Click(Window window, Visual target)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Layout(window);
    }

    [AvaloniaFact]
    public void The_size_modes_place_the_image()
    {
        var (window, viewer) = Show();
        Assert.Equal(new Rect(0, 100, 400, 200), viewer.ImageRect); // Zoom: fits, in the middle
        Assert.Equal(2, viewer.Zoom);
        Assert.Equal("200%", viewer.ZoomText);
        viewer.SizeMode = RiceImageSizeMode.Normal;
        Assert.Equal(new Rect(0, 0, 200, 100), viewer.ImageRect);
        viewer.SizeMode = RiceImageSizeMode.CenterImage;
        Assert.Equal(new Rect(100, 150, 200, 100), viewer.ImageRect);
        viewer.SizeMode = RiceImageSizeMode.StretchImage;
        Assert.Equal(new Rect(0, 0, 400, 400), viewer.ImageRect);
        Layout(window);
    }

    [AvaloniaFact]
    public void The_wheel_zooms_around_the_pointer()
    {
        var (window, viewer) = Show();
        // the image point under (100, 150) is (50, 25) at zoom 2
        window.MouseWheel(new Point(100, 150), new Vector(0, 5));
        Layout(window);
        Assert.True(viewer.IsZoomed);
        var zoom = viewer.Zoom;
        Assert.Equal(2 * Math.Pow(1.15, 5), zoom, 3);
        var rect = viewer.ImageRect;
        // the same image point is still under the pointer, unless the edges were kept over the viewer
        Assert.Equal(0, rect.Y > 0 ? 0 : Math.Round(100 - (rect.X + 50 * zoom), 3));
        Assert.Contains(":pannable", viewer.Classes);
    }

    [AvaloniaFact]
    public void A_zoomed_image_is_panned_and_kept_over_the_viewer()
    {
        var (window, viewer) = Show();
        viewer.ZoomTo(4); // 800 × 400: covers the viewer
        Assert.Equal(new Rect(-200, 0, 800, 400), viewer.ImageRect);
        window.MouseDown(new Point(200, 200), MouseButton.Left);
        window.MouseMove(new Point(300, 250), RawInputModifiers.LeftMouseButton);
        window.MouseUp(new Point(300, 250), MouseButton.Left);
        Layout(window);
        Assert.Equal(new Rect(-100, 0, 800, 400), viewer.ImageRect); // no room up or down
        // somewhere else, not to make a double click
        window.MouseDown(new Point(60, 300), MouseButton.Left);
        window.MouseMove(new Point(360, 300), RawInputModifiers.LeftMouseButton);
        window.MouseUp(new Point(360, 300), MouseButton.Left);
        Layout(window);
        Assert.Equal(0, viewer.ImageRect.X); // the left edge stops it
    }

    [AvaloniaFact]
    public void The_tool_bar_zooms_in_steps_fits_and_shows_the_actual_size()
    {
        var (window, viewer) = Show();
        Button Tool(string name) => viewer.GetVisualDescendants().OfType<Button>().Single(b => b.Name == name);
        Click(window, Tool("PART_ZoomIn"));
        Assert.Equal(3, viewer.Zoom);
        Click(window, Tool("PART_ZoomOut"));
        Click(window, Tool("PART_ZoomOut"));
        Assert.Equal(1.5, viewer.Zoom);
        Click(window, Tool("PART_ActualSize"));
        Assert.Equal(new Rect(100, 150, 200, 100), viewer.ImageRect);
        Click(window, Tool("PART_Fit"));
        Assert.Equal(new Rect(0, 100, 400, 200), viewer.ImageRect);
        Assert.Equal("200%", viewer.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_ZoomText").Text);
    }

    [AvaloniaFact]
    public void The_keys_zoom_and_pan()
    {
        var (window, viewer) = Show();
        viewer.Focus();
        window.KeyPress(Key.Add, RawInputModifiers.None, PhysicalKey.NumPadAdd, "+");
        Assert.Equal(3, viewer.Zoom);
        window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
        Assert.Equal(-100 + 40, viewer.ImageRect.X);
        window.KeyPress(Key.D1, RawInputModifiers.None, PhysicalKey.Digit1, "1");
        Assert.Equal(1, viewer.Zoom);
        window.KeyPress(Key.D0, RawInputModifiers.None, PhysicalKey.Digit0, "0");
        Assert.Equal(2, viewer.Zoom);
    }

    [AvaloniaFact]
    public void A_double_click_switches_between_fit_and_the_actual_size()
    {
        var (window, viewer) = Show(v => v.SizeMode = RiceImageSizeMode.CenterImage);
        void DoubleClick()
        {
            var at = new Point(200, 200);
            window.MouseDown(at, MouseButton.Left);
            window.MouseUp(at, MouseButton.Left);
            window.MouseDown(at, MouseButton.Left);
            window.MouseUp(at, MouseButton.Left);
            Layout(window);
        }
        Assert.Equal(1, viewer.Zoom);
        DoubleClick();
        Assert.False(viewer.IsZoomed); // at its own size: back to the size mode
        viewer.ZoomTo(3);
        DoubleClick();
        Assert.Equal(1, viewer.Zoom);
    }

    [AvaloniaFact]
    public void Without_wheel_zoom_the_wheel_needs_ctrl_and_a_new_image_starts_over()
    {
        var (window, viewer) = Show(v => v.WheelZooms = false);
        window.MouseWheel(new Point(200, 200), new Vector(0, 1));
        Assert.False(viewer.IsZoomed);
        window.MouseWheel(new Point(200, 200), new Vector(0, 1), RawInputModifiers.Control);
        Assert.True(viewer.IsZoomed);
        viewer.Source = new WriteableBitmap(new PixelSize(100, 100), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        Assert.False(viewer.IsZoomed);
        Assert.Equal(4, viewer.Zoom);
        viewer.Source = null;
        Layout(window);
        Assert.Contains(":empty", viewer.Classes);
    }
}
