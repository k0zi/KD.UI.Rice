using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;
using Calendar = Avalonia.Controls.Calendar;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>The date and time picker: fields edited one by one, the check box and the drop-down.</summary>
public class DateTimePickerViewTests
{
    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, RiceDateTimePicker Picker) Show(Action<RiceDateTimePicker>? setup = null)
    {
        var picker = new RiceDateTimePicker
        {
            Culture = CultureInfo.InvariantCulture,
            Format = RiceDateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            Value = new DateTime(2026, 12, 23, 14, 30, 0),
        };
        setup?.Invoke(picker);
        var window = new Window { Width = 500, Height = 500, Content = new StackPanel { Children = { picker, new TextBox() } } };
        window.Show();
        Layout(window);
        return (window, picker);
    }

    private static Border Segment(RiceDateTimePicker picker, int index) =>
        picker.GetVisualDescendants().OfType<StackPanel>().First(p => p.Name == "PART_Segments").Children.OfType<Border>().ElementAt(index);

    private static void Press(Window window, Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        Layout(window);
    }

    private static void TypeText(Window window, string text)
    {
        window.KeyTextInput(text);
        Layout(window);
    }

    private static void Click(Window window, Visual target)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Layout(window);
    }

    [AvaloniaFact]
    public void The_fields_show_the_value_in_the_format()
    {
        var (_, picker) = Show();
        Assert.Equal("2026-12-23 14:30", picker.Text);
        Assert.Equal("2026", ((TextBlock)Segment(picker, 0).Child!).Text);
        Assert.Contains("editable", Segment(picker, 0).Classes);
        Assert.DoesNotContain("editable", Segment(picker, 1).Classes);
        picker.Format = RiceDateTimePickerFormat.Long;
        Assert.Equal("Wednesday, 23 December 2026", picker.Text);
    }

    [AvaloniaFact]
    public void The_arrow_keys_move_between_the_fields_and_step_them()
    {
        var (window, picker) = Show();
        picker.Focus();
        Layout(window);
        Assert.Equal(0, picker.ActiveSegment);
        Assert.NotNull(Segment(picker, 0).Background);
        Press(window, Key.Right);
        Assert.Equal(2, picker.ActiveSegment);
        Press(window, Key.Up);
        Assert.Equal(new DateTime(2026, 1, 23, 14, 30, 0), picker.Value); // December wraps to January, same year
        Press(window, Key.End);
        Press(window, Key.Down);
        Assert.Equal(new DateTime(2026, 1, 23, 14, 29, 0), picker.Value);
        Assert.Null(Segment(picker, 2).Background);
    }

    [AvaloniaFact]
    public void Typing_digits_fills_a_field_and_goes_on_to_the_next()
    {
        var (window, picker) = Show();
        picker.Focus();
        TypeText(window, "2027");
        Assert.Equal(2027, picker.Value!.Value.Year);
        Assert.Equal(2, picker.ActiveSegment);
        TypeText(window, "3");
        Assert.Equal(3, picker.Value.Value.Month);
        Assert.Equal(4, picker.ActiveSegment); // 3 cannot be followed: on to the day
        TypeText(window, "05");
        TypeText(window, "9");
        Assert.Equal(new DateTime(2027, 3, 5, 9, 30, 0), picker.Value);
        Assert.Equal(8, picker.ActiveSegment);
        // a separator goes on too
        picker.SelectSegment(4);
        TypeText(window, "1-");
        Assert.Equal(1, picker.Value.Value.Day);
        Assert.Equal(6, picker.ActiveSegment);
    }

    [AvaloniaFact]
    public void A_click_on_a_field_selects_it()
    {
        var (window, picker) = Show();
        Click(window, Segment(picker, 6));
        Assert.True(picker.IsKeyboardFocusWithin);
        Assert.Equal(6, picker.ActiveSegment);
        Press(window, Key.Up);
        Assert.Equal(15, picker.Value!.Value.Hour);
    }

    [AvaloniaFact]
    public void The_value_stays_between_the_limits()
    {
        var (window, picker) = Show(p => p.MaxDate = new DateTime(2026, 12, 31));
        picker.Focus();
        Press(window, Key.Up); // the year
        Assert.Equal(new DateTime(2026, 12, 31), picker.Value);
        picker.Value = new DateTime(2020, 1, 1);
        picker.MinDate = new DateTime(2025, 1, 1);
        Assert.Equal(new DateTime(2025, 1, 1), picker.Value);
    }

    [AvaloniaFact]
    public void The_check_box_tells_whether_there_is_a_value()
    {
        var (window, picker) = Show(p => p.ShowCheckBox = true);
        var check = picker.GetVisualDescendants().OfType<CheckBox>().Single(c => c.Name == "PART_Check");
        Assert.True(check.IsChecked);
        Click(window, check);
        Assert.Null(picker.Value);
        Assert.Contains(":unchecked", picker.Classes);
        Assert.Equal("2026-12-23 14:30", picker.Text); // the last value stays, dimmed
        // the fields cannot be changed now
        picker.Focus();
        Press(window, Key.Up);
        Assert.Null(picker.Value);
        Press(window, Key.Space);
        Assert.Equal(new DateTime(2026, 12, 23, 14, 30, 0), picker.Value);
        Assert.True(check.IsChecked);
    }

    [AvaloniaFact]
    public void Without_a_value_the_fields_show_dashes_until_a_key_gives_one()
    {
        var (window, picker) = Show(p => p.Value = null);
        Assert.Equal("––––-––-–– ––:––", picker.Text);
        Assert.Contains(":empty", picker.Classes);
        picker.Focus();
        Press(window, Key.Up);
        Assert.Equal(new DateTime(2026, 12, 23, 14, 30, 0), picker.Value); // the last value (today when there was none)
        picker.Value = null;
        picker.PlaceholderText = "Pick a date";
        Assert.Equal("Pick a date", picker.Text);
    }

    [AvaloniaFact]
    public void The_drop_down_picks_a_date_and_a_time()
    {
        var (window, picker) = Show();
        picker.Focus();
        Press(window, Key.F4);
        Assert.True(picker.IsDropDownOpen);
        var popup = picker.GetVisualDescendants().OfType<Popup>().Single();
        var calendar = popup.Child!.GetVisualDescendants().OfType<Calendar>().Single();
        calendar.SelectedDate = new DateTime(2026, 12, 10);
        Assert.Equal(new DateTime(2026, 12, 10, 14, 30, 0), picker.Value);
        Assert.True(picker.IsDropDownOpen); // the time is still to pick
        var hour = popup.Child.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == "PART_Hour");
        hour.Value = 8;
        Assert.Equal(new DateTime(2026, 12, 10, 8, 30, 0), picker.Value);
        Assert.False(popup.Child.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == "PART_Second").IsVisible);

        // a date only format closes on the pick
        picker.IsDropDownOpen = false;
        picker.CustomFormat = "yyyy-MM-dd";
        picker.IsDropDownOpen = true;
        Layout(window);
        Assert.False(popup.Child.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "PART_TimeRow").IsVisible);
        calendar.SelectedDate = new DateTime(2026, 12, 1);
        Assert.False(picker.IsDropDownOpen);
        Assert.Equal(new DateTime(2026, 12, 1, 8, 30, 0), picker.Value);
    }

    [AvaloniaFact]
    public void The_up_down_buttons_step_the_current_field()
    {
        var (window, picker) = Show(p => p.ShowUpDown = true);
        var spinner = picker.GetVisualDescendants().OfType<ButtonSpinner>().Single();
        Assert.True(spinner.IsEffectivelyVisible);
        Assert.False(picker.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_DropDownButton").IsEffectivelyVisible);
        picker.Focus();
        picker.SelectSegment(4);
        var up = spinner.GetVisualDescendants().OfType<RepeatButton>().First(b => b.Name == "PART_IncreaseButton");
        Click(window, up);
        Assert.Equal(24, picker.Value!.Value.Day);
        Press(window, Key.F4);
        Assert.False(picker.IsDropDownOpen);
    }
}
