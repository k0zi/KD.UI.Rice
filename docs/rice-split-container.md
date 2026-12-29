# RiceSplitContainer

Two panels with a splitter between them. Avalonia's `GridSplitter` needs a `Grid`
around it and knows nothing of a fixed panel, minimum sizes in pixels, a saved ratio or collapsing; this control does
it all in one.

```xml
<rice:RiceSplitContainer FixedPanel="Panel1" SplitterDistance="{Binding FolderWidth}" Panel1MinSize="140">
  <rice:RiceSplitContainer.Panel1>
    <TreeView ... />
  </rice:RiceSplitContainer.Panel1>
  <rice:RiceSplitContainer.Panel2>
    <rice:RiceSplitContainer Orientation="Vertical" SplitterRatio="{Binding ListShare}" CollapsiblePanel="Panel2">
      <rice:RiceSplitContainer.Panel1><ListBox ... /></rice:RiceSplitContainer.Panel1>
      <rice:RiceSplitContainer.Panel2><TextBlock ... /></rice:RiceSplitContainer.Panel2>
    </rice:RiceSplitContainer>
  </rice:RiceSplitContainer.Panel2>
</rice:RiceSplitContainer>
```

- **Orientation**: `Horizontal` (default) puts the panels side by side, `Vertical` one above the other.
- **Moving**: drag the splitter, or focus it (Tab) and use the arrow keys (`SplitterIncrement`, 10 by default) and
  Home / End. `SplitterMoved` tells when the user moved it. `IsSplitterFixed` locks it.
- **Sizes**: `SplitterDistance` is the first panel's size in pixels, `SplitterRatio` its share (0–1); both are two
  way, so bind either one to keep the layout between runs. `Panel1MinSize` / `Panel2MinSize` (25 by default) keep the
  panels from getting smaller; when both do not fit, they share the room in their proportion.
- **Resize**: `FixedPanel` decides what happens when the container is resized: `None` (default) keeps the ratio,
  `Panel1` or `Panel2` keeps that panel's size and the other one takes the change.
- **Collapsing**: `IsPanel1Collapsed` / `IsPanel2Collapsed` (two way) give all the room to the other panel and hide the
  splitter. With `CollapsiblePanel` the splitter shows a small arrow button that collapses that panel and brings it
  back (a double click on the splitter does the same); the splitter stays then.

## Properties

| Property | Default | Description |
|----------|---------|-------------|
| `Panel1`, `Panel2` | | The content of the panels. |
| `Orientation` | `Horizontal` | Side by side or one above the other. |
| `SplitterDistance` | | The first panel's size in pixels (two way). |
| `SplitterRatio` | `0.5` | The first panel's share of the room (two way). |
| `FixedPanel` | `None` | The panel that keeps its size on a resize. |
| `Panel1MinSize`, `Panel2MinSize` | `25` | The smallest sizes. |
| `SplitterWidth` | `6` | The splitter's thickness. |
| `SplitterIncrement` | `10` | How far an arrow key moves the splitter. |
| `IsSplitterFixed` | `false` | The splitter cannot be moved. |
| `IsPanel1Collapsed`, `IsPanel2Collapsed` | `false` | A collapsed panel (two way). |
| `CollapsiblePanel` | `None` | The panel the splitter's button collapses. |

Method: `ToggleCollapsed()`. Event: `SplitterMoved`. Texts: `RiceStrings.SplitCollapse`, `SplitExpand`.
