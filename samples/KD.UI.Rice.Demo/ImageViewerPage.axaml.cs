using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Demo;

public partial class ImageViewerPage : UserControl
{
    private readonly IImage _icon;
    private readonly IImage _pixelArt;

    public ImageViewerPage()
    {
        InitializeComponent();

        _icon = new Bitmap(AssetLoader.Open(new Uri("avares://KD.UI.Rice.Demo/Assets/icon.png")));
        _pixelArt = PixelArt();
        Viewer.Source = _icon;

        SizeModes.SelectionChanged += (_, _) => Viewer.SizeMode = SizeModes.SelectedIndex switch
        {
            0 => RiceImageSizeMode.Normal,
            1 => RiceImageSizeMode.StretchImage,
            3 => RiceImageSizeMode.CenterImage,
            _ => RiceImageSizeMode.Zoom,
        };
        Images.SelectionChanged += (_, _) => Viewer.Source = Images.SelectedIndex == 1 ? _pixelArt : _icon;
        Checkerboard.IsCheckedChanged += (_, _) => Viewer.ShowCheckerboard = Checkerboard.IsChecked == true;
        Viewer.PropertyChanged += (_, e) =>
        {
            if (e.Property == RiceImageViewer.ZoomProperty || e.Property == RiceImageViewer.SourceProperty)
                Info.Text = $"{Viewer.ImageSize.Width:0} × {Viewer.ImageSize.Height:0} px at {Viewer.ZoomText}";
        };
    }

    // A small picture drawn in code: a smiling face on a transparent ground.
    private static IImage PixelArt()
    {
        string[] rows =
        [
            "........yyyyyyyy........",
            "......yyyyyyyyyyyy......",
            "....yyyyyyyyyyyyyyyy....",
            "...yyyyyyyyyyyyyyyyyy...",
            "..yyyyyyyyyyyyyyyyyyyy..",
            "..yyyyyyyyyyyyyyyyyyyy..",
            ".yyyyyykkyyyyyyykkyyyyy.",
            ".yyyyykkkkyyyyykkkkyyyy.",
            "yyyyyykkkkyyyyykkkkyyyyy",
            "yyyyyyykkyyyyyyykkyyyyyy",
            "yyyyyyyyyyyyyyyyyyyyyyyy",
            "yyyyyyyyyyyyyyyyyyyyyyyy",
            "yyyyrryyyyyyyyyyyyyrryyy",
            "yyyyrryyyyyyyyyyyyyrryyy",
            "yyyyyykyyyyyyyyyyyykyyyy",
            ".yyyyyykyyyyyyyyyykyyyy.",
            ".yyyyyyykkyyyyyykkyyyyy.",
            "..yyyyyyykkkkkkkkyyyyy..",
            "..yyyyyyyyyyyyyyyyyyyy..",
            "...yyyyyyyyyyyyyyyyyy...",
            "....yyyyyyyyyyyyyyyy....",
            "......yyyyyyyyyyyy......",
            "........yyyyyyyy........",
            "........................",
        ];
        var bitmap = new WriteableBitmap(new PixelSize(24, 24), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var buffer = bitmap.Lock();
        var pixels = new int[24 * 24];
        for (var y = 0; y < 24; y++)
        {
            for (var x = 0; x < 24; x++)
            {
                pixels[y * 24 + x] = rows[y][x] switch
                {
                    // BGRA, premultiplied (all opaque)
                    'y' => unchecked((int)0xFFFFC83D),
                    'k' => unchecked((int)0xFF3A2A1A),
                    'r' => unchecked((int)0xFFFF7F7F),
                    _ => 0,
                };
            }
        }
        System.Runtime.InteropServices.Marshal.Copy(pixels, 0, buffer.Address, pixels.Length);
        return bitmap;
    }
}
