using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace KD.UI.Rice.Dialogs;

/// <summary>
/// The progress bar of a task dialog (<see cref="DialogOptions.Progress"/>): change <see cref="Value"/>,
/// <see cref="IsIndeterminate"/> and <see cref="Text"/> while the dialog is open (from any thread), then
/// <see cref="Complete"/> closes the dialog with a result.
/// </summary>
public sealed class DialogProgress : INotifyPropertyChanged
{
    private double _value;
    private bool _isIndeterminate;
    private string? _text;

    /// <summary>The progress, 0 to 1.</summary>
    public double Value
    {
        get => _value;
        set => Set(ref _value, Math.Clamp(value, 0, 1));
    }

    /// <summary>The bar moves without a value: the end is not known.</summary>
    public bool IsIndeterminate
    {
        get => _isIndeterminate;
        set => Set(ref _isIndeterminate, value);
    }

    /// <summary>A line below the bar ("Copying 3 of 12 files").</summary>
    public string? Text
    {
        get => _text;
        set => Set(ref _text, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The dialog is to close: the argument is its result.</summary>
    public event EventHandler<object?>? Completed;

    /// <summary>Closes the dialog that shows this progress, with a result.</summary>
    public void Complete(object? result = null) => Completed?.Invoke(this, result);

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
