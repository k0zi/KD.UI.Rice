using System.Globalization;
using System.Text;

namespace KD.UI.Rice.Controls;

/// <summary>What a part of a <see cref="RiceDateTimePicker"/>'s text shows.</summary>
public enum RiceDateTimeField
{
    /// <summary>Fixed text between the fields ("/", ":", ", ").</summary>
    Literal,
    Year,
    Month,
    Day,
    /// <summary>The day of the week: shown, not edited.</summary>
    DayOfWeek,
    Hour,
    Minute,
    Second,
    /// <summary>AM / PM.</summary>
    AmPm,
    /// <summary>Any other part of the format (era, fraction, time zone): shown, not edited.</summary>
    Other,
}

/// <summary>A part of a date and time format: a field or fixed text.</summary>
/// <param name="Field">What it shows.</param>
/// <param name="Pattern">Its custom format pattern ("yyyy", "MMM", "HH"), or the fixed text.</param>
public sealed record RiceDateTimeSegment(RiceDateTimeField Field, string Pattern)
{
    /// <summary>The user can change it: a date or time field other than the day of the week.</summary>
    public bool IsEditable => Field is not (RiceDateTimeField.Literal or RiceDateTimeField.DayOfWeek or RiceDateTimeField.Other);

    /// <summary>The hour shows 1–12 (with AM / PM), not 0–23.</summary>
    public bool Is12Hour => Field == RiceDateTimeField.Hour && Pattern[0] == 'h';

    /// <summary>The text of this part for a value.</summary>
    public string Format(DateTime value, CultureInfo culture) => Field switch
    {
        RiceDateTimeField.Literal => Pattern,
        // A one letter pattern is a standard format: "%" makes it a custom one.
        _ => value.ToString(Pattern.Length == 1 ? "%" + Pattern : Pattern, culture),
    };
}

/// <summary>
/// The logic of a <see cref="RiceDateTimePicker"/>'s text: it splits a format into fields, steps a field up or down (a
/// field wraps around without changing the others) and takes typed digits.
/// </summary>
public static class RiceDateTimeSegments
{
    /// <summary>Splits a custom date and time format ("yyyy. MM. dd. HH:mm") into its fields and fixed texts.</summary>
    public static IReadOnlyList<RiceDateTimeSegment> Parse(string format)
    {
        ArgumentNullException.ThrowIfNull(format);
        var segments = new List<RiceDateTimeSegment>();
        var literal = new StringBuilder();
        void FlushLiteral()
        {
            if (literal.Length > 0)
                segments.Add(new RiceDateTimeSegment(RiceDateTimeField.Literal, literal.ToString()));
            literal.Clear();
        }
        for (var i = 0; i < format.Length; i++)
        {
            var c = format[i];
            if (c is '\'' or '"')
            {
                // quoted text
                var end = format.IndexOf(c, i + 1);
                if (end < 0)
                    end = format.Length;
                literal.Append(format, i + 1, end - i - 1);
                i = end;
                continue;
            }
            if (c == '\\' && i + 1 < format.Length)
            {
                literal.Append(format[++i]);
                continue;
            }
            if (c == '%')
                continue;
            var field = FieldOf(c);
            if (field is null)
            {
                literal.Append(c);
                continue;
            }
            var run = 1;
            while (i + run < format.Length && format[i + run] == c)
                run++;
            FlushLiteral();
            var pattern = new string(c, run);
            if (field == RiceDateTimeField.Day && run >= 3)
                field = RiceDateTimeField.DayOfWeek;
            segments.Add(new RiceDateTimeSegment(field.Value, pattern));
            i += run - 1;
        }
        FlushLiteral();
        return segments;
    }

    private static RiceDateTimeField? FieldOf(char c) => c switch
    {
        'y' => RiceDateTimeField.Year,
        'M' => RiceDateTimeField.Month,
        'd' => RiceDateTimeField.Day,
        'H' or 'h' => RiceDateTimeField.Hour,
        'm' => RiceDateTimeField.Minute,
        's' => RiceDateTimeField.Second,
        't' => RiceDateTimeField.AmPm,
        'f' or 'F' or 'g' or 'z' or 'K' => RiceDateTimeField.Other,
        _ => null,
    };

    /// <summary>The text of a value in a format's parts.</summary>
    public static string Format(IEnumerable<RiceDateTimeSegment> segments, DateTime value, CultureInfo culture) =>
        string.Concat(segments.Select(s => s.Format(value, culture)));

    /// <summary>The format has a date field (the drop-down shows a calendar).</summary>
    public static bool HasDate(IEnumerable<RiceDateTimeSegment> segments) =>
        segments.Any(s => s.Field is RiceDateTimeField.Year or RiceDateTimeField.Month or RiceDateTimeField.Day or RiceDateTimeField.DayOfWeek);

    /// <summary>The format has a time field (the drop-down shows the time).</summary>
    public static bool HasTime(IEnumerable<RiceDateTimeSegment> segments) =>
        segments.Any(s => s.Field is RiceDateTimeField.Hour or RiceDateTimeField.Minute or RiceDateTimeField.Second);

    /// <summary>
    /// Steps a field by <paramref name="delta"/>: the field wraps around (December + 1 is January of the same year) and
    /// the others stay; the year does not wrap. A day that the new month lacks becomes its last day.
    /// </summary>
    public static DateTime Step(DateTime value, RiceDateTimeSegment segment, int delta)
    {
        switch (segment.Field)
        {
            case RiceDateTimeField.Year:
                return WithYear(value, Math.Clamp(value.Year + delta, 1, 9999));
            case RiceDateTimeField.Month:
                return WithMonth(value, Wrap(value.Month - 1 + delta, 12) + 1);
            case RiceDateTimeField.Day:
                return value.AddDays(Wrap(value.Day - 1 + delta, DateTime.DaysInMonth(value.Year, value.Month)) - (value.Day - 1));
            case RiceDateTimeField.Hour:
                if (segment.Is12Hour)
                {
                    // 1–12 within the same half of the day
                    var half = value.Hour >= 12 ? 12 : 0;
                    return value.AddHours(half + Wrap(value.Hour - half + delta, 12) - value.Hour);
                }
                return value.AddHours(Wrap(value.Hour + delta, 24) - value.Hour);
            case RiceDateTimeField.Minute:
                return value.AddMinutes(Wrap(value.Minute + delta, 60) - value.Minute);
            case RiceDateTimeField.Second:
                return value.AddSeconds(Wrap(value.Second + delta, 60) - value.Second);
            case RiceDateTimeField.AmPm:
                return delta % 2 == 0 ? value : value.AddHours(value.Hour >= 12 ? -12 : 12);
            default:
                return value;
        }
    }

    private static int Wrap(int value, int count) => ((value % count) + count) % count;

    private static DateTime WithYear(DateTime value, int year) =>
        new DateTime(year, value.Month, Math.Min(value.Day, DateTime.DaysInMonth(year, value.Month)), value.Hour, value.Minute, value.Second, value.Millisecond, value.Kind);

    private static DateTime WithMonth(DateTime value, int month) =>
        new DateTime(value.Year, month, Math.Min(value.Day, DateTime.DaysInMonth(value.Year, month)), value.Hour, value.Minute, value.Second, value.Millisecond, value.Kind);

    /// <summary>The most digits a field takes.</summary>
    public static int MaxDigits(RiceDateTimeSegment segment) => segment.Field switch
    {
        RiceDateTimeField.Year => segment.Pattern.Length <= 2 ? 2 : 4,
        RiceDateTimeField.Month or RiceDateTimeField.Day or RiceDateTimeField.Hour or RiceDateTimeField.Minute or RiceDateTimeField.Second => 2,
        _ => 0,
    };

    /// <summary>
    /// The value with the digits typed into a field (e.g. "1", then "12" for the month). <paramref name="complete"/> tells
    /// whether the field takes no more digits, so the cursor goes on to the next one. A number the field cannot hold
    /// (month 13) starts over with the last digit; a year is set only when all its digits are typed.
    /// </summary>
    public static DateTime TypeDigits(DateTime value, RiceDateTimeSegment segment, string digits, Calendar calendar, out bool complete, out string kept)
    {
        complete = false;
        kept = digits;
        var max = MaxDigits(segment);
        if (max == 0 || digits.Length == 0 || !int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            return value;
        if (segment.Field == RiceDateTimeField.Year)
        {
            if (digits.Length < max)
                return value;
            complete = true;
            var year = max == 2 ? calendar.ToFourDigitYear(number) : number;
            return year is >= 1 and <= 9999 ? WithYear(value, year) : value;
        }
        var (low, high) = segment.Field switch
        {
            RiceDateTimeField.Month => (1, 12),
            RiceDateTimeField.Day => (1, DateTime.DaysInMonth(value.Year, value.Month)),
            RiceDateTimeField.Hour => segment.Is12Hour ? (1, 12) : (0, 23),
            _ => (0, 59),
        };
        if (number > high)
        {
            // starts over with the last digit
            kept = digits[^1..];
            number = kept[0] - '0';
        }
        // the field is full when no further digit could keep it in range
        complete = kept.Length >= max || number * 10 > high;
        if (number < low)
            return value;
        return segment.Field switch
        {
            RiceDateTimeField.Month => WithMonth(value, number),
            RiceDateTimeField.Day => value.AddDays(number - value.Day),
            RiceDateTimeField.Hour when segment.Is12Hour => value.AddHours((value.Hour >= 12 ? 12 : 0) + number % 12 - value.Hour),
            RiceDateTimeField.Hour => value.AddHours(number - value.Hour),
            RiceDateTimeField.Minute => value.AddMinutes(number - value.Minute),
            _ => value.AddSeconds(number - value.Second),
        };
    }

    /// <summary>AM or PM by the first letter typed ("a" / "p" or the culture's own designators).</summary>
    public static DateTime TypeAmPm(DateTime value, char letter, DateTimeFormatInfo info)
    {
        static bool Starts(string designator, char c) =>
            designator.Length > 0 && char.ToUpperInvariant(designator[0]) == char.ToUpperInvariant(c);
        var pm = Starts(info.PMDesignator, letter) || (info.PMDesignator.Length == 0 && char.ToUpperInvariant(letter) == 'P');
        var am = Starts(info.AMDesignator, letter) || (info.AMDesignator.Length == 0 && char.ToUpperInvariant(letter) == 'A');
        if (pm && value.Hour < 12)
            return value.AddHours(12);
        if (am && !pm && value.Hour >= 12)
            return value.AddHours(-12);
        return value;
    }

    /// <summary>Keeps a value between the limits.</summary>
    public static DateTime Clamp(DateTime value, DateTime min, DateTime max) =>
        value < min ? min : value > max ? max : value;
}
