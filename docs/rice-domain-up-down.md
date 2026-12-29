# RiceDomainUpDown

Steps through a list of texts with up / down buttons ("Small", "Medium", "Large").
It looks like a `NumericUpDown`, but its values are texts.

```xml
<rice:RiceDomainUpDown IsReadOnly="True" Wrap="True" SelectedItem="{Binding Size}">
  <x:String>Small</x:String>
  <x:String>Medium</x:String>
  <x:String>Large</x:String>
</rice:RiceDomainUpDown>

<rice:RiceDomainUpDown ItemsSource="{Binding Teams}" Text="{Binding Team}" IsSorted="True" />
```

- **Stepping**: the up button and the Up key go up the list (to the previous item), the down button
  and Down to the next one; the mouse wheel, Page Up and Page Down step too. With nothing selected the first step goes
  to the first (or last) item. Without `Wrap` the buttons turn off at the ends; with it the list goes round.
- **Typing**: when it is not `IsReadOnly`, any text can be typed. On Enter (or when the focus leaves) a text that
  matches an item (case ignored) selects it; another one stays as `Text` with no item selected (`SelectedIndex` -1).
  When it is read only, the typed letters find the next item that starts with them (a repeated letter goes on to the
  next match).
- **Items**: `Items` (the XAML content) or `ItemsSource` (a changing list is followed; the selected item stays
  selected). `IsSorted` orders them by their texts; `ShownItems` is the order they are stepped in. The text of an item
  is its `ToString()`, or `DisplayMemberBinding`.
- **Selection**: `SelectedIndex`, `SelectedItem` and `Text` are two way; setting `Text` selects the item with that
  text. `SelectedItemChanged` tells when it changed.
- `ButtonSpinnerLocation` puts the buttons on the left, `TextAlignment` aligns the text, `PlaceholderText` shows while
  there is no text.

## Properties

| Property | Default | Description |
|----------|---------|-------------|
| `Items`, `ItemsSource` | | The items. |
| `SelectedIndex` | `-1` | The selected item's index in `ShownItems` (two way). |
| `SelectedItem` | `null` | The selected item (two way). |
| `Text` | `null` | The text shown (two way). |
| `IsReadOnly` | `false` | Only the items can be chosen. |
| `Wrap` | `false` | The list goes round. |
| `IsSorted` | `false` | The items in the order of their texts. |
| `DisplayMemberBinding` | | The text of an item. |
| `ButtonSpinnerLocation` | `Right` | Where the buttons are. |
| `TextAlignment`, `PlaceholderText` | | The text box. |

Method: `Step(delta)`. Event: `SelectedItemChanged`.
