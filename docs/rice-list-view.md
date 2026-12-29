# RiceListView

A list view (Avalonia has none): items as rows with columns, as large or small icons, as a list in
columns or as tiles. Click a column header to sort, drag its edge to resize it, double click the edge to fit it to its
cells. Items can be shown in groups under headers that collapse, and can have check boxes. It is a `ListBox`
underneath: `ItemsSource` / `Items`, `SelectedItems`, `SelectionMode` (default `Multiple`), `SelectionChanged`.

```xml
<rice:RiceListView ItemsSource="{Binding Files}" View="Details" ShowGroups="True" ShowCheckBoxes="True"
                   ItemActivated="OnFileOpened">
  <rice:RiceListView.Columns>
    <rice:RiceListViewColumn Header="Name" Width="220" Binding="{Binding Name}" />
    <rice:RiceListViewColumn Header="Size" Width="90" TextAlignment="Right" Binding="{Binding SizeText}" />
    <rice:RiceListViewColumn Header="Modified" Width="140" Binding="{Binding Modified}" StringFormat="yyyy-MM-dd" />
  </rice:RiceListView.Columns>
</rice:RiceListView>
```

```csharp
files.IconBinding = new Binding(nameof(FileEntry.Icon));                 // a MaterialIconKind, an IImage or a string
files.GroupSelector = item => ((FileEntry)item!).Kind;                    // the group of a data item
files.Columns[1].SortValueSelector = item => ((FileEntry)item!).Bytes;    // sort by the bytes, show "2.4 MB"
files.Sort(files.Columns[0]);
```

- **Views** (`View`): `Details` (a row per item, the columns with their headers; scrolls both ways), `LargeIcon` (big
  icon above the text), `SmallIcon` (small icon beside the text, in rows), `List` (small icons in columns, scrolled
  sideways) and `Tile` (big icon beside the text and the next two columns). The other views show the first column's
  text.
- **Items**: `RiceListViewItem`s – `Text`, `SubItems` (the next columns), `Icon`, `LargeIcon`, `Group`, `IsChecked`,
  `Tag` (`new RiceListViewItem("Readme.txt", "1 KB", "Text") { Group = "Documents" }`).
  Or data objects of any type: the columns show them by `Binding` (live; with `x:DataType`, or a `ReflectionBinding`),
  `ValueSelector` (code) or `CellTemplate` (any control, details view). `IconBinding` gives data items icons.
- **Columns**: `Header`, `Width` (two way; dragged at the header's right edge, not below `MinWidth`), `TextAlignment`,
  `StringFormat`, `IsVisible`, `CanSort`. `AutoSizeColumn(column)` (or a double click on the edge) fits a column to its
  header and cells.
- **Sorting**: a header click raises `ColumnClick` and, unless handled, sorts by that column; the same header again
  turns the direction. `SortColumn` / `SortDirection` (two way) or `Sort(column, direction)`. Numbers and dates sort by
  value, texts in natural order ("file 2" before "file 10"); `SortValueSelector` sorts by another value, `SortComparer`
  compares as you like. Sorting only changes the order shown: `Items` keeps its order. After the values change, call
  `Refresh()`.
- **Groups**: `ShowGroups` puts the items under headers with their counts – by `RiceListViewItem.Group`,
  `GroupSelector` or `GroupBinding`. The groups keep the order of their first items in `Items`; the items without a group
  come last under "Other" (`RiceStrings.ListViewOtherGroup`). A click on a header collapses or expands the group
  (`SetGroupCollapsed`, `IsGroupCollapsed`); `Groups` lists them. The list view shows no groups.
- **Check boxes**: `ShowCheckBoxes` puts a check box before every item; Space checks the selected ones.
  `CheckedItems`, `IsItemChecked`, `SetItemChecked` and the `ItemCheckChanged` event; a `RiceListViewItem`'s own
  `IsChecked` is its check.
- **Keyboard and mouse**: the arrow keys move in the layout as seen (up and down in the details, in all four directions
  in a grid of icons), Home / End to the first / last item, Page Up / Down by a page. Shift+arrows and Shift+click select
  the items between in the order shown, Ctrl+click toggles one. Enter or a double click raises `ItemActivated`.
- **Grid lines**: `ShowGridLines` draws lines between the columns of the details view.

The list view does not virtualize: every item gets its control. It suits up to a few thousand items.

## Properties

`RiceListView` (a `ListBox`):

| Property | Default | Description |
|----------|---------|-------------|
| `View` | `Details` | `Details`, `LargeIcon`, `SmallIcon`, `List`, `Tile` (`:details`, `:largeicon`, …). |
| `Columns` | | The `RiceListViewColumn`s. |
| `ShowColumnHeaders` | `true` | The header row of the details view. |
| `ShowGroups` | `false` | Items under group headers. |
| `GroupSelector`, `GroupBinding` | | The group of a data item. |
| `ShowCheckBoxes` | `false` | A check box before every item. |
| `ShowGridLines` | `false` | Lines between the columns of the details view. |
| `SortColumn`, `SortDirection` | `null`, `Ascending` | The order shown (two way). |
| `IconBinding` | `null` | The icon of a data item. |
| `CheckedItems`, `Groups` | | Read only. |
| `GetDisplayOrder()` | | The indexes of the items in the order shown. |

Events: `ColumnClick`, `ItemCheckChanged`, `ItemActivated`.

`RiceListViewColumn`: `Header`, `Width`, `MinWidth` (32), `TextAlignment`, `CanSort` (true), `IsVisible`,
`CellTemplate`, `Binding`, `ValueSelector`, `StringFormat`, `SortValueSelector`, `SortComparer`.
