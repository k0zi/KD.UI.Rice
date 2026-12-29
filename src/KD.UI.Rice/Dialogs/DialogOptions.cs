using Avalonia.Controls.Templates;

namespace KD.UI.Rice.Dialogs;

/// <summary>Everything a dialog shows, and where.</summary>
public sealed class DialogOptions
{
    /// <summary>Window title; not displayed (the dialog has no title bar), used by the task switcher and screen readers.</summary>
    public string? Title { get; set; }

    /// <summary>The main line above the message, larger (the "main instruction" of a task dialog).</summary>
    public string? Heading { get; set; }

    public string? Message { get; set; }

    public DialogIcon Icon { get; set; }

    /// <summary>Custom content below the message: a control, or a view model shown through <see cref="ContentTemplate"/> or the application's data templates.</summary>
    public object? Content { get; set; }

    public IDataTemplate? ContentTemplate { get; set; }

    public IReadOnlyList<DialogButton> Buttons { get; set; } = DialogButtons.Ok.ToButtons();

    public double Width { get; set; } = 420;

    public double MaxWidth { get; set; } = double.PositiveInfinity;

    /// <summary>A window of its own or a layer over the owner's content. Default: a window where there are windows.</summary>
    public DialogPresentation Presentation { get; set; }

    /// <summary>A click beside a dialog shown over the content answers it like Esc. Default false.</summary>
    public bool CloseOnOverlayClick { get; set; }

    /// <summary>Large buttons with a title and an explanation, one below the other, below the message (a task dialog's command links).</summary>
    public IReadOnlyList<DialogCommandLink> CommandLinks { get; set; } = [];

    /// <summary>Choices as radio buttons below the message; the chosen one is in <see cref="SelectedRadioIndex"/> after the dialog.</summary>
    public IReadOnlyList<string> RadioButtons { get; set; } = [];

    /// <summary>The chosen radio button: set it before the dialog, read it after (-1: none).</summary>
    public int SelectedRadioIndex { get; set; }

    /// <summary>The text of a check box next to the buttons ("Do not ask again"); none when null.</summary>
    public string? VerificationText { get; set; }

    /// <summary>The verification check box: set it before the dialog, read it after.</summary>
    public bool IsVerificationChecked { get; set; }

    /// <summary>More text behind "Show details" (e.g. an exception), selectable.</summary>
    public string? Details { get; set; }

    /// <summary>The details are shown when the dialog opens.</summary>
    public bool IsDetailsExpanded { get; set; }

    /// <summary>A progress bar below the message; its <see cref="DialogProgress.Complete"/> closes the dialog.</summary>
    public DialogProgress? Progress { get; set; }

    /// <summary>A small line at the bottom of the dialog, below the buttons.</summary>
    public string? Footer { get; set; }
}
