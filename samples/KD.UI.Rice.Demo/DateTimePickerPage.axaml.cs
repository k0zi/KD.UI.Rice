using Avalonia.Controls;

namespace KD.UI.Rice.Demo;

public partial class DateTimePickerPage : UserControl
{
    public DateTimePickerPage()
    {
        InitializeComponent();

        var now = DateTime.Now;
        ShortPicker.Value = now.Date;
        LongPicker.Value = now.Date;
        DateTimePicker.Value = now;
        TimePicker.Value = now;
        CustomPicker.Value = now;
        MonthPicker.Value = now.Date;

        DuePicker.ValueChanged += (_, _) =>
            DueText.Text = DuePicker.Value is { } due ? $"Due in {(due.Date - DateTime.Today).Days} days" : "No due date";
        DuePicker.Value = DateTime.Today.AddDays(14);

        LimitedPicker.MinDate = DateTime.Today;
        LimitedPicker.MaxDate = DateTime.Today.AddDays(30);
        LimitedText.Text = $"Between {DateTime.Today:d} and {DateTime.Today.AddDays(30):d}";
    }
}
