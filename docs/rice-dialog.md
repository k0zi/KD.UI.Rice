# Dialogs

`RiceDialog` (namespace `KD.UI.Rice.Dialogs`) shows modal dialogs in a `RiceDialogWindow`: a frameless window
**without a title bar** – only the icon, the message, optional custom content and the buttons, in the theme's thin
frame with rounded corners. Drag it by its background; Enter clicks the default button, Esc the cancel button.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/dialog-dark.png" />
  <img src="images/dialog.png" alt="A question dialog" />
</picture>

```csharp
using KD.UI.Rice.Dialogs;

await RiceDialog.ShowInfoAsync("The file was saved.");
await RiceDialog.ShowErrorAsync($"Could not open {path}.");

if (await RiceDialog.AskAsync("Delete the selected files?"))
    DeleteFiles();

var result = await RiceDialog.ShowAsync("Save the changes?", DialogIcon.Warning, DialogButtons.YesNoCancel);
```

Without an `owner` argument the active window of the application owns the dialog (else its main window).

## Without a window

In a browser or on a phone there is no second window. There the dialog is shown inside the owner, over a dimmed content
that cannot be used meanwhile. Nothing changes in the calls; only pass the top level instead of a window:

```csharp
await RiceDialog.AskAsync("Delete the selected files?", title: null, TopLevel.GetTopLevel(this));
```

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/dialog-overlay-dark.png" />
  <img src="images/dialog-overlay.png" alt="A dialog inside the window" width="800" />
</picture>

`DialogOptions.Presentation` decides: `Auto` (the default: a window where there are windows), `Window`, or `Overlay` to have
it inside on a desktop too. The keys, buttons, results and views are the same. Dialogs can open further ones on top of each
other; Tab stays inside the top one, and the focus goes back to where it was. `CloseOnOverlayClick` (`false`) lets a click
beside the dialog cancel it.

## Icons

`DialogIcon`: `None`, `Question`, `Information`, `Warning`, `Error`. The operating system's own icons are shown:

| Platform | Source |
|----------|--------|
| Windows | The shell's stock icons (`SHGetStockIconInfo`), at the size of the screen's scaling |
| Linux | The `dialog-question` / `-information` / `-warning` / `-error` PNG icons of the icon theme (GNOME: `gsettings`, KDE: `kdeglobals`), its inherited themes and hicolor |
| macOS, or no PNG icon | Material icons: accent color for question / information, amber for warning, `RiceDangerBrush` for error |

Many Linux icon themes (Adwaita, Breeze, and Yaru's question icon) ship only SVG files; the Material icon is shown
then. `SystemDialogIcons.Get(icon, size, renderScaling)` returns the loaded image (or `null`) for your own views.

## Buttons

Standard sets – `DialogButtons`: `Ok`, `OkCancel`, `YesNo`, `YesNoCancel`, `RetryCancel`, `AbortRetryIgnore`,
`Close`. The first button is the default and accented. Esc clicks Cancel, else No, or the only button. The result
is a `DialogResult`. When the dialog is closed otherwise, the result is the cancel button's result, or
`DialogResult.None`. The captions come from `RiceStrings` (`Ok`, `Cancel`, `Yes`, `No`, `Retry`, `Abort`, `Ignore`,
`Close`).

Custom buttons – `DialogButton`:

| Property | Default | Description |
|----------|---------|-------------|
| `Text` | | Caption. |
| `Command`, `CommandParameter` | `null` | Executed on click before the dialog closes; `CanExecute` enables the button. |
| `Result` | `null` | Returned by `ShowAsync` when this button closes the dialog. |
| `IsDefault` / `IsCancel` | `false` | Clicked by Enter / Esc. |
| `IsAccent` | `false` | Accent colored. |
| `ClosesDialog` | `true` | `false` keeps the dialog open, e.g. when the command validates first. |

`DialogButton.For(DialogResult.Cancel)` creates a standard button.

```csharp
var result = await RiceDialog.ShowAsync(new DialogOptions
{
    Icon = DialogIcon.Warning,
    Message = "Save the changes of \"report.md\"?",
    Buttons =
    [
        new DialogButton("Save", "save") { IsAccent = true, IsDefault = true, Command = SaveCommand },
        new DialogButton("Don't save", "discard"),
        DialogButton.For(DialogResult.Cancel),
    ],
});
```

`DialogOptions` also has `Title` (not displayed, used by the task switcher and screen readers), `Width` (420),
`MaxWidth`, `Presentation` and `CloseOnOverlayClick` (see [Without a window](#without-a-window)).

## Custom content: view and view model

```csharp
var viewModel = new RenameViewModel(fileName);
var result = await RiceDialog.ShowAsync<RenameView>(viewModel,
[
    new DialogButton("Rename") { IsAccent = true, IsDefault = true, Command = viewModel.RenameCommand, ClosesDialog = false },
    DialogButton.For(DialogResult.Cancel),
], DialogIcon.Question);
```

The view is created and gets the view model as its `DataContext`. With `DialogIcon.None` and no message, the dialog
shows only the view and the buttons. `DialogOptions.Content` takes a control too. It can also take a view model,
which is shown through `ContentTemplate` or the application's data templates / view locator.

A view model that implements `IDialogContent` can close the dialog itself, with any result:

```csharp
public sealed class RenameViewModel : IDialogContent
{
    public event EventHandler<object?>? CloseRequested;

    private void Rename() => CloseRequested?.Invoke(this, Name.Trim()); // ShowAsync returns the new name
}
```

## Task dialogs

The parts of the Windows `TaskDialog` are options of the same dialog;
any of them can be combined, with or without icon, message, content and buttons.

![Task dialog](images/task-dialog.png)

```csharp
var result = await RiceDialog.ShowAsync(new DialogOptions
{
    Icon = DialogIcon.Warning,
    Heading = "Save the changes to Report.docx?",          // the main line, larger
    Message = "Your changes are lost if you close the file without saving.",
    CommandLinks =
    [
        new DialogCommandLink("Save", "The file is updated with your changes.", "save"),
        new DialogCommandLink("Don't save", "Your changes are thrown away.", "discard"),
    ],
    Buttons = [DialogButton.For(DialogResult.Cancel)],
});
```

- `Heading`: the main line above the message ("main instruction").
- `CommandLinks`: large buttons with a title and an explanation, one below the other (`DialogCommandLink`: `Text`,
  `Description`, `Icon` (an arrow by default), `Result`, `Command`, `CommandParameter`, `ClosesDialog`). The first link
  has the focus, so Enter picks it. A dialog with only links can have `Buttons = []`: then it has no button row.
- `RadioButtons` with `SelectedRadioIndex`, and `VerificationText` with `IsVerificationChecked` (a check box next to
  the buttons, e.g. "Do not ask again"): set them before the dialog and read them from the same `DialogOptions` after
  it.
- `Details` (with `IsDetailsExpanded`): more text behind "Show details", selectable, in a fixed width font (e.g. an
  exception).
- `Progress`: a `DialogProgress` shows a progress bar. Change its `Value` (0–1), `IsIndeterminate` and `Text` while the
  dialog is open – from any thread –, and `Complete(result)` closes the dialog:

```csharp
var progress = new DialogProgress { IsIndeterminate = true, Text = "Preparing…" };
var dialog = RiceDialog.ShowAsync(new DialogOptions { Heading = "Copying files", Progress = progress,
    Buttons = [DialogButton.For(DialogResult.Cancel)] });
for (var i = 1; i <= files.Count; i++)
{
    await CopyAsync(files[i - 1]);
    (progress.IsIndeterminate, progress.Value, progress.Text) = (false, i / (double)files.Count, $"Copying {i} of {files.Count}");
}
progress.Complete("copied");
var result = await dialog;   // "copied", or DialogResult.Cancel
```

- `Footer`: a small line at the bottom, below the buttons.

Texts: `RiceStrings.DialogShowDetails`, `DialogHideDetails`.

## RiceWindow without title bar

The dialog uses the new `RiceWindow.ShowTitleBar` property. Set it to `False` on any `RiceWindow` to hide the whole
title bar.
