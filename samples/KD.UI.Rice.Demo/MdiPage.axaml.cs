using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using KD.UI.Rice.Controls;
using Material.Icons;

namespace KD.UI.Rice.Demo;

public partial class MdiPage : UserControl
{
    private int _count;

    public MdiPage()
    {
        InitializeComponent();

        Host.AttachWindowMenu(WindowMenu);
        NewItem.Click += (_, _) => AddDocument();
        NewNotesItem.Click += (_, _) => AddNotes();
        KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.N, KeyModifiers.Control), Command = new RelayCommand(AddDocument) });
        Host.PropertyChanged += (_, e) =>
        {
            if (e.Property == RiceMdiHost.ActiveWindowProperty)
                ShowStatus();
        };
        Host.WindowClosed += (_, _) => ShowStatus();

        AddDocument("Quarterly report", "Sales grew by 12% this quarter. The new regions brought a third of the growth.");
        AddDocument("Meeting notes", "– Release on Friday\n– Docs to review\n– Next meeting: Tuesday 10:00");
        AddNotes();
    }

    private void AddDocument() => AddDocument($"Document {_count + 1}", "");

    private void AddDocument(string title, string text)
    {
        _count++;
        Host.Items.Add(new RiceMdiWindow
        {
            Title = title,
            Icon = MaterialIconKind.FileDocumentOutline,
            Content = new TextBox
            {
                Text = text,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                BorderThickness = new Avalonia.Thickness(0),
                Background = Brushes.Transparent,
                CornerRadius = new Avalonia.CornerRadius(0),
            },
        });
    }

    private void AddNotes()
    {
        _count++;
        Host.Items.Add(new RiceMdiWindow
        {
            Title = "Sticky notes",
            Icon = MaterialIconKind.NoteOutline,
            Size = new Avalonia.Size(260, 200),
            CanMaximize = false,
            Left = 470,
            Top = 20,
            Content = new TextBlock
            {
                Margin = new Avalonia.Thickness(12),
                TextWrapping = TextWrapping.Wrap,
                Text = "This window cannot be maximized (CanMaximize = false).",
            },
        });
    }

    private void ShowStatus() =>
        Status.Text = $"{Host.ItemCount} windows · active: {Host.ActiveWindow?.Title ?? "none"}";

    private sealed class RelayCommand(Action action) : System.Windows.Input.ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => action();
    }
}
