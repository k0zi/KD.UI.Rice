# RiceImageViewer

An image viewer with zoom and pan. Avalonia's `Image` only stretches; this one zooms
around the pointer, pans a zoomed image and has a small tool bar.

```xml
<rice:RiceImageViewer Source="{Binding Photo}" SizeMode="Zoom" ShowCheckerboard="True" />
```

- **Size mode** (`SizeMode`): `Zoom` (default: as large as fits, keeping the
  aspect ratio, in the middle), `Normal` (its own size, from the top left corner), `CenterImage` (its own size, in the
  middle), `StretchImage` (fills the viewer, the aspect ratio is lost). A new image or size mode starts from it again.
- **Zoom**: the mouse wheel zooms around the pointer (the point under it stays there), 15% a notch; with `WheelZooms`
  off it needs Ctrl, so the viewer can sit in a scrolling page. The tool bar's buttons and the + / − keys zoom in steps
  (25%, 50%, 100%, 200%, …); 0 or the fit button fits the whole image, 1 or the "1" button shows its actual size. A
  double click switches between the actual size and fitting. `MinZoom` / `MaxZoom` (5% – 3200%) limit it. `Zoom` and
  `ZoomText` ("125%") tell the zoom.
- **Pan**: drag a zoomed image (the cursor is a hand when it can be dragged), or use the arrow keys. A side larger than
  the viewer always covers it, a smaller one stays in the middle.
- **Pixels**: from `PixelatedZoom` (400%) on the pixels are drawn sharp, without smoothing, to see them.
  `ShowCheckerboard` draws a checkerboard behind the transparent parts.
- In code: `ZoomTo(zoom, point)`, `ZoomIn()`, `ZoomOut()`, `FitToView()`, `ActualSize()`, `Reset()` (back to the size
  mode), `PanBy(vector)`; `ImageRect` is where the image is drawn, `FitZoom` the zoom that fits.

## Properties

| Property | Default | Description |
|----------|---------|-------------|
| `Source` | | The image (`IImage`, e.g. a `Bitmap`). |
| `SizeMode` | `Zoom` | `Normal`, `StretchImage`, `Zoom`, `CenterImage`. |
| `MinZoom`, `MaxZoom` | `0.05`, `32` | The limits of the zoom. |
| `ShowToolBar` | `true` | The zoom tool bar at the bottom. |
| `WheelZooms` | `true` | The wheel alone zooms (off: Ctrl + wheel). |
| `ShowCheckerboard` | `false` | A checkerboard behind transparent parts. |
| `PixelatedZoom` | `4` | From this zoom the pixels are sharp. |
| `Zoom`, `ZoomText`, `IsZoomed`, `ImageSize`, `ImageRect`, `FitZoom` | | Read only. |

Texts: `RiceStrings.ImageViewerZoomIn`, `ImageViewerZoomOut`, `ImageViewerFit`, `ImageViewerActualSize`.
