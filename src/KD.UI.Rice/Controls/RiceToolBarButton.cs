using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.VisualTree;

namespace KD.UI.Rice.Controls;

/// <summary>What a <see cref="RiceToolBarButton"/> or <see cref="RiceToolBarSplitButton"/> shows.</summary>
public enum RiceToolBarDisplayStyle
{
    /// <summary>The icon and the text (only the one that is set).</summary>
    IconAndText,
    /// <summary>Only the icon; the text becomes the tool tip when none is set.</summary>
    Icon,
    /// <summary>Only the text.</summary>
    Text,
}

/// <summary>
/// A flat button of a <see cref="RiceToolBar"/>: <see cref="Icon"/> and text
/// (the content), shown as <see cref="DisplayStyle"/> says. <see cref="IsCheckable"/> makes it stay pressed
/// (<see cref="IsChecked"/>, e.g. Bold); with a <see cref="GroupName"/> the checkable buttons of a bar work as radio
/// buttons. With a <c>Flyout</c> (a <c>MenuFlyout</c>) it is a drop down button.
/// </summary>
public class RiceToolBarButton : Button
{
    public static readonly StyledProperty<object?> IconProperty =
        RiceCard.IconProperty.AddOwner<RiceToolBarButton>();

    public static readonly StyledProperty<RiceToolBarDisplayStyle> DisplayStyleProperty =
        AvaloniaProperty.Register<RiceToolBarButton, RiceToolBarDisplayStyle>(nameof(DisplayStyle));

    /// <summary>A click checks and unchecks the button.</summary>
    public static readonly StyledProperty<bool> IsCheckableProperty =
        AvaloniaProperty.Register<RiceToolBarButton, bool>(nameof(IsCheckable));

    public static readonly StyledProperty<bool> IsCheckedProperty =
        AvaloniaProperty.Register<RiceToolBarButton, bool>(nameof(IsChecked), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Checkable buttons of the same bar with this name work as radio buttons.</summary>
    public static readonly StyledProperty<string?> GroupNameProperty =
        AvaloniaProperty.Register<RiceToolBarButton, string?>(nameof(GroupName));

    private string? _givenTip;

    public RiceToolBarButton()
    {
        UpdatePseudoClasses();
    }

    /// <summary>An <c>IImage</c>, a <c>MaterialIconKind</c>, a string (e.g. an emoji) or any control.</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public RiceToolBarDisplayStyle DisplayStyle
    {
        get => GetValue(DisplayStyleProperty);
        set => SetValue(DisplayStyleProperty, value);
    }

    /// <inheritdoc cref="IsCheckableProperty"/>
    public bool IsCheckable
    {
        get => GetValue(IsCheckableProperty);
        set => SetValue(IsCheckableProperty, value);
    }

    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <inheritdoc cref="GroupNameProperty"/>
    public string? GroupName
    {
        get => GetValue(GroupNameProperty);
        set => SetValue(GroupNameProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(RiceToolBarButton);

    /// <summary>Acts as a click: checks the button when checkable, raises <c>Click</c>, runs the <c>Command</c>.</summary>
    public void PerformClick() => OnClick();

    protected override void OnClick()
    {
        if (IsCheckable)
            // A radio button is not unchecked by a click on it.
            IsChecked = GroupName is not null || !IsChecked;
        base.OnClick();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DisplayStyleProperty || change.Property == IconProperty || change.Property == ContentProperty
            || change.Property == FlyoutProperty || change.Property == IsCheckedProperty)
            UpdatePseudoClasses();
        if (change.Property == DisplayStyleProperty || change.Property == ContentProperty)
            UpdateTip();
        if (change.Property == IsCheckedProperty && IsChecked && GroupName is not null && this.GetVisualParent() is Panel panel)
        {
            foreach (var other in panel.Children.OfType<RiceToolBarButton>())
            {
                if (other != this && other.GroupName == GroupName)
                    other.IsChecked = false;
            }
        }
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":icon-only", DisplayStyle == RiceToolBarDisplayStyle.Icon || (Content is null && Icon is not null));
        PseudoClasses.Set(":text-only", DisplayStyle == RiceToolBarDisplayStyle.Text || Icon is null);
        PseudoClasses.Set(":dropdown", Flyout is not null);
        PseudoClasses.Set(":checked", IsChecked);
    }

    // An icon only button tells its text in a tool tip, unless it has one of its own.
    private void UpdateTip()
    {
        var tip = ToolTip.GetTip(this);
        if (DisplayStyle == RiceToolBarDisplayStyle.Icon && Content is string text)
        {
            if (tip is null || Equals(tip, _givenTip))
            {
                ToolTip.SetTip(this, text);
                _givenTip = text;
            }
        }
        else if (_givenTip is not null)
        {
            if (Equals(tip, _givenTip))
                ClearValue(ToolTip.TipProperty);
            _givenTip = null;
        }
    }
}

/// <summary>
/// A split button of a <see cref="RiceToolBar"/>: the main part runs the
/// default action (<c>Click</c>, <c>Command</c>), the arrow opens the <c>Flyout</c>. <see cref="Icon"/> and text (the
/// content), shown as <see cref="DisplayStyle"/> says.
/// </summary>
public class RiceToolBarSplitButton : SplitButton
{
    public static readonly StyledProperty<object?> IconProperty =
        RiceCard.IconProperty.AddOwner<RiceToolBarSplitButton>();

    public static readonly StyledProperty<RiceToolBarDisplayStyle> DisplayStyleProperty =
        RiceToolBarButton.DisplayStyleProperty.AddOwner<RiceToolBarSplitButton>();

    public RiceToolBarSplitButton()
    {
        UpdateDisplayClasses();
    }

    /// <summary>An <c>IImage</c>, a <c>MaterialIconKind</c>, a string (e.g. an emoji) or any control.</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public RiceToolBarDisplayStyle DisplayStyle
    {
        get => GetValue(DisplayStyleProperty);
        set => SetValue(DisplayStyleProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(RiceToolBarSplitButton);

    /// <summary>Acts as a click on the main part: raises <c>Click</c>, runs the <c>Command</c>.</summary>
    public void PerformClick() => OnClickPrimary(null);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DisplayStyleProperty || change.Property == IconProperty || change.Property == ContentProperty)
            UpdateDisplayClasses();
    }

    private void UpdateDisplayClasses()
    {
        PseudoClasses.Set(":icon-only", DisplayStyle == RiceToolBarDisplayStyle.Icon || (Content is null && Icon is not null));
        PseudoClasses.Set(":text-only", DisplayStyle == RiceToolBarDisplayStyle.Text || Icon is null);
    }
}
