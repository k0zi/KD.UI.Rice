using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Material.Icons;
using Material.Icons.Avalonia;

namespace KD.UI.Rice.Controls;

/// <summary>
/// The overflow menu of a <see cref="RiceToolBar"/>: menu entries that stand for the items left out of the bar. A pick
/// acts as a click on the item; a toggle shows its check; a button with a <c>MenuFlyout</c> becomes a sub menu with
/// copies of its entries; a split button a sub menu with its default action first.
/// </summary>
internal static class ToolBarOverflowMenu
{
    private const double IconSize = 16;

    /// <summary>The item itself, not the presenter that holds a data item.</summary>
    public static Control Unwrap(Control control) => control is ContentPresenter { Child: { } child } ? child : control;

    public static MenuFlyout Build(IEnumerable<Control> items)
    {
        var menu = new MenuFlyout();
        foreach (var item in items)
            menu.Items.Add(CreateEntry(Unwrap(item)));
        TrimSeparators(menu.Items);
        return menu;
    }

    public static Control CreateEntry(Control item) => item switch
    {
        Separator => new Separator(),
        SplitButton split => SplitEntry(split),
        ToggleButton toggle => ToggleEntry(toggle),
        RiceToolBarButton button => ToolBarButtonEntry(button),
        Button button => ButtonEntry(button),
        _ => new MenuItem { Header = TextOf(item), Icon = IconOf(item), IsEnabled = false },
    };

    private static MenuItem ToolBarButtonEntry(RiceToolBarButton button)
    {
        var entry = new MenuItem
        {
            Header = TextOf(button),
            Icon = CopyIcon(button.Icon) ?? IconOf(button.Content),
            IsEnabled = button.IsEffectivelyEnabled,
            InputGesture = button.HotKey,
        };
        if (button.Flyout is MenuFlyout flyout)
        {
            AddCopies(entry, flyout.Items);
            return entry;
        }
        if (button.IsCheckable)
        {
            entry.ToggleType = button.GroupName is null ? MenuItemToggleType.CheckBox : MenuItemToggleType.Radio;
            entry.IsChecked = button.IsChecked;
        }
        entry.Click += (_, _) => button.PerformClick();
        return entry;
    }

    private static MenuItem ButtonEntry(Button button)
    {
        var entry = new MenuItem
        {
            Header = TextOf(button),
            Icon = IconOf(button.Content),
            IsEnabled = button.IsEffectivelyEnabled,
            InputGesture = button.HotKey,
        };
        if (button.Flyout is MenuFlyout flyout)
            AddCopies(entry, flyout.Items);
        else
            entry.Click += (_, _) => Invoke(button);
        return entry;
    }

    private static MenuItem ToggleEntry(ToggleButton toggle)
    {
        var entry = new MenuItem
        {
            Header = TextOf(toggle),
            Icon = IconOf(toggle.Content),
            IsEnabled = toggle.IsEffectivelyEnabled,
            ToggleType = toggle is RadioButton ? MenuItemToggleType.Radio : MenuItemToggleType.CheckBox,
            IsChecked = toggle.IsChecked == true,
        };
        entry.Click += (_, _) =>
        {
            if (ControlAutomationPeer.CreatePeerForElement(toggle) is IToggleProvider provider)
                provider.Toggle();
        };
        return entry;
    }

    private static MenuItem SplitEntry(SplitButton split)
    {
        var entry = new MenuItem
        {
            Header = TextOf(split),
            Icon = split is RiceToolBarSplitButton rice ? CopyIcon(rice.Icon) ?? IconOf(split.Content) : IconOf(split.Content),
            IsEnabled = split.IsEffectivelyEnabled,
        };
        // A menu entry with a sub menu is not clicked: the default action comes first in the sub menu.
        var main = new MenuItem { Header = entry.Header, FontWeight = FontWeight.SemiBold };
        main.Click += (_, _) => Invoke(split);
        entry.Items.Add(main);
        if (split.Flyout is MenuFlyout flyout && flyout.Items.Count > 0)
        {
            entry.Items.Add(new Separator());
            AddCopies(entry, flyout.Items);
        }
        return entry;
    }

    private static void Invoke(Control item)
    {
        switch (item)
        {
            case RiceToolBarSplitButton rice:
                rice.PerformClick();
                break;
            case SplitButton split:
                split.RaiseEvent(new RoutedEventArgs(SplitButton.ClickEvent));
                if (split.Command?.CanExecute(split.CommandParameter) == true)
                    split.Command.Execute(split.CommandParameter);
                break;
            default:
                if (ControlAutomationPeer.CreatePeerForElement(item) is IInvokeProvider provider)
                    provider.Invoke();
                break;
        }
    }

    // Copies of the entries of a menu: a menu entry belongs to one menu only.
    private static void AddCopies(MenuItem parent, IEnumerable<object?> items)
    {
        foreach (var item in items)
        {
            switch (item)
            {
                case Separator:
                    parent.Items.Add(new Separator());
                    break;
                case MenuItem original:
                    parent.Items.Add(Copy(original));
                    break;
                case null:
                    break;
                default:
                    parent.Items.Add(new MenuItem { Header = item.ToString(), IsEnabled = false });
                    break;
            }
        }
        TrimSeparators(parent.Items);
    }

    private static MenuItem Copy(MenuItem original)
    {
        var copy = new MenuItem
        {
            Header = original.Header is string or null ? original.Header : TextOf(original.Header),
            Icon = CopyIcon(original.Icon),
            Command = original.Command,
            CommandParameter = original.CommandParameter,
            IsEnabled = original.IsEnabled,
            ToggleType = original.ToggleType,
            IsChecked = original.IsChecked,
            InputGesture = original.InputGesture,
        };
        if (original.Items.Count > 0)
        {
            AddCopies(copy, original.Items);
            return copy;
        }
        copy.Click += (_, _) =>
        {
            if (original.ToggleType == MenuItemToggleType.CheckBox)
                original.IsChecked = !original.IsChecked;
            else if (original.ToggleType == MenuItemToggleType.Radio)
                original.IsChecked = true;
            // The copy runs the command; the original's Click handlers run too.
            original.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        };
        return copy;
    }

    /// <summary>No separator at either end of a menu, nor two in a row.</summary>
    internal static void TrimSeparators(ItemCollection items)
    {
        for (var i = items.Count - 1; i >= 0; i--)
        {
            if (items[i] is Separator && (i == items.Count - 1 || i == 0 || items[i - 1] is Separator))
                items.RemoveAt(i);
        }
        if (items.Count > 0 && items[^1] is Separator)
            items.RemoveAt(items.Count - 1);
    }

    /// <summary>The name of an item in the menu: its text, else its tool tip, its automation name or its name.</summary>
    internal static string? TextOf(object? item) => item switch
    {
        null => null,
        Control control => OwnText(control)
                           ?? ToolTip.GetTip(control) as string
                           ?? (AutomationProperties.GetName(control) is { Length: > 0 } name ? name : null)
                           ?? control.Name,
        _ => item.ToString(),
    };

    // The text a control shows, if any.
    private static string? OwnText(object? item) => item switch
    {
        string text => text,
        TextBlock { Text: { Length: > 0 } text } => text,
        ContentControl content => OwnText(content.Content),
        Panel panel => panel.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text).FirstOrDefault(t => !string.IsNullOrEmpty(t)),
        _ => null,
    };

    // The icon in a button's content (an icon only button, or an icon next to a text), copied for the menu.
    private static Control? IconOf(object? content) => content switch
    {
        Control control when CopyIcon(control) is { } icon => icon,
        ContentControl { Content: Control inner } => IconOf(inner),
        Panel panel => panel.GetLogicalDescendants().OfType<Control>().Select(CopyIcon).FirstOrDefault(i => i is not null),
        _ => null,
    };

    private static Control? CopyIcon(object? icon) => icon switch
    {
        MaterialIconKind kind => new MaterialIcon { Kind = kind, Width = IconSize, Height = IconSize },
        MaterialIcon material => new MaterialIcon { Kind = material.Kind, Width = IconSize, Height = IconSize },
        IImage image => new Image { Source = image, Width = IconSize, Height = IconSize },
        Image { Source: { } source } => new Image { Source = source, Width = IconSize, Height = IconSize },
        PathIcon { Data: { } data } => new PathIcon { Data = data, Width = IconSize, Height = IconSize },
        string text => new TextBlock { Text = text },
        _ => null,
    };
}
