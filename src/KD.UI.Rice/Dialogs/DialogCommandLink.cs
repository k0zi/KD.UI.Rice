using System.Windows.Input;

namespace KD.UI.Rice.Dialogs;

/// <summary>
/// A command link of a task dialog (<see cref="DialogOptions.CommandLinks"/>): a large button with a title and an
/// explanation below it, like those of the Windows <c>TaskDialog</c> ("Save the changes" / "Your changes are kept").
/// </summary>
public sealed class DialogCommandLink
{
    public DialogCommandLink(string text, string? description = null, object? result = null)
    {
        Text = text;
        Description = description;
        Result = result;
    }

    /// <summary>The title of the link.</summary>
    public string Text { get; set; }

    /// <summary>The explanation below the title.</summary>
    public string? Description { get; set; }

    /// <summary>An <c>IImage</c>, a <c>MaterialIconKind</c> or a string before the text; an arrow when not set.</summary>
    public object? Icon { get; set; }

    /// <summary>Executed when the link is clicked, before the dialog closes; <c>CanExecute</c> enables the link.</summary>
    public ICommand? Command { get; set; }

    public object? CommandParameter { get; set; }

    /// <summary>Value the dialog returns when this link closes it.</summary>
    public object? Result { get; set; }

    /// <summary>Closes the dialog after the command ran. Defaults to true.</summary>
    public bool ClosesDialog { get; set; } = true;
}
