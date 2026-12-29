# RiceDataNavigator

A tool bar that moves through the items of a list: first, previous, the position
("3 of 120"), next, last, add a new item, delete the current one.

```xml
<rice:RiceDataNavigator Source="{Binding People}" CurrentItem="{Binding SelectedPerson}">
  <!-- buttons of the app go after its own -->
  <Separator />
  <rice:RiceToolBarButton Icon="{x:Static icons:MaterialIconKind.ContentSave}" Content="Save" Command="{Binding Save}" />
</rice:RiceDataNavigator>
<ListBox ItemsSource="{Binding People}" SelectedItem="{Binding SelectedPerson}" />
```

- **Moving**: the buttons go to the first, previous, next and last item; they turn off at the ends. Type a number into
  the position box and press Enter to go there (Escape gives back the current one).
- **Current item**: `Position` and `CurrentItem` are two way: bind one of them to the selection of a list, a grid or a
  form. While the list has items there is always a current one: a list that loses
  its selection gets the item at the position back. Changes of the list keep the current item current; when it is
  removed, the one in its place follows.
- **Add new**: adds `NewItemFactory()`'s item – or the item an `AddingNew` handler sets in `e.NewItem` – to the end of
  the list and goes to it. **Delete** removes the current item; `Deleting` can cancel it (`e.Cancel = true`, e.g. after
  asking). Both need a list that can change (an `IList` that is not read only or fixed size, such as an
  `ObservableCollection`); `ShowAddNew` and `ShowDelete` hide them.
- It is a `RiceToolBar`: buttons of the app can be added after its own (they go to the "»" menu when there is no
  room), and it can be put in a `RiceToolBarTray`.

## Properties

| Property | Default | Description |
|----------|---------|-------------|
| `Source` | | The list to move through. |
| `Position` | `-1` | The index of the current item (two way). |
| `CurrentItem` | | The current item (two way). |
| `Count` | | The number of items (read only). |
| `ShowAddNew`, `ShowDelete` | `true` | The add and delete buttons. |
| `NewItemFactory` | | Makes a new item. |

Methods: `MoveFirst`, `MovePrevious`, `MoveNext`, `MoveLast`, `AddNew`, `DeleteCurrent`. Events: `AddingNew`, `Deleting`.
Texts: `RiceStrings.DataNavigatorFirst`, `DataNavigatorPrevious`, `DataNavigatorNext`, `DataNavigatorLast`,
`DataNavigatorPosition`, `DataNavigatorCount`, `DataNavigatorAddNew`, `DataNavigatorDelete`.
