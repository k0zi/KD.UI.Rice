using System.Globalization;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Tests;

/// <summary>The fields of a date and time picker: splitting a format, stepping and typing.</summary>
public class DateTimeSegmentsTests
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    private static RiceDateTimeSegment Field(string format, RiceDateTimeField field) =>
        RiceDateTimeSegments.Parse(format).First(s => s.Field == field);

    [Fact]
    public void A_format_is_split_into_fields_and_fixed_texts()
    {
        var segments = RiceDateTimeSegments.Parse("dddd, yyyy. MM. d. HH:mm 'at' tt");
        Assert.Equal(
            [
                (RiceDateTimeField.DayOfWeek, "dddd"), (RiceDateTimeField.Literal, ", "), (RiceDateTimeField.Year, "yyyy"),
                (RiceDateTimeField.Literal, ". "), (RiceDateTimeField.Month, "MM"), (RiceDateTimeField.Literal, ". "),
                (RiceDateTimeField.Day, "d"), (RiceDateTimeField.Literal, ". "), (RiceDateTimeField.Hour, "HH"),
                (RiceDateTimeField.Literal, ":"), (RiceDateTimeField.Minute, "mm"), (RiceDateTimeField.Literal, " at "),
                (RiceDateTimeField.AmPm, "tt"),
            ],
            segments.Select(s => (s.Field, s.Pattern)));
        Assert.False(segments[0].IsEditable);
        Assert.True(segments[2].IsEditable);
        Assert.Equal("Thursday, 2026. 12. 3. 07:05 at AM",
            RiceDateTimeSegments.Format(segments, new DateTime(2026, 12, 3, 7, 5, 0), Invariant));
    }

    [Fact]
    public void Escaped_and_one_letter_fields_format_right()
    {
        var segments = RiceDateTimeSegments.Parse(@"d\d M\M h:m");
        Assert.Equal("3d 2M 9:7", RiceDateTimeSegments.Format(segments, new DateTime(2026, 2, 3, 21, 7, 0), Invariant));
        Assert.True(RiceDateTimeSegments.HasDate(segments));
        Assert.True(RiceDateTimeSegments.HasTime(segments));
        Assert.False(RiceDateTimeSegments.HasTime(RiceDateTimeSegments.Parse("yyyy-MM-dd")));
    }

    [Fact]
    public void A_step_wraps_the_field_and_keeps_the_others()
    {
        var value = new DateTime(2026, 12, 31, 23, 59, 30);
        Assert.Equal(new DateTime(2026, 1, 31, 23, 59, 30), RiceDateTimeSegments.Step(value, Field("MM", RiceDateTimeField.Month), 1));
        Assert.Equal(new DateTime(2026, 12, 1, 23, 59, 30), RiceDateTimeSegments.Step(value, Field("dd", RiceDateTimeField.Day), 1));
        Assert.Equal(new DateTime(2026, 12, 31, 0, 59, 30), RiceDateTimeSegments.Step(value, Field("HH", RiceDateTimeField.Hour), 1));
        Assert.Equal(new DateTime(2026, 12, 31, 23, 0, 30), RiceDateTimeSegments.Step(value, Field("mm", RiceDateTimeField.Minute), 1));
        Assert.Equal(new DateTime(2026, 12, 31, 23, 59, 29), RiceDateTimeSegments.Step(value, Field("ss", RiceDateTimeField.Second), -1));
        Assert.Equal(new DateTime(2027, 12, 31, 23, 59, 30), RiceDateTimeSegments.Step(value, Field("yyyy", RiceDateTimeField.Year), 1));
        // a 12 hour clock stays in its half of the day
        Assert.Equal(new DateTime(2026, 12, 31, 12, 59, 30), RiceDateTimeSegments.Step(value, Field("hh", RiceDateTimeField.Hour), 1));
        Assert.Equal(new DateTime(2026, 12, 31, 11, 59, 30), RiceDateTimeSegments.Step(value, Field("tt", RiceDateTimeField.AmPm), 1));
    }

    [Fact]
    public void A_day_the_new_month_lacks_becomes_its_last_day()
    {
        var value = new DateTime(2026, 1, 31);
        Assert.Equal(new DateTime(2026, 2, 28), RiceDateTimeSegments.Step(value, Field("M", RiceDateTimeField.Month), 1));
        Assert.Equal(new DateTime(2023, 2, 28), RiceDateTimeSegments.Step(new DateTime(2024, 2, 29), Field("yyyy", RiceDateTimeField.Year), -1));
    }

    [Fact]
    public void Typed_digits_fill_a_field_and_tell_when_it_is_full()
    {
        var calendar = Invariant.Calendar;
        var value = new DateTime(2026, 5, 20, 10, 30, 0);
        var month = Field("MM", RiceDateTimeField.Month);

        // "1" could still be 10–12: not full yet
        var result = RiceDateTimeSegments.TypeDigits(value, month, "1", calendar, out var complete, out var kept);
        Assert.Equal(1, result.Month);
        Assert.False(complete);
        result = RiceDateTimeSegments.TypeDigits(result, month, "12", calendar, out complete, out _);
        Assert.Equal(12, result.Month);
        Assert.True(complete);
        // "4" cannot be followed: full at once
        RiceDateTimeSegments.TypeDigits(value, month, "4", calendar, out complete, out _);
        Assert.True(complete);
        // "13" starts over with the "3"
        result = RiceDateTimeSegments.TypeDigits(value, month, "13", calendar, out complete, out kept);
        Assert.Equal(3, result.Month);
        Assert.Equal("3", kept);

        // the year is set when all its digits are typed
        var year = Field("yyyy", RiceDateTimeField.Year);
        Assert.Equal(2026, RiceDateTimeSegments.TypeDigits(value, year, "19", calendar, out complete, out _).Year);
        Assert.False(complete);
        Assert.Equal(1999, RiceDateTimeSegments.TypeDigits(value, year, "1999", calendar, out complete, out _).Year);
        Assert.True(complete);
        Assert.Equal(2007, RiceDateTimeSegments.TypeDigits(value, Field("yy", RiceDateTimeField.Year), "07", calendar, out _, out _).Year);

        // 0 is no day
        Assert.Equal(20, RiceDateTimeSegments.TypeDigits(value, Field("dd", RiceDateTimeField.Day), "0", calendar, out complete, out _).Day);
        Assert.False(complete);
        Assert.Equal(new TimeSpan(22, 30, 0),
            RiceDateTimeSegments.TypeDigits(value.AddHours(12), Field("h", RiceDateTimeField.Hour), "10", calendar, out _, out _).TimeOfDay);
    }

    [Fact]
    public void AM_and_PM_are_typed_by_their_first_letter()
    {
        var morning = new DateTime(2026, 1, 1, 9, 0, 0);
        var info = Invariant.DateTimeFormat;
        Assert.Equal(21, RiceDateTimeSegments.TypeAmPm(morning, 'p', info).Hour);
        Assert.Equal(9, RiceDateTimeSegments.TypeAmPm(morning, 'a', info).Hour);
        Assert.Equal(9, RiceDateTimeSegments.TypeAmPm(morning.AddHours(12), 'A', info).Hour);
    }
}
