using Avalonia.Controls;
using KD.UI.Rice.Controls;
using KD.UI.Rice.Dialogs;

namespace KD.UI.Rice.Demo;

public partial class DialogsPage : UserControl
{
    private string _fileName = "report.md";

    public DialogsPage()
    {
        InitializeComponent();

        foreach (var icon in Enum.GetValues<DialogIcon>())
        {
            AddButton(IconButtons, icon.ToString(), async () =>
                await RiceDialog.ShowAsync($"A dialog with the {icon} icon. The message wraps when it is longer than the width of the dialog.",
                    icon, icon == DialogIcon.Question ? DialogButtons.YesNo : DialogButtons.Ok, owner: Owner));
        }
        foreach (var buttons in Enum.GetValues<DialogButtons>())
        {
            AddButton(ButtonSetButtons, buttons.ToString(), async () =>
                await RiceDialog.ShowAsync($"The {buttons} button set. Enter clicks the accented button, Esc the one that backs out.",
                    DialogIcon.Information, buttons, owner: Owner));
        }

        CommandLinksButton.Click += async (_, _) => ShowResult(await RiceDialog.ShowAsync(new DialogOptions
        {
            Icon = DialogIcon.Warning,
            Heading = "Save the changes to Report.docx?",
            Message = "Your changes are lost if you close the file without saving.",
            CommandLinks =
            [
                new DialogCommandLink("Save", "The file is updated with your changes.", "save"),
                new DialogCommandLink("Don't save", "Your changes are thrown away.", "discard"),
                new DialogCommandLink("Save as a copy", "Report.docx stays as it was; the changes go to a new file.", "copy"),
            ],
            Buttons = [DialogButton.For(DialogResult.Cancel)],
        }, Owner));
        ChoicesButton.Click += async (_, _) =>
        {
            var options = new DialogOptions
            {
                Icon = DialogIcon.Question,
                Heading = "Both copies of Budget.xlsx changed",
                Message = "Which one do you keep?",
                RadioButtons = ["My copy (changed today at 10:24)", "The server's copy (changed today at 11:02)", "Both, mine renamed"],
                SelectedRadioIndex = 0,
                VerificationText = "Do the same for the other conflicts",
                Buttons = DialogButtons.OkCancel.ToButtons(),
            };
            var result = await RiceDialog.ShowAsync(options, Owner);
            ShowResult(result is DialogResult.Ok
                ? $"choice {options.SelectedRadioIndex + 1}{(options.IsVerificationChecked ? ", for all" : "")}"
                : result);
        };
        DetailsButton.Click += async (_, _) => ShowResult(await RiceDialog.ShowAsync(new DialogOptions
        {
            Icon = DialogIcon.Error,
            Heading = "The file could not be saved",
            Message = "There is not enough free space on the disk.",
            Details = "System.IO.IOException: There is not enough space on the disk.\n   at System.IO.FileStream.Write(Byte[] buffer)\n   at KD.Demo.Saver.SaveAsync(String path)",
            Footer = "Free some space, then save again.",
            Buttons = [DialogButton.For(DialogResult.Retry), DialogButton.For(DialogResult.Cancel)],
        }, Owner));
        ProgressButton.Click += async (_, _) =>
        {
            var progress = new DialogProgress { Text = "Preparing…", IsIndeterminate = true };
            var cancelled = false;
            var dialog = RiceDialog.ShowAsync(new DialogOptions
            {
                Heading = "Copying 24 files",
                Progress = progress,
                Buttons = [new DialogButton(RiceStrings.Cancel, DialogResult.Cancel) { IsCancel = true, Command = new RelayCommand(() => cancelled = true) }],
            }, Owner);
            await Task.Delay(600);
            progress.IsIndeterminate = false;
            for (var i = 1; i <= 24 && !cancelled; i++)
            {
                progress.Value = i / 24.0;
                progress.Text = $"Copying {i} of 24 files…";
                await Task.Delay(120);
            }
            if (!cancelled)
                progress.Complete("copied");
            ShowResult(await dialog);
        };
        CustomButtonsButton.Click += async (_, _) => await ShowCustomButtons();
        CustomViewButton.Click += async (_, _) => await ShowCustomView();
        OverlayButton.Click += async (_, _) => ShowResult(await ShowOverlay());
        OverlayStackButton.Click += async (_, _) => ShowResult(await ShowOverlay(
            new DialogButton("Details…") { ClosesDialog = false, Command = new RelayCommand(() => _ = ShowDetails()) }));
        SplashButton.Click += async (_, _) => await ShowSplash(async _ => await Task.Delay(2000));
        SplashIndeterminateButton.Click += async (_, _) => await ShowSplash(async splash =>
        {
            foreach (var step in new[] { "Connecting to the server…", "Signing in…", "Synchronizing projects…" })
            {
                splash.Report(step);
                await Task.Delay(1000);
            }
        });
        SplashPercentButton.Click += async (_, _) => await ShowSplash(async splash =>
        {
            for (var i = 0; i <= 100; i += 2)
            {
                splash.Report($"Indexing files ({i / 2} of 50)…", i);
                await Task.Delay(50);
            }
        });
    }

    // Outside the startup a splash screen is shown and closed like any window; Report sets the bottom line.
    private static async Task ShowSplash(Func<RiceSplashScreen, Task> work)
    {
        var splash = new RiceSplashScreen();
        splash.Show();
        try
        {
            await work(splash);
        }
        finally
        {
            splash.Close();
        }
    }

    private Task<object?> ShowOverlay(params DialogButton[] more) => RiceDialog.ShowAsync(new DialogOptions
    {
        Title = "Delete files",
        Message = "Delete the selected files? They are moved to the trash.",
        Icon = DialogIcon.Question,
        Presentation = DialogPresentation.Overlay,
        Buttons = [.. more, .. DialogButtons.YesNo.ToButtons()],
    }, TopLevel.GetTopLevel(this));

    private Task<object?> ShowDetails() => RiceDialog.ShowAsync(new DialogOptions
    {
        Title = "Details",
        Message = "report.md, notes.txt and 3 pictures, 4.2 MB together. A click beside this dialog closes it.",
        Icon = DialogIcon.Information,
        Presentation = DialogPresentation.Overlay,
        CloseOnOverlayClick = true,
        Buttons = DialogButtons.Ok.ToButtons(),
    }, TopLevel.GetTopLevel(this));

    private Window? Owner => TopLevel.GetTopLevel(this) as Window;

    private void AddButton(Panel panel, string text, Func<Task<DialogResult>> show)
    {
        var button = new Button { Content = text };
        button.Click += async (_, _) => ShowResult(await show());
        panel.Children.Add(button);
    }

    private async Task ShowCustomButtons()
    {
        var saved = 0;
        var result = await RiceDialog.ShowAsync(new DialogOptions
        {
            Icon = DialogIcon.Warning,
            Message = $"Save the changes of \"{_fileName}\" before closing?",
            Buttons =
            [
                new DialogButton("Save", "saved") { IsAccent = true, IsDefault = true, Command = new RelayCommand(() => saved++) },
                new DialogButton("Don't save", "discarded"),
                new DialogButton(RiceStrings.Cancel) { IsCancel = true },
            ],
        }, Owner);
        ShowResult(result is null ? "cancelled" : $"{result} (Save command ran {saved}×)");
    }

    private async Task ShowCustomView()
    {
        var viewModel = new RenameDialogViewModel(_fileName);
        var result = await RiceDialog.ShowAsync<RenameDialogView>(viewModel,
        [
            new DialogButton("Rename") { IsAccent = true, IsDefault = true, Command = viewModel.RenameCommand, ClosesDialog = false },
            DialogButton.For(DialogResult.Cancel),
        ], DialogIcon.Question, owner: Owner);
        if (result is string name)
            _fileName = name;
        ShowResult(result ?? "–");
    }

    private void ShowResult(object? result) => ResultText.Text = $"Result: {result}";
}
