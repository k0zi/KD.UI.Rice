# RiceMdiHost

A host of child windows inside the main window (MDI). Avalonia has no
windows within a window; `RiceDockLayout` docks panes in tabs, this one lets windows overlap and move freely.

```xml
<Menu>
  <MenuItem Name="WindowMenu" Header="_Window" />
</Menu>
<rice:RiceMdiHost Name="Host" />
```

```csharp
Host.AttachWindowMenu(WindowMenu);   // Cascade, Tile, Arrange icons, Close all + the list of the windows
Host.Items.Add(new RiceMdiWindow { Title = "Report", Icon = MaterialIconKind.FileDocumentOutline, Content = new ReportView() });
```

- **Windows**: a `RiceMdiWindow` has a title bar (`Icon`, `Title`, minimize, maximize and close buttons) and its
  `Content`. Drag the title bar to move it, an edge or a corner to resize it (not below `MinSize`); a double click on the
  title maximizes or restores it. `Left`, `Top` and `Size` (two way) are its place in the normal state; a new window
  without a place gets the next cascade place.
- **States**: `WindowState` is `Normal`, `Minimized` (only the title bar, in a row at the bottom of the host) or
  `Maximized` (fills the host). When a maximized window is active and another one is activated, the
  new one is maximized and the old one restored. `CanResize`, `CanMinimize`, `CanMaximize`, `CanClose` turn the
  parts off.
- **Active window**: a click anywhere in a window (or the focus going into it) brings it to the front; `ActiveWindow`
  (two way) is the one in front, `IsActive` and `:active` mark it. Ctrl+F6 or Ctrl+Tab goes to the next window,
  Ctrl+Shift+F6 to the previous one, Ctrl+F4 closes the active one.
- **Arranging**: `Cascade()`, `TileHorizontally()` (one above the other), `TileVertically()` (side by side; a grid from
  four windows), `ArrangeIcons()` (lines up the minimized windows), `MinimizeAll()`, `CloseAll()`. The tiles leave the
  row of minimized windows free.
- **Window menu**: `BuildWindowMenu()` gives the menu items, `AttachWindowMenu(menuItem)` fills a menu item each time
  it opens – the arranging commands, then the windows numbered, the active one checked.
- **Closing**: `RiceMdiWindow.Close()` or the close button; the window's `Closing` event can cancel it
  (`e.Cancel = true`, e.g. to ask about unsaved changes); then the item leaves the items, `Closed` and the host's
  `WindowClosed` follow and the window behind it becomes active.
- **View models**: bind `ItemsSource` to a list of view models with an `ItemTemplate` for the content and
  `TitleBinding` for the title; closing a window takes its view model out of the list (when it is an `IList` that can
  change).

## Properties

`RiceMdiHost` (an `ItemsControl`):

| Property | Default | Description |
|----------|---------|-------------|
| `ActiveWindow` | | The window in front (two way). |
| `CascadeOffset` | `28` | The step of the cascade. |
| `MinimizedWidth` | `200` | The width of a minimized window. |
| `TitleBinding` | | The title of a view model's window. |
| `Windows`, `WindowsInZOrder` | | Read only. |

Methods: `Activate`, `ActivateNext(previous)`, `CloseWindow`, `CloseAll`, `MinimizeAll`, `Cascade`, `TileHorizontally`,
`TileVertically`, `ArrangeIcons`, `BuildWindowMenu`, `AttachWindowMenu`. Event: `WindowClosed`.

`RiceMdiWindow` (a `ContentControl`): `Title`, `Icon`, `Left`, `Top`, `Size`, `MinSize`, `WindowState`, `CanResize`,
`CanMinimize`, `CanMaximize`, `CanClose`, `IsActive`, `Host`; `Activate()`, `Close()`; events `Closing`, `Closed`.

Texts: `RiceStrings.MdiCascade`, `MdiTileHorizontally`, `MdiTileVertically`, `MdiArrangeIcons`, `MdiCloseAll`,
`MdiMinimize`, `MdiMaximize`, `MdiRestore`, `MdiClose`.
