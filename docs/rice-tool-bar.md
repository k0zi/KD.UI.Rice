# RiceToolBar and RiceToolBarTray

The tool bar of a desktop app (Avalonia has none): a row of flat buttons, toggle
buttons, drop down and split buttons, separators, combo boxes and text boxes. When the row does not fit, the last
items leave the bar for a "»" menu at its end, which stands for them. `RiceToolBarTray` holds the bars:
tool bars in rows at the top of a window, dragged by their grips to another place or row.

```xml
<rice:RiceToolBarTray DockPanel.Dock="Top">
  <rice:RiceToolBar Header="Standard" Band="0" BandIndex="0">
    <rice:RiceToolBarButton Icon="{x:Static icons:MaterialIconKind.FileOutline}" Content="New" DisplayStyle="Icon"
                            Command="{Binding NewCommand}" />
    <rice:RiceToolBarButton Icon="{x:Static icons:MaterialIconKind.ContentSaveOutline}" Content="Save" DisplayStyle="Icon" />
    <Separator />
    <rice:RiceToolBarSplitButton Icon="{x:Static icons:MaterialIconKind.Undo}" Content="Undo" DisplayStyle="Icon"
                                 Command="{Binding UndoCommand}">
      <rice:RiceToolBarSplitButton.Flyout>
        <MenuFlyout ItemsSource="{Binding UndoSteps}" />
      </rice:RiceToolBarSplitButton.Flyout>
    </rice:RiceToolBarSplitButton>
  </rice:RiceToolBar>
  <rice:RiceToolBar Header="Formatting" Band="0" BandIndex="1">
    <ComboBox ItemsSource="{Binding Fonts}" SelectedItem="{Binding Font}" Width="130" />
    <rice:RiceToolBarButton Icon="{x:Static icons:MaterialIconKind.FormatBold}" Content="Bold" DisplayStyle="Icon"
                            IsCheckable="True" IsChecked="{Binding IsBold}" />
    <rice:RiceToolBarButton Icon="{x:Static icons:MaterialIconKind.FormatAlignLeft}" Content="Align left" DisplayStyle="Icon"
                            IsCheckable="True" GroupName="Align" />
    <rice:RiceToolBarButton Icon="{x:Static icons:MaterialIconKind.FormatAlignCenter}" Content="Center" DisplayStyle="Icon"
                            IsCheckable="True" GroupName="Align" />
  </rice:RiceToolBar>
</rice:RiceToolBarTray>
```

- **Buttons**: `RiceToolBarButton` (a `Button`) shows `Icon` and its text (the content) as `DisplayStyle` says:
  `IconAndText` (default), `Icon` (the text becomes the tool tip when none is set) or `Text`. `IsCheckable` makes it
  stay pressed (`IsChecked`, two way, `:checked`); checkable buttons with the same `GroupName` work as radio buttons.
  With a `Flyout` it is a drop down button (an arrow after the text). `RiceToolBarSplitButton` (a `SplitButton`): the
  main part runs `Click` / `Command`, the arrow opens the `Flyout`.
- **Other items**: plain `Button`s and `ToggleButton`s take the bar's flat look; `Separator`s become vertical lines
  (separators at an end of the bar, or two in a row, are not shown); `TextBox`, `ComboBox`, `NumericUpDown` and
  `TextBlock` get a fitting margin. Data items (`ItemsSource`) are shown by the `ItemTemplate`.
- **Short of room**: the last items leave the bar for the "»" menu. Each item's `RiceToolBar.OverflowMode`
  (attached) decides: `AsNeeded` (the default of buttons and separators), `Always` (only in the menu, e.g. rarely used
  commands) or `Never` (the default of the other controls, which a menu cannot stand for). `OverflowItems` lists the
  items in the menu now (`:overflow` while there are some).
- **The "»" menu** stands for the items: a pick acts as a click (raises `Click`, runs the `Command`); a checkable or
  toggle button shows its check; a button with a `MenuFlyout` becomes a sub menu with copies of its entries (a pick
  raises the entry's `Click` and runs its `Command`); a split button a sub menu with its main action first. The names are
  the text, else the tool tip or `AutomationProperties.Name`; the icons are copied (`MaterialIconKind`, `MaterialIcon`,
  `Image`, `PathIcon`).
- **Vertical**: `Orientation="Vertical"` makes a column (a tool box); the items leave it by height.

## RiceToolBarTray

A panel of `RiceToolBar`s in rows. `Band` is a bar's row (0 at the top) and `BandIndex` its place in the row. Each bar
in a tray shows a grip at its start: drag it to move the bar in its row, to another row, or above the first / below
the last row for a new row. `Band` and `BandIndex` follow the moves, so bind them (two way) or read them on exit to
keep the layout. When a row is short of room its first bars keep their width and the later ones are cut to
`MinBarWidth` at least: they show their "»" menus. A right click on the tray lists the bars with a `Header` – a check
shows or hides each – and "Lock the tool bars" (`IsLocked`: no grips, no moves). `MoveTo(bar, point)` moves a bar in
code; `Bands` lists the rows.

## Properties

`RiceToolBar` (an `ItemsControl`):

| Property | Default | Description |
|----------|---------|-------------|
| `Orientation` | `Horizontal` | `Vertical`: a column (`:vertical`). |
| `Header` | `null` | Name of the bar in the tray's menu. |
| `Band`, `BandIndex` | `0` | Row and place in a `RiceToolBarTray`. |
| `OverflowMode` (attached) | `AsNeeded` / `Never` | When an item leaves the bar: `AsNeeded`, `Always`, `Never`. |
| `OverflowItems` | | Read only: the items in the "»" menu now. |
| `IsGripVisible` | | Read only: in an unlocked tray (`:gripped`). |

`RiceToolBarButton` (a `Button`):

| Property | Default | Description |
|----------|---------|-------------|
| `Icon` | `null` | `MaterialIconKind`, `IImage`, string or control. |
| `DisplayStyle` | `IconAndText` | `Icon`, `Text`, `IconAndText` (`:icon-only`, `:text-only`). |
| `IsCheckable` | `false` | A click checks / unchecks it. |
| `IsChecked` | `false` | Two way; `:checked`. |
| `GroupName` | `null` | Checkable buttons of a bar with the same name are radio buttons. |
| `PerformClick()` | | Acts as a click. |

`RiceToolBarSplitButton` (a `SplitButton`): `Icon`, `DisplayStyle`, `PerformClick()`.

`RiceToolBarTray` (a `Panel`):

| Property | Default | Description |
|----------|---------|-------------|
| `IsLocked` | `false` | The bars show no grips and cannot be moved. |
| `MinBarWidth` | `56` | The narrowest a bar of a full row gets. |
| `Bands` | | Read only: the visible bars, row by row. |
| `DraggedToolBar` | | Read only: the bar being dragged. |

Texts: `RiceStrings.ToolBarMore` (the "»" button), `ToolBarMove` (the grip), `ToolBarLock` (the tray's menu).
