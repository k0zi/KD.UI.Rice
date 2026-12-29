using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Demo;

public partial class ToolBarPage : UserControl
{
    public ToolBarPage()
    {
        InitializeComponent();
        // Every button and menu entry of the page tells what it did.
        AddHandler(Button.ClickEvent, OnClick);
        AddHandler(SplitButton.ClickEvent, OnClick);
        AddHandler(MenuItem.ClickEvent, OnClick);
    }

    private void OnClick(object? sender, RoutedEventArgs e)
    {
        var text = e.Source switch
        {
            RiceToolBarButton { IsCheckable: true } b => $"{b.Content}: {(b.IsChecked ? "on" : "off")}",
            RiceToolBarButton { Flyout: not null } => null,
            RiceToolBarButton b => $"{b.Content}",
            RiceToolBarSplitButton s => $"{s.Content}",
            MenuItem { Header: string header } => header,
            ToggleButton t => $"{ToolTip.GetTip(t)}: {(t.IsChecked == true ? "on" : "off")}",
            Button { Content: string content } => content,
            Button b when ToolTip.GetTip(b) is string tip => tip,
            _ => null,
        };
        if (text is not null)
            LastAction.Text = $"Clicked: {text}";
    }
}
