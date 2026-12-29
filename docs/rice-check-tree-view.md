# RiceCheckTreeView

A tree with a check box before every node, with three state checks:
checking a node checks all below it, and a node whose children are checked in part shows the third state.

```csharp
features.ItemsSource = new[]
{
    new RiceCheckTreeNode("Desktop app",
        new RiceCheckTreeNode("Windows") { Icon = MaterialIconKind.MicrosoftWindows },
        new RiceCheckTreeNode("Linux") { Icon = MaterialIconKind.Linux })
    { IsExpanded = true },
    new RiceCheckTreeNode("Language packs", new RiceCheckTreeNode("English"), new RiceCheckTreeNode("Magyar")),
};
features.ItemCheckChanged += (_, e) => Install(features.GetCheckedItems(leavesOnly: true));
```

```xml
<rice:RiceCheckTreeView Name="Features" />
```

- **Nodes**: `RiceCheckTreeNode`s – `Header`, `Icon`, `Children`, `IsChecked` (`true`, `false`, `null`: some children),
  `IsExpanded` (two way with the tree), `Tag` – need no template. Data objects of your own work too: give the tree a
  `TreeDataTemplate` (`ItemTemplate`) and `ChildrenSelector`, so the checks reach the nodes that are not shown.
- **Checks**: a click on a box (or Space on the selected node) checks the node, or unchecks it when it is checked; a
  node in between becomes checked. With `IsCascading` (default `true`) the check goes down to all descendants – also the
  collapsed ones – and the ancestors become checked, unchecked or in between. Off, every node is checked alone.
  In code: `SetItemChecked(item, bool)`, `SetAllChecked(bool)`, `GetItemChecked(item)`.
- **Result**: `GetCheckedItems()` lists the checked nodes depth first, `GetCheckedItems(leavesOnly: true)` only the
  checked nodes without children (e.g. the files to install). `ItemCheckChanged` tells the node clicked and every node
  that changed with it (`ChangedItems`).
- It is a `TreeView` underneath: `SelectedItem`, `SelectionMode`, `AutoScrollToSelectedItem` work as usual.

## Properties

`RiceCheckTreeView` (a `TreeView`):

| Property | Default | Description |
|----------|---------|-------------|
| `IsCascading` | `true` | Checks go down to the children and up to the parents. |
| `ChildrenSelector` | `null` | The children of a data item. |

Methods: `SetItemChecked`, `GetItemChecked`, `SetAllChecked`, `GetCheckedItems(leavesOnly)`, `GetChildren`,
`AllItems`. Event: `ItemCheckChanged`.

`RiceCheckTreeNode`: `Header`, `Icon`, `Children`, `IsChecked`, `IsExpanded`, `Tag`.
