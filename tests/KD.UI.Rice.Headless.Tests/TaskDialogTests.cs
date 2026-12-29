using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;
using KD.UI.Rice.Dialogs;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>The task dialog parts of a dialog: heading, command links, radio buttons, verification, details, progress, footer.</summary>
public class TaskDialogTests
{
    private static Window Open()
    {
        var window = new RiceWindow { Width = 900, Height = 700, Content = new TextBox() };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static Task<object?> Show(Window owner, DialogOptions options)
    {
        options.Presentation = DialogPresentation.Overlay;
        var task = RiceDialog.ShowAsync(options, owner);
        Dispatcher.UIThread.RunJobs();
        owner.UpdateLayout();
        return task;
    }

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static void Click(Window window, Visual target)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static object? Result(Task<object?> dialog)
    {
        Dispatcher.UIThread.RunJobs();
        Assert.True(dialog.IsCompletedSuccessfully);
        return dialog.Result;
    }

    [AvaloniaFact]
    public void Command_links_answer_with_their_results()
    {
        var window = Open();
        var dialog = Show(window, new DialogOptions
        {
            Heading = "Save the changes to Report.docx?",
            Message = "Your changes are lost if you don't save them.",
            CommandLinks =
            [
                new DialogCommandLink("Save", "The file is updated.", "save"),
                new DialogCommandLink("Don't save", "Your changes are lost.", "discard"),
            ],
            Buttons = [DialogButton.For(DialogResult.Cancel)],
        });
        Assert.Equal("Save the changes to Report.docx?", Find<SelectableTextBlock>(window, "HeadingText").Text);
        var links = window.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("rice-command-link")).ToList();
        Assert.Equal(2, links.Count);
        Assert.True(links[0].IsFocused); // the first link has the focus
        Assert.Contains(links[1].GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Your changes are lost.");
        Click(window, links[1]);
        Assert.Equal("discard", Result(dialog));
    }

    [AvaloniaFact]
    public void Radio_buttons_and_the_verification_box_are_read_after_the_dialog()
    {
        var window = Open();
        var options = new DialogOptions
        {
            Message = "Which copy do you keep?",
            RadioButtons = ["Mine", "Theirs", "Both"],
            SelectedRadioIndex = 0,
            VerificationText = "Do the same for the other conflicts",
            Buttons = DialogButtons.OkCancel.ToButtons(),
        };
        var dialog = Show(window, options);
        var radios = window.GetVisualDescendants().OfType<RadioButton>().ToList();
        Assert.Equal(["Mine", "Theirs", "Both"], radios.Select(r => (string)r.Content!));
        Assert.True(radios[0].IsChecked);
        Click(window, radios[2]);
        Assert.False(radios[0].IsChecked);
        var verification = Find<CheckBox>(window, "VerificationBox");
        Assert.True(verification.IsVisible);
        Click(window, verification);
        Click(window, window.GetVisualDescendants().OfType<Button>().First(b => (b.Content as string) == RiceStrings.Ok));
        Assert.Equal(DialogResult.Ok, Result(dialog));
        Assert.Equal(2, options.SelectedRadioIndex);
        Assert.True(options.IsVerificationChecked);
    }

    [AvaloniaFact]
    public void Details_open_and_close()
    {
        var window = Open();
        var dialog = Show(window, new DialogOptions
        {
            Icon = DialogIcon.Error,
            Message = "The file could not be saved.",
            Details = "System.IO.IOException: The disk is full.\n   at Save()",
            Footer = "Free some space and try again.",
        });
        var box = Find<Border>(window, "DetailsBox");
        Assert.False(box.IsVisible);
        Assert.Equal(RiceStrings.DialogShowDetails, Find<TextBlock>(window, "DetailsButtonText").Text);
        Click(window, Find<Button>(window, "DetailsButton"));
        Assert.True(box.IsVisible);
        Assert.Equal(RiceStrings.DialogHideDetails, Find<TextBlock>(window, "DetailsButtonText").Text);
        Assert.Equal("Free some space and try again.", Find<TextBlock>(window, "FooterText").Text);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<CheckBox>(), c => c.Name == "VerificationBox");
        Click(window, window.GetVisualDescendants().OfType<Button>().First(b => (b.Content as string) == RiceStrings.Ok));
        Assert.Equal(DialogResult.Ok, Result(dialog));
    }

    [AvaloniaFact]
    public void The_progress_follows_its_model_and_closes_the_dialog()
    {
        var window = Open();
        var progress = new DialogProgress { Value = 0.25, Text = "Copying 1 of 4 files" };
        var dialog = Show(window, new DialogOptions
        {
            Heading = "Copying files",
            Progress = progress,
            Buttons = [DialogButton.For(DialogResult.Cancel)],
        });
        var bar = Find<ProgressBar>(window, "ProgressBar");
        Assert.Equal(0.25, bar.Value);
        progress.Value = 0.75;
        progress.Text = "Copying 3 of 4 files";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0.75, bar.Value);
        Assert.Equal("Copying 3 of 4 files", Find<TextBlock>(window, "ProgressText").Text);
        progress.IsIndeterminate = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(bar.IsIndeterminate);
        progress.Complete("done");
        Assert.Equal("done", Result(dialog));
    }

    [AvaloniaFact]
    public void A_dialog_without_buttons_has_no_button_row()
    {
        var window = Open();
        var dialog = Show(window, new DialogOptions
        {
            Message = "Pick one",
            CommandLinks = [new DialogCommandLink("First", result: 1), new DialogCommandLink("Second", result: 2)],
            Buttons = [],
        });
        Assert.False(Find<Grid>(window, "BottomRow").IsVisible);
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.Equal(1, Result(dialog)); // Enter on the focused first link
    }
}
