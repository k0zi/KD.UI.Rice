# KD.UI.Rice documentation

Usage guides for every control of the library. Start with [Getting started](getting-started.md), it sets up the
themes that every control relies on.

| Page | Contents |
|------|----------|
| [Getting started](getting-started.md) | `UseRice`, `RiceStyles`, options, themes, brushes, localization |
| [RiceWindow](rice-window.md) | Frameless window with the custom title bar and gradient background, `AboutDialog` |
| [RiceSideMenu](rice-side-menu.md) | Navigation menu with icons, sub items, header, footer and collapse button |
| [RiceActivityBar](rice-activity-bar.md) | Icon-only strip on the side with badges and footer buttons |
| [RiceCard](rice-card.md) | Raised surface with header, actions, footer and shadow |
| [RiceGroupBox](rice-group-box.md) | Frame with the title on the top line |
| [RiceChat](rice-chat.md) | Chat view with bubbles or IRC like log and an input box |
| [RiceAiChat](rice-ai-chat.md) | AI assistant chat: streamed Markdown answers, thinking, tool calls, permission questions; model, effort and permission mode selectors, attachments, "/" commands and "@" mentions; queued prompts, prompt history, folded steps, clickable files, own message buttons, find |
| [RiceProgressRing](rice-progress-ring.md) | Circular progress, 0–100 % or indeterminate (spinning) |
| [RiceProgressBar](rice-progress-bar.md) | Horizontal progress bar, 0–100 % or indeterminate (sliding) |
| [RiceSpinner](rice-spinner.md) | Small busy indicator for buttons and status lines |
| [RiceLoadingOverlay](rice-loading-overlay.md) | Covers and blocks content while it loads, with ring and message |
| [RiceSplashScreen](rice-splash-screen.md) | Startup window with the app's name and version; optional loading step and progress bar (indeterminate or 0–100 %) |
| [Dialogs](rice-dialog.md) | `RiceDialog`: frameless message, question and custom view dialogs with the system icons; in a window or, in a browser, over the content; task dialog parts (heading, command links, radio buttons, verification check box, details, progress, footer) |
| [Toasts](rice-toast.md) | `RiceToast`: self-closing info / success / warning / error notifications in a corner of the window |
| [RiceInfoBar](rice-info-bar.md) | Message bar in the page: info / success / warning / error, with action and close button |
| [RiceEmptyState](rice-empty-state.md) | Placeholder for a view without data: icon, title, description and buttons |
| [RiceSkeleton](rice-skeleton.md) | Shimmering placeholder in the shape of content that is still loading |
| [RiceBreadcrumb](rice-breadcrumb.md) | Path of the current location with clickable parent levels, on one line or wrapped, segments with menus |
| [RiceShrinkPanel](rice-shrink-panel.md) | Tool bar row: buttons as wide as their text, the widest cut with an ellipsis (whole text in a tool tip) when the window is narrow |
| [RiceStatusBar](rice-status-bar.md) | IDE status bar: a path on the left, items on the right, the ones without room in a "…" menu |
| [RiceToolBar](rice-tool-bar.md) | Tool bar: flat, toggle, drop down and split buttons, the ones without room in a "»" menu; `RiceToolBarTray` with bars dragged between rows |
| [RiceListView](rice-list-view.md) | List view: details with sortable, resizable columns, large / small icons, list, tiles; groups, check boxes |
| [RiceCheckedListBox](rice-checked-list-box.md) | List with a check box per item, "Select all" and a filter; bindable checked items |
| [RiceCheckTreeView](rice-check-tree-view.md) | Tree with three state check boxes: a check goes down to the children and up to the parents |
| [RiceSplitContainer](rice-split-container.md) | Two panels and a splitter: fixed panel, minimum sizes, bindable distance / ratio, keys, collapse button |
| [RiceDateTimePicker](rice-date-time-picker.md) | Date and time in one box: fields edited one by one, calendar and time drop-down, optional value, limits |
| [RiceMdiHost](rice-mdi-host.md) | Child windows in a window (MDI): move, resize, minimize, maximize, cascade, tile, Window menu |
| [RiceDomainUpDown](rice-domain-up-down.md) | Up / down buttons that step through a list of texts; free text, type-ahead, wrap, sorting |
| [RiceDataNavigator](rice-data-navigator.md) | Tool bar that moves through a list: first / previous / "3 of 120" / next / last, add, delete |
| [RiceImageViewer](rice-image-viewer.md) | Picture box with size modes, zoom around the pointer, pan, fit / actual size tool bar, checkerboard |
| [RiceSegmentedControl](rice-segmented-control.md) | Row of linked buttons, one of them selected |
| [RiceTabView](rice-tab-view.md) | Tabs with icons, close buttons, drag to reorder and a "+" button |
| [RiceRibbon](rice-ribbon.md) | Office like ribbon: tabs of command groups that collapse when narrow, minimizable, Alt key tips |
| [RiceCommandPalette](rice-command-palette.md) | Ctrl+Shift+P search over the commands and pages of the window |
| [RicePropertyGrid](rice-property-grid.md) | Edits the public properties of an object, grouped by category |
| [RiceTimeline](rice-timeline.md) | Events along a line, grouped under day headers |
| [RiceKanbanBoard](rice-kanban-board.md) | Columns of cards moved by drag and drop or the keyboard, with WIP limits and swimlanes |
| [RiceCodeEditor](rice-code-editor.md) | Text box with syntax colors, line numbers and editor keys (indent, comment, auto indent) |
| [RiceCodeView](rice-code-view.md) | Read only code with syntax colors, marked ranges and line numbers; code decorators for every code control |
| [RiceDockLayout](rice-dock-layout.md) | Visual Studio like docking: tab groups dragged to new places, floating windows, auto hide, close / show; saves the layout |
| [RiceScheduler](rice-scheduler.md) | Calendar with month, week, day and year views; events dragged and resized with the mouse, days selected, holidays |
| [RiceResourceTimeline](rice-resource-timeline.md) | A row per person, room or machine and the days from left to right: absences, bookings; bars dragged and resized, crowded days marked |
| [RiceOrgChart](rice-org-chart.md) | Tree of cards joined by lines, with zoom, branches that open and close, and drag and drop |
| [RicePivotGrid](rice-pivot-grid.md) | Records summed up by row and column fields, with subtotals, ordering, heat colors and CSV |
| [RiceDiffView](rice-diff.md) | Difference of two texts side by side or inline, with the changed words marked; resizable halves, hover, Ctrl+click navigation and an editable new side |
| [ThemeSelector and ThemeDialog](theme-selector.md) | Theme picker with color previews, embedded or as a dialog; app-wide font (`FontSelector`) |
| [UML diagrams](rice-uml.md) | `UmlDiagramView`: all 14 UML diagram types, read from and written to PlantUML (`.puml`) |
| [Markdown and Mermaid](rice-markdown.md) | `MarkdownView`: CommonMark + GFM with colored code and diagrams; `MermaidView` for Mermaid diagrams |
| [Charts](rice-charts.md) | 23 chart controls (column, bar, line, pie, gantt, gauge, …) from a typed model, also as Markdown `chart` blocks |

All examples use these XML namespaces:

```xml
xmlns:rice="clr-namespace:KD.UI.Rice.Controls;assembly=KD.UI.Rice"
xmlns:icons="clr-namespace:Material.Icons;assembly=Material.Icons"
```

The UML, Markdown, chart, scheduler, organization chart, pivot and diff controls have their own namespaces:

```xml
xmlns:uml="clr-namespace:KD.UI.Rice.Controls.Uml;assembly=KD.UI.Rice"
xmlns:md="clr-namespace:KD.UI.Rice.Controls.Markdowns;assembly=KD.UI.Rice"
xmlns:charts="clr-namespace:KD.UI.Rice.Controls.Charts;assembly=KD.UI.Rice"
xmlns:sched="clr-namespace:KD.UI.Rice.Controls.Scheduling;assembly=KD.UI.Rice"
xmlns:org="clr-namespace:KD.UI.Rice.Controls.OrgCharts;assembly=KD.UI.Rice"
xmlns:pivot="clr-namespace:KD.UI.Rice.Controls.Pivot;assembly=KD.UI.Rice"
xmlns:diff="clr-namespace:KD.UI.Rice.Controls.Diffs;assembly=KD.UI.Rice"
```

The dialogs are used from code, namespace `KD.UI.Rice.Dialogs`; the toasts too, namespace
`KD.UI.Rice.Notifications`.

The [demo app](../samples/KD.UI.Rice.Demo) shows every control:

```sh
dotnet run --project samples/KD.UI.Rice.Demo
```
