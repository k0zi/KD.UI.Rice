using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using KD.UI.Rice.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Material.Icons;
using Material.Icons.Avalonia;

namespace KD.UI.Rice.Dialogs;

/// <summary>
/// The inside of a dialog: an optional icon, the message, optional custom content and the buttons. Shown by a
/// <see cref="RiceDialogWindow"/> or, where there are no windows, by a <see cref="RiceDialogOverlay"/>.
/// </summary>
internal partial class RiceDialogView : UserControl
{
    private readonly List<(Button Control, DialogButton Button)> _buttons = [];
    private readonly IDialogContent? _dialogContent;
    private readonly DialogOptions _options;
    private CheckBox? _verification;
    private Border? _detailsBox;
    private MaterialIcon? _detailsChevron;
    private TextBlock? _detailsButtonText;

    // Required by the XAML loader / designer.
    public RiceDialogView() : this(new DialogOptions())
    {
    }

    /// <param name="options">What to show.</param>
    /// <param name="renderScaling">Scaling of the screen, for the size of the icon.</param>
    /// <param name="answersKeys">
    /// The buttons answer Enter and Esc themselves, wherever the focus is in the window. An overlay shares its window
    /// with the content below (and with other dialogs), so it handles the keys instead.
    /// </param>
    public RiceDialogView(DialogOptions options, double renderScaling = 1, bool answersKeys = true)
    {
        InitializeComponent();
        _options = options;
        ShowIcon(options.Icon, renderScaling);
        HeadingText.Text = options.Heading;
        HeadingText.IsVisible = !string.IsNullOrEmpty(options.Heading);
        MessageText.Text = options.Message;
        MessageText.IsVisible = !string.IsNullOrEmpty(options.Message);
        ContentHost.Content = options.Content;
        ContentHost.ContentTemplate = options.ContentTemplate;
        ContentHost.IsVisible = options.Content is not null;

        foreach (var button in options.Buttons)
        {
            var control = CreateButton(button, answersKeys);
            _buttons.Add((control, button));
            ButtonsPanel.Children.Add(control);
            if (button.IsCancel)
                CancelResult = button.Result;
        }

        ShowRadioButtons(options);
        ShowCommandLinks(options);
        ShowVerification(options);
        ShowDetails(options);
        ShowProgress(options);
        FooterText.Text = options.Footer;
        FooterText.IsVisible = !string.IsNullOrEmpty(options.Footer);
        BottomRow.IsVisible = options.Buttons.Count > 0 || _verification is not null;

        _dialogContent = options.Content as IDialogContent ?? (options.Content as Control)?.DataContext as IDialogContent;
        if (_dialogContent is not null)
            _dialogContent.CloseRequested += OnCloseRequested;
    }

    /// <summary>The result of a dialog closed without a button: that of the Esc button, else <see cref="DialogResult.None"/>.</summary>
    public object? CancelResult { get; } = DialogResult.None;

    /// <summary>A button or the content closes the dialog; the argument is the result.</summary>
    public event EventHandler<object?>? CloseRequested;

    public bool HasCancelButton => _buttons.Any(b => b.Button.IsCancel);

    /// <summary>Lets go of the content's view model once the dialog is closed.</summary>
    public void Release()
    {
        if (_dialogContent is not null)
            _dialogContent.CloseRequested -= OnCloseRequested;
        if (_options.Progress is { } progress)
        {
            progress.PropertyChanged -= OnProgressChanged;
            progress.Completed -= OnProgressCompleted;
        }
    }

    // Task dialog parts: the radio buttons, the command links, the verification box, the details and the progress.

    private void ShowRadioButtons(DialogOptions options)
    {
        RadioPanel.IsVisible = options.RadioButtons.Count > 0;
        var group = "rice-dialog-" + Guid.NewGuid().ToString("N");
        for (var i = 0; i < options.RadioButtons.Count; i++)
        {
            var index = i;
            var radio = new RadioButton { Content = options.RadioButtons[i], GroupName = group, IsChecked = i == options.SelectedRadioIndex };
            radio.IsCheckedChanged += (_, _) =>
            {
                if (radio.IsChecked == true)
                    options.SelectedRadioIndex = index;
            };
            RadioPanel.Children.Add(radio);
        }
    }

    private void ShowCommandLinks(DialogOptions options)
    {
        CommandLinksPanel.IsVisible = options.CommandLinks.Count > 0;
        foreach (var link in options.CommandLinks)
        {
            var text = new StackPanel { Spacing = 2 };
            text.Children.Add(new TextBlock { Text = link.Text, Classes = { "title" } });
            if (!string.IsNullOrEmpty(link.Description))
                text.Children.Add(new TextBlock { Text = link.Description, Classes = { "description" } });
            var icon = new RiceIconPresenter
            {
                Content = link.Icon ?? MaterialIconKind.ArrowRight,
                Width = 20,
                Height = 20,
                Margin = new Thickness(0, 1, 10, 0),
                VerticalAlignment = VerticalAlignment.Top,
                Classes = { "icon" },
            };
            var row = new DockPanel { Children = { icon, text } };
            DockPanel.SetDock(icon, Dock.Left);
            var button = new Button
            {
                Content = row,
                Command = new LinkCommand(this, link),
                CommandParameter = link.CommandParameter,
                Classes = { "rice-command-link" },
            };
            Avalonia.Automation.AutomationProperties.SetName(button, link.Text);
            if (!string.IsNullOrEmpty(link.Description))
                Avalonia.Automation.AutomationProperties.SetHelpText(button, link.Description);
            CommandLinksPanel.Children.Add(button);
        }
    }

    private void ShowVerification(DialogOptions options)
    {
        if (string.IsNullOrEmpty(options.VerificationText))
            return;
        _verification = new CheckBox { Name = "VerificationBox", Content = options.VerificationText, IsChecked = options.IsVerificationChecked };
        _verification.IsCheckedChanged += (_, _) => options.IsVerificationChecked = _verification.IsChecked == true;
        VerificationHost.Children.Add(_verification);
    }

    private void ShowDetails(DialogOptions options)
    {
        if (string.IsNullOrEmpty(options.Details))
            return;
        _detailsChevron = new MaterialIcon { Name = "DetailsChevron", Width = 16, Height = 16 };
        _detailsButtonText = new TextBlock { Name = "DetailsButtonText" };
        var button = new Button
        {
            Name = "DetailsButton",
            HorizontalAlignment = HorizontalAlignment.Left,
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { _detailsChevron, _detailsButtonText } },
        };
        button.Click += (_, _) => SetDetailsExpanded(_detailsBox?.IsVisible != true);
        _detailsBox = new Border
        {
            Name = "DetailsBox",
            Padding = new Thickness(10, 8),
            CornerRadius = new CornerRadius(6),
            MaxHeight = 220,
            BorderThickness = new Thickness(1),
            Child = new ScrollViewer
            {
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                Content = new SelectableTextBlock
                {
                    Name = "DetailsText",
                    Text = options.Details,
                    FontSize = 12,
                    FontFamily = new Avalonia.Media.FontFamily("Cascadia Mono, Consolas, JetBrains Mono, DejaVu Sans Mono, Liberation Mono, Noto Sans Mono, monospace"),
                },
            },
        };
        _detailsBox.Bind(Border.BackgroundProperty, _detailsBox.GetResourceObservable("RiceSurfaceAltBrush"));
        _detailsBox.Bind(Border.BorderBrushProperty, _detailsBox.GetResourceObservable("RiceBorderBrush"));
        DetailsPanel.Children.Add(button);
        DetailsPanel.Children.Add(_detailsBox);
        DetailsPanel.IsVisible = true;
        SetDetailsExpanded(options.IsDetailsExpanded);
    }

    private void SetDetailsExpanded(bool expanded)
    {
        if (_detailsBox is null || _detailsChevron is null || _detailsButtonText is null)
            return;
        _detailsBox.IsVisible = expanded;
        _detailsChevron.Kind = expanded ? MaterialIconKind.ChevronUp : MaterialIconKind.ChevronDown;
        _detailsButtonText.Text = expanded ? RiceStrings.DialogHideDetails : RiceStrings.DialogShowDetails;
        _options.IsDetailsExpanded = expanded;
    }

    private void ShowProgress(DialogOptions options)
    {
        ProgressPanel.IsVisible = options.Progress is not null;
        if (options.Progress is not { } progress)
            return;
        UpdateProgress();
        progress.PropertyChanged += OnProgressChanged;
        progress.Completed += OnProgressCompleted;
    }

    // The progress may change on any thread.
    private void OnProgressChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) =>
        Avalonia.Threading.Dispatcher.UIThread.Post(UpdateProgress);

    private void OnProgressCompleted(object? sender, object? result) =>
        Avalonia.Threading.Dispatcher.UIThread.Post(() => CloseRequested?.Invoke(this, result));

    private void UpdateProgress()
    {
        if (_options.Progress is not { } progress)
            return;
        ProgressBar.IsIndeterminate = progress.IsIndeterminate;
        ProgressBar.Value = progress.Value;
        ProgressText.Text = progress.Text;
        ProgressText.IsVisible = !string.IsNullOrEmpty(progress.Text);
    }

    /// <summary>Clicks the default or the cancel button; false when there is none or it is disabled.</summary>
    public bool Click(bool cancel)
    {
        var (control, _) = _buttons.FirstOrDefault(b => cancel ? b.Button.IsCancel : b.Button.IsDefault);
        if (control is not { IsEffectivelyEnabled: true, Command: { } command } || !command.CanExecute(control.CommandParameter))
            return false;
        command.Execute(control.CommandParameter);
        return true;
    }

    /// <summary>Focuses the first field of the content (or the first command link), else the default button, unless the content took the focus itself.</summary>
    public void FocusFirst(InputElement fallback)
    {
        if (IsKeyboardFocusWithin)
            return;
        var field = ContentHost.GetVisualDescendants().OfType<InputElement>()
            .FirstOrDefault(i => i is { Focusable: true, IsTabStop: true, IsEffectivelyEnabled: true, IsEffectivelyVisible: true })
            ?? CommandLinksPanel.Children.OfType<Button>().FirstOrDefault(b => b.IsEffectivelyEnabled);
        var button = _buttons.FirstOrDefault(b => b.Button.IsDefault).Control ?? _buttons.FirstOrDefault().Control;
        if (field?.Focus() != true && button?.Focus() != true)
            fallback.Focus();
    }

    private void OnCloseRequested(object? sender, object? result) => CloseRequested?.Invoke(this, result);

    private void ShowIcon(DialogIcon icon, double renderScaling)
    {
        IconPresenter.IsVisible = icon != DialogIcon.None;
        if (icon == DialogIcon.None)
            return;
        var image = SystemDialogIcons.Get(icon, (int)IconPresenter.Width, renderScaling);
        if (image is not null)
        {
            IconPresenter.Content = image;
            return;
        }
        (IconPresenter.Content, var colorClass) = icon switch
        {
            DialogIcon.Question => (MaterialIconKind.HelpCircle, "accent"),
            DialogIcon.Information => (MaterialIconKind.Information, "accent"),
            DialogIcon.Warning => (MaterialIconKind.Alert, "warning"),
            _ => (MaterialIconKind.CloseCircle, "danger"),
        };
        IconPresenter.Classes.Add(colorClass);
    }

    private Button CreateButton(DialogButton button, bool answersKeys)
    {
        var control = new Button
        {
            Content = button.Text,
            MinWidth = 88,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            IsDefault = answersKeys && button.IsDefault,
            IsCancel = answersKeys && button.IsCancel,
            Command = new ButtonCommand(this, button),
            CommandParameter = button.CommandParameter,
        };
        control.Classes.Set("accent", button.IsAccent);
        return control;
    }

    // Runs the link's own command first, then closes the dialog with its result.
    private sealed class LinkCommand(RiceDialogView view, DialogCommandLink link) : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add
            {
                if (link.Command is not null)
                    link.Command.CanExecuteChanged += value;
            }
            remove
            {
                if (link.Command is not null)
                    link.Command.CanExecuteChanged -= value;
            }
        }

        public bool CanExecute(object? parameter) => link.Command?.CanExecute(parameter) ?? true;

        public void Execute(object? parameter)
        {
            link.Command?.Execute(parameter);
            if (link.ClosesDialog)
                view.CloseRequested?.Invoke(view, link.Result);
        }
    }

    // Runs the button's own command first, then closes the dialog; CanExecute comes from the button's command.
    private sealed class ButtonCommand(RiceDialogView view, DialogButton button) : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add
            {
                if (button.Command is not null)
                    button.Command.CanExecuteChanged += value;
            }
            remove
            {
                if (button.Command is not null)
                    button.Command.CanExecuteChanged -= value;
            }
        }

        public bool CanExecute(object? parameter) => button.Command?.CanExecute(parameter) ?? true;

        public void Execute(object? parameter)
        {
            button.Command?.Execute(parameter);
            if (button.ClosesDialog)
                view.CloseRequested?.Invoke(view, button.Result);
        }
    }
}
