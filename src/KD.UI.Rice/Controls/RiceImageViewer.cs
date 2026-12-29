using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;

namespace KD.UI.Rice.Controls;

/// <summary>How a <see cref="RiceImageViewer"/> shows its image before the user zooms.</summary>
public enum RiceImageSizeMode
{
    /// <summary>At its own size, from the top left corner.</summary>
    Normal,
    /// <summary>Stretched to fill the viewer (the aspect ratio is lost).</summary>
    StretchImage,
    /// <summary>As large as fits, keeping the aspect ratio, in the middle (the default).</summary>
    Zoom,
    /// <summary>At its own size, in the middle.</summary>
    CenterImage,
}

/// <summary>
/// An image viewer that can zoom and pan: <see cref="SizeMode"/> picks how the image first
/// shows; the mouse wheel (or Ctrl + wheel, see <see cref="WheelZooms"/>) zooms around the pointer, dragging pans a
/// zoomed image, a double click switches between "fit" and the actual size. The tool bar (<see cref="ShowToolBar"/>)
/// and the keys do the same: + / − zoom, 0 fits, 1 shows the actual size, the arrows pan.
/// </summary>
[TemplatePart("PART_ZoomIn", typeof(Button))]
[TemplatePart("PART_ZoomOut", typeof(Button))]
[TemplatePart("PART_Fit", typeof(Button))]
[TemplatePart("PART_ActualSize", typeof(Button))]
[PseudoClasses(":empty", ":zoomed", ":pannable")]
public class RiceImageViewer : TemplatedControl
{
    public static readonly StyledProperty<IImage?> SourceProperty =
        AvaloniaProperty.Register<RiceImageViewer, IImage?>(nameof(Source));

    public static readonly StyledProperty<RiceImageSizeMode> SizeModeProperty =
        AvaloniaProperty.Register<RiceImageViewer, RiceImageSizeMode>(nameof(SizeMode), RiceImageSizeMode.Zoom);

    public static readonly StyledProperty<double> MinZoomProperty =
        AvaloniaProperty.Register<RiceImageViewer, double>(nameof(MinZoom), 0.05);

    public static readonly StyledProperty<double> MaxZoomProperty =
        AvaloniaProperty.Register<RiceImageViewer, double>(nameof(MaxZoom), 32);

    public static readonly StyledProperty<bool> ShowToolBarProperty =
        AvaloniaProperty.Register<RiceImageViewer, bool>(nameof(ShowToolBar), true);

    /// <summary>The wheel alone zooms (default); off, the wheel needs Ctrl, so the viewer can sit in a scrolling page.</summary>
    public static readonly StyledProperty<bool> WheelZoomsProperty =
        AvaloniaProperty.Register<RiceImageViewer, bool>(nameof(WheelZooms), true);

    /// <summary>A checkerboard behind the transparent parts of the image.</summary>
    public static readonly StyledProperty<bool> ShowCheckerboardProperty =
        AvaloniaProperty.Register<RiceImageViewer, bool>(nameof(ShowCheckerboard));

    /// <summary>From this zoom the pixels are drawn sharp (no smoothing), to see them. Default 4.</summary>
    public static readonly StyledProperty<double> PixelatedZoomProperty =
        AvaloniaProperty.Register<RiceImageViewer, double>(nameof(PixelatedZoom), 4);

    public static readonly DirectProperty<RiceImageViewer, double> ZoomProperty =
        AvaloniaProperty.RegisterDirect<RiceImageViewer, double>(nameof(Zoom), o => o.Zoom);

    public static readonly DirectProperty<RiceImageViewer, string> ZoomTextProperty =
        AvaloniaProperty.RegisterDirect<RiceImageViewer, string>(nameof(ZoomText), o => o.ZoomText);

    /// <summary>The steps of the zoom buttons and keys.</summary>
    private static readonly double[] s_steps = [0.05, 0.1, 0.125, 0.25, 0.33, 0.5, 0.67, 0.75, 1, 1.25, 1.5, 2, 3, 4, 6, 8, 12, 16, 24, 32];

    private const double PanStep = 40;

    // The user zoomed or panned: _zoom and _offset hold; otherwise they follow the size mode.
    private bool _manual;
    private double _zoom = 1;
    private Vector _offset;
    private double _shownZoom = 1;
    private string _zoomText = "100%";
    private Point? _panFrom;
    private Vector _panOffset;
    private Button? _zoomIn;
    private Button? _zoomOut;
    private Button? _fit;
    private Button? _actualSize;

    static RiceImageViewer()
    {
        AffectsRender<RiceImageViewer>(SourceProperty, SizeModeProperty, ShowCheckerboardProperty, PixelatedZoomProperty);
        FocusableProperty.OverrideDefaultValue<RiceImageViewer>(true);
        ClipToBoundsProperty.OverrideDefaultValue<RiceImageViewer>(true);
    }

    public IImage? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public RiceImageSizeMode SizeMode
    {
        get => GetValue(SizeModeProperty);
        set => SetValue(SizeModeProperty, value);
    }

    public double MinZoom
    {
        get => GetValue(MinZoomProperty);
        set => SetValue(MinZoomProperty, value);
    }

    public double MaxZoom
    {
        get => GetValue(MaxZoomProperty);
        set => SetValue(MaxZoomProperty, value);
    }

    public bool ShowToolBar
    {
        get => GetValue(ShowToolBarProperty);
        set => SetValue(ShowToolBarProperty, value);
    }

    /// <inheritdoc cref="WheelZoomsProperty"/>
    public bool WheelZooms
    {
        get => GetValue(WheelZoomsProperty);
        set => SetValue(WheelZoomsProperty, value);
    }

    /// <inheritdoc cref="ShowCheckerboardProperty"/>
    public bool ShowCheckerboard
    {
        get => GetValue(ShowCheckerboardProperty);
        set => SetValue(ShowCheckerboardProperty, value);
    }

    /// <inheritdoc cref="PixelatedZoomProperty"/>
    public double PixelatedZoom
    {
        get => GetValue(PixelatedZoomProperty);
        set => SetValue(PixelatedZoomProperty, value);
    }

    /// <summary>The zoom the image is shown at (1 is its own size). With <c>StretchImage</c> before a zoom: the horizontal one.</summary>
    public double Zoom
    {
        get => _shownZoom;
        private set
        {
            if (_shownZoom.Equals(value))
                return;
            // the text first, so a handler of the zoom's change reads the new one
            ZoomText = $"{Math.Round(value * 100):0}%";
            SetAndRaise(ZoomProperty, ref _shownZoom, value);
        }
    }

    /// <summary>The zoom as a percentage ("125%").</summary>
    public string ZoomText
    {
        get => _zoomText;
        private set => SetAndRaise(ZoomTextProperty, ref _zoomText, value);
    }

    /// <summary>The user zoomed or panned: the size mode no longer decides.</summary>
    public bool IsZoomed => _manual;

    /// <summary>The size of the image (in device independent pixels).</summary>
    public Size ImageSize => Source?.Size ?? default;

    /// <summary>Where the image is drawn, in the viewer.</summary>
    public Rect ImageRect
    {
        get
        {
            var image = ImageSize;
            var view = Bounds.Size;
            if (image.Width <= 0 || image.Height <= 0)
                return default;
            if (_manual)
                return new Rect(new Point(_offset.X, _offset.Y), image * _zoom);
            switch (SizeMode)
            {
                case RiceImageSizeMode.StretchImage:
                    return new Rect(view);
                case RiceImageSizeMode.Normal:
                    return new Rect(image);
                case RiceImageSizeMode.CenterImage:
                    return new Rect(new Point((view.Width - image.Width) / 2, (view.Height - image.Height) / 2), image);
                default:
                    var fit = FitZoom;
                    var size = image * fit;
                    return new Rect(new Point((view.Width - size.Width) / 2, (view.Height - size.Height) / 2), size);
            }
        }
    }

    /// <summary>The zoom at which the whole image just fits.</summary>
    public double FitZoom
    {
        get
        {
            var image = ImageSize;
            var view = Bounds.Size;
            if (image.Width <= 0 || image.Height <= 0 || view.Width <= 0 || view.Height <= 0)
                return 1;
            return Math.Min(view.Width / image.Width, view.Height / image.Height);
        }
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        foreach (var button in new[] { _zoomIn, _zoomOut, _fit, _actualSize })
        {
            if (button is not null)
                button.Click -= OnToolClick;
        }
        _zoomIn = e.NameScope.Find<Button>("PART_ZoomIn");
        _zoomOut = e.NameScope.Find<Button>("PART_ZoomOut");
        _fit = e.NameScope.Find<Button>("PART_Fit");
        _actualSize = e.NameScope.Find<Button>("PART_ActualSize");
        foreach (var button in new[] { _zoomIn, _zoomOut, _fit, _actualSize })
        {
            if (button is not null)
                button.Click += OnToolClick;
        }
        Update();
    }

    private void OnToolClick(object? sender, RoutedEventArgs e)
    {
        if (ReferenceEquals(sender, _zoomIn))
            ZoomIn();
        else if (ReferenceEquals(sender, _zoomOut))
            ZoomOut();
        else if (ReferenceEquals(sender, _fit))
            FitToView();
        else if (ReferenceEquals(sender, _actualSize))
            ActualSize();
        e.Handled = true;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SourceProperty || change.Property == SizeModeProperty)
        {
            // a new image or mode starts from the size mode again
            _manual = false;
            Update();
        }
        else if (change.Property == BoundsProperty)
        {
            if (_manual)
                _offset = Clamp(_offset, _zoom);
            Update();
        }
        else if (change.Property == MinZoomProperty || change.Property == MaxZoomProperty)
            Update();
    }

    private void Update()
    {
        var rect = ImageRect;
        Zoom = ImageSize.Width > 0 && rect.Width > 0 ? rect.Width / ImageSize.Width : 1;
        PseudoClasses.Set(":empty", Source is null);
        PseudoClasses.Set(":zoomed", _manual);
        PseudoClasses.Set(":pannable", CanPan);
        if (_zoomIn is not null)
            _zoomIn.IsEnabled = Source is not null && Zoom < MaxZoom - 1e-9;
        if (_zoomOut is not null)
            _zoomOut.IsEnabled = Source is not null && Zoom > MinZoom + 1e-9;
        if (_fit is not null)
            _fit.IsEnabled = Source is not null;
        if (_actualSize is not null)
            _actualSize.IsEnabled = Source is not null;
        Cursor = CanPan ? new Cursor(_panFrom is null ? StandardCursorType.Hand : StandardCursorType.SizeAll) : null;
        InvalidateVisual();
    }

    // The image is larger than the viewer in some direction.
    private bool CanPan
    {
        get
        {
            var rect = ImageRect;
            return Source is not null && (rect.Width > Bounds.Width + 0.5 || rect.Height > Bounds.Height + 0.5);
        }
    }

    // Keeps a zoomed image over the viewer: a larger side covers it, a smaller one stays in the middle.
    private Vector Clamp(Vector offset, double zoom)
    {
        var size = ImageSize * zoom;
        var view = Bounds.Size;
        double Axis(double value, double length, double viewLength) =>
            length <= viewLength ? (viewLength - length) / 2 : Math.Clamp(value, viewLength - length, 0);
        return new Vector(Axis(offset.X, size.Width, view.Width), Axis(offset.Y, size.Height, view.Height));
    }

    /// <summary>Zooms to a zoom (kept between <see cref="MinZoom"/> and <see cref="MaxZoom"/>), keeping the image point under <paramref name="at"/> (the middle by default) in place.</summary>
    public void ZoomTo(double zoom, Point? at = null)
    {
        if (Source is null)
            return;
        var rect = ImageRect;
        var from = ImageSize.Width > 0 ? rect.Width / ImageSize.Width : 1;
        zoom = Math.Clamp(zoom, MinZoom, MaxZoom);
        var point = at ?? new Point(Bounds.Width / 2, Bounds.Height / 2);
        // the image point under the pointer stays there
        var ratio = zoom / from;
        var offset = new Vector(point.X - (point.X - rect.X) * ratio, point.Y - (point.Y - rect.Y) * ratio);
        if (SizeMode == RiceImageSizeMode.StretchImage && !_manual)
        {
            // from a stretched image: zoom on the image at its fitting aspect
            var fit = FitZoom;
            ratio = zoom / fit;
            var fitted = ImageSize * fit;
            var origin = new Point((Bounds.Width - fitted.Width) / 2, (Bounds.Height - fitted.Height) / 2);
            offset = new Vector(point.X - (point.X - origin.X) * ratio, point.Y - (point.Y - origin.Y) * ratio);
        }
        _manual = true;
        _zoom = zoom;
        _offset = Clamp(offset, zoom);
        Update();
    }

    /// <summary>Zooms in to the next step.</summary>
    public void ZoomIn(Point? at = null) => ZoomTo(s_steps.FirstOrDefault(s => s > Zoom + 1e-6, MaxZoom), at);

    /// <summary>Zooms out to the previous step.</summary>
    public void ZoomOut(Point? at = null) => ZoomTo(s_steps.LastOrDefault(s => s < Zoom - 1e-6, MinZoom), at);

    /// <summary>Fits the whole image into the viewer, in the middle.</summary>
    public void FitToView()
    {
        if (Source is null)
            return;
        _manual = true;
        _zoom = Math.Clamp(FitZoom, MinZoom, MaxZoom);
        _offset = Clamp(default, _zoom);
        Update();
    }

    /// <summary>Shows the image at its own size (zoom 1), in the middle.</summary>
    public void ActualSize() => ZoomTo(1);

    /// <summary>Goes back to the <see cref="SizeMode"/>.</summary>
    public void Reset()
    {
        _manual = false;
        Update();
    }

    /// <summary>Moves a zoomed image by a distance (kept over the viewer).</summary>
    public void PanBy(Vector delta)
    {
        if (!CanPan)
            return;
        var rect = ImageRect;
        _manual = true;
        _zoom = ImageSize.Width > 0 ? rect.Width / ImageSize.Width : 1;
        _offset = Clamp(new Vector(rect.X, rect.Y) + delta, _zoom);
        Update();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Handled || Source is null || e.Delta.Y == 0)
            return;
        if (!WheelZooms && !e.KeyModifiers.HasFlag(KeyModifiers.Control))
            return;
        // a smooth zoom: 15% per notch
        ZoomTo(Zoom * Math.Pow(1.15, e.Delta.Y), e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || e.Source is Visual source && source != this && source.FindAncestorOfType<Button>(includeSelf: true) is not null)
            return;
        Focus(NavigationMethod.Pointer);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || Source is null)
            return;
        if (e.ClickCount >= 2 && e.ClickCount % 2 == 0)
        {
            // fit <-> actual size (every second click of a quick row)
            if (Math.Abs(Zoom - 1) < 1e-6 && FitZoom < 1)
                FitToView();
            else if (Math.Abs(Zoom - 1) < 1e-6)
                Reset();
            else
                ZoomTo(1, e.GetPosition(this));
            e.Handled = true;
            return;
        }
        if (!CanPan)
            return;
        _panFrom = e.GetPosition(this);
        _panOffset = ImageRect.Position;
        e.Pointer.Capture(this);
        Update();
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_panFrom is not { } from)
            return;
        var point = e.GetPosition(this);
        var rect = ImageRect;
        _manual = true;
        _zoom = ImageSize.Width > 0 ? rect.Width / ImageSize.Width : 1;
        _offset = Clamp(_panOffset + (point - from), _zoom);
        Update();
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_panFrom is null)
            return;
        _panFrom = null;
        e.Pointer.Capture(null);
        Update();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _panFrom = null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || Source is null)
            return;
        switch (e.Key)
        {
            case Key.Add or Key.OemPlus:
                ZoomIn();
                break;
            case Key.Subtract or Key.OemMinus:
                ZoomOut();
                break;
            case Key.D0 or Key.NumPad0:
                FitToView();
                break;
            case Key.D1 or Key.NumPad1:
                ActualSize();
                break;
            case Key.Left:
                PanBy(new Vector(PanStep, 0));
                break;
            case Key.Right:
                PanBy(new Vector(-PanStep, 0));
                break;
            case Key.Up:
                PanBy(new Vector(0, PanStep));
                break;
            case Key.Down:
                PanBy(new Vector(0, -PanStep));
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        // the background here, under the image (the template only draws the tool bar over it); also what the pointer hits
        context.FillRectangle(Background ?? Brushes.Transparent, new Rect(Bounds.Size));
        if (Source is not { } source)
            return;
        var rect = ImageRect;
        if (rect.Width <= 0 || rect.Height <= 0)
            return;
        if (ShowCheckerboard)
            DrawCheckerboard(context, rect.Intersect(new Rect(Bounds.Size)));
        var mode = Zoom >= PixelatedZoom ? BitmapInterpolationMode.None : BitmapInterpolationMode.HighQuality;
        using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = mode }))
            context.DrawImage(source, new Rect(source.Size), rect);
    }

    private static void DrawCheckerboard(DrawingContext context, Rect area)
    {
        const double cell = 8;
        context.FillRectangle(Brushes.White, area);
        var gray = new SolidColorBrush(Color.FromRgb(0xE4, 0xE4, 0xE4));
        using (context.PushClip(area))
        {
            var startX = Math.Floor(area.X / cell) * cell;
            var startY = Math.Floor(area.Y / cell) * cell;
            for (var y = startY; y < area.Bottom; y += cell)
            {
                for (var x = startX; x < area.Right; x += cell)
                {
                    if (((int)(x / cell) + (int)(y / cell)) % 2 == 0)
                        context.FillRectangle(gray, new Rect(x, y, cell, cell));
                }
            }
        }
    }
}
