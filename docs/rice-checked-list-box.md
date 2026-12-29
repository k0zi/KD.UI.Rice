# RiceCheckedListBox

A list with a check box per item (Avalonia has none), with two additions: a "Select
all" check box and a filter box.

```xml
<rice:RiceCheckedListBox ItemsSource="{Binding Languages}" CheckedItems="{Binding ChosenLanguages}"
                         ShowSelectAll="True" ShowFilter="True" Height="300" />
```

- **Checks**: a click on the box – or, with `CheckOnClick` (default `true`), on the item's text – checks or unchecks it;
  Space checks the selected items (or unchecks them when all are checked). In code: `IsItemChecked`,
  `SetItemChecked(item or index, bool)`, `SetAllChecked(bool)`.
- **CheckedItems** holds the checked items in the order of `Items`. Bind it (two way) to a collection of the view
  model, e.g. an `ObservableCollection<object>`: the checks follow its changes and change it. `CheckedIndices` gives the
  indexes. Every change raises `ItemCheck` (item, index, new state). A removed item is no longer checked.
- **Select all** (`ShowSelectAll`): a three state box above the items with the counts ("Select all (3 of 12)"); a
  click checks all shown items, or unchecks them when all are checked.
- **Filter** (`ShowFilter`, `FilterText` two way): only the items whose text contains the filter (case ignored) are
  shown; "Select all" then checks the shown ones only, and a hidden item is deselected. The text is the item's
  `DisplayMemberBinding`, `ToString()`, or `TextSelector` in code. "No matching items" shows when nothing is left
  (`:no-matches`).
- It is a `ListBox` underneath: `SelectedItem(s)`, `SelectionMode`, `ItemTemplate` work as usual. It does not
  virtualize (the filter hides items): it suits up to a few thousand items.

## Properties

| Property | Default | Description |
|----------|---------|-------------|
| `CheckedItems` | empty list | The checked items (two way, any `IList`). |
| `CheckOnClick` | `true` | A click on the text checks too. |
| `ShowSelectAll` | `false` | The "Select all" box. |
| `ShowFilter` | `false` | The filter box. |
| `FilterText` | `null` | The filter (two way). |
| `TextSelector` | `null` | The text of an item for the filter, in code. |
| `CheckedIndices`, `SelectAllText` | | Read only. |

Event: `ItemCheck`. Texts: `RiceStrings.CheckedListSelectAll`, `CheckedListSelectAllCount`, `CheckedListFilter`,
`CheckedListNoMatches`.
