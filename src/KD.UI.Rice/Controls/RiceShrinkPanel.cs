using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace KD.UI.Rice.Controls;

/// <summary>
/// A row of buttons (or any controls) as wide as their text, like a tool bar. When the row does not fit, the widest
/// ones give way first, down to <see cref="MinItemWidth"/>: their text is cut with an ellipsis (Rice's styles trim the
/// text of the buttons, toggle buttons and text blocks of this panel) and, when it is a plain text, it is shown whole
/// in a tool tip. <see cref="GetIsShrunk"/> tells which ones are narrower than they want.
/// </summary>
public class RiceShrinkPanel : Panel
{
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<RiceShrinkPanel, double>(nameof(Spacing), 4);

    public static readonly StyledProperty<double> MinItemWidthProperty =
        AvaloniaProperty.Register<RiceShrinkPanel, double>(nameof(MinItemWidth), 48);

    /// <summary>A child does not give way below its own width (an icon button, the last word of a label).</summary>
    public static readonly AttachedProperty<bool> KeepsWidthProperty =
        AvaloniaProperty.RegisterAttached<RiceShrinkPanel, Control, bool>("KeepsWidth");

    /// <summary>The child is narrower than it wants: its text is cut.</summary>
    public static readonly AttachedProperty<bool> IsShrunkProperty =
        AvaloniaProperty.RegisterAttached<RiceShrinkPanel, Control, bool>("IsShrunk");

    /// <summary>The tool tip this panel gave a child, so it takes back only its own.</summary>
    private static readonly AttachedProperty<string?> GivenTipProperty =
        AvaloniaProperty.RegisterAttached<RiceShrinkPanel, Control, string?>("GivenTip");

    static RiceShrinkPanel()
    {
        AffectsMeasure<RiceShrinkPanel>(SpacingProperty, MinItemWidthProperty);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>The narrowest a shrinking child gets (unless it wants less). Default 48.</summary>
    public double MinItemWidth
    {
        get => GetValue(MinItemWidthProperty);
        set => SetValue(MinItemWidthProperty, value);
    }

    public static bool GetKeepsWidth(Control control) => control.GetValue(KeepsWidthProperty);

    public static void SetKeepsWidth(Control control, bool value) => control.SetValue(KeepsWidthProperty, value);

    public static bool GetIsShrunk(Control control) => control.GetValue(IsShrunkProperty);

    private double[] _widths = [];

    protected override Size MeasureOverride(Size availableSize)
    {
        var children = Children.Where(c => c.IsVisible).ToList();
        var wanted = new double[children.Count];
        var height = 0.0;
        foreach (var (child, i) in children.Select((c, i) => (c, i)))
        {
            child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            wanted[i] = child.DesiredSize.Width;
        }
        var gaps = Math.Max(0, children.Count - 1) * Spacing;
        var widths = Fit(children, wanted, availableSize.Width - gaps);
        for (var i = 0; i < children.Count; i++)
        {
            var shrunk = widths[i] < wanted[i] - 0.5;
            if (shrunk)
                children[i].Measure(new Size(widths[i], availableSize.Height));
            SetShrunk(children[i], shrunk);
            height = Math.Max(height, children[i].DesiredSize.Height);
        }
        _widths = widths;
        return new Size(Math.Min(widths.Sum() + gaps, wanted.Sum() + gaps), height);
    }

    /// <summary>
    /// The widths of the children in this room: as wanted when they fit; else every shrinking child is held to one
    /// cap, the widest given way first, not below <see cref="MinItemWidth"/>.
    /// </summary>
    private double[] Fit(List<Control> children, double[] wanted, double room)
    {
        var widths = (double[])wanted.Clone();
        if (!double.IsFinite(room) || wanted.Sum() <= room)
            return widths;
        var floors = children.Select((c, i) => GetKeepsWidth(c) ? wanted[i] : Math.Min(wanted[i], MinItemWidth)).ToArray();
        if (floors.Sum() >= room)
            return floors;
        // The cap: the widest width every shrinking child can have so that all fit (found by halving).
        double low = 0, high = wanted.Max();
        for (var step = 0; step < 40; step++)
        {
            var cap = (low + high) / 2;
            var total = 0.0;
            for (var i = 0; i < wanted.Length; i++)
                total += Math.Max(floors[i], Math.Min(wanted[i], cap));
            if (total > room)
                high = cap;
            else
                low = cap;
        }
        for (var i = 0; i < wanted.Length; i++)
            widths[i] = Math.Max(floors[i], Math.Min(wanted[i], Math.Floor(low)));
        return widths;
    }

    private static void SetShrunk(Control child, bool shrunk)
    {
        child.SetValue(IsShrunkProperty, shrunk);
        var text = child switch
        {
            ContentControl { Content: string s } => s,
            TextBlock { Text: { } t } => t,
            _ => null,
        };
        var given = child.GetValue(GivenTipProperty);
        if (shrunk && text is not null && (ToolTip.GetTip(child) is null || Equals(ToolTip.GetTip(child), given)))
        {
            ToolTip.SetTip(child, text);
            child.SetValue(GivenTipProperty, text);
        }
        else if (!shrunk && given is not null)
        {
            if (Equals(ToolTip.GetTip(child), given))
                child.ClearValue(ToolTip.TipProperty);
            child.ClearValue(GivenTipProperty);
        }
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var x = 0.0;
        var children = Children.Where(c => c.IsVisible).ToList();
        for (var i = 0; i < children.Count && i < _widths.Length; i++)
        {
            var child = children[i];
            var width = _widths[i];
            var y = child.VerticalAlignment switch
            {
                VerticalAlignment.Top => 0,
                VerticalAlignment.Bottom => finalSize.Height - child.DesiredSize.Height,
                VerticalAlignment.Center => (finalSize.Height - child.DesiredSize.Height) / 2,
                _ => 0,
            };
            var height = child.VerticalAlignment == VerticalAlignment.Stretch ? finalSize.Height : child.DesiredSize.Height;
            child.Arrange(new Rect(x, y, width, height));
            x += width + Spacing;
        }
        return finalSize;
    }
}
