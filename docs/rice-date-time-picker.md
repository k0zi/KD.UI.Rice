# RiceDateTimePicker

A date and a time in one box. Avalonia's `DatePicker` and `TimePicker` are two
separate controls with spinning flyouts, and `CalendarDatePicker` is a text box with a calendar but no time; this one
edits every field of the date and the time in place, with a calendar and the time in its drop-down.

```xml
<rice:RiceDateTimePicker Value="{Binding Start}" Format="DateTime" />
<rice:RiceDateTimePicker Value="{Binding Due}" Format="Long" ShowCheckBox="True" />
<rice:RiceDateTimePicker Value="{Binding Stamp}" Format="Custom" CustomFormat="yyyy-MM-dd HH:mm:ss" />
<rice:RiceDateTimePicker Value="{Binding Alarm}" Format="ShortTime" ShowUpDown="True" />
```

- **Fields**: every field (year, month, day, hour, minute, second, AM / PM) is edited on its own. Click it, or move
  with Left / Right (Home / End to the first and the last); Up / Down or the mouse wheel steps it. A field wraps around
  without touching the others (December + 1 is January of the same year). Type the digits of a field:
  it goes on to the next one when it is full ("3" for March at once, "1" waits for "0"–"2"); a separator ("-", ".",
  ":") goes on too; "a" / "p" sets AM / PM. The day of the week is shown, not edited.
- **Format**: `Short` (default), `Long`, `Time`, `ShortTime`, `DateTime` (short date and short time) by the culture,
  or `Custom` with `CustomFormat`, a .NET custom format ("dddd, MMMM d", "HH:mm"). `Culture` sets the culture (the
  current one by default).
- **Drop-down** (F4, Alt+Down or the calendar button): a calendar when the format has a date, the hour, minute (and
  second) when it has a time, and a "Today" / "Now" button. With a date only format a pick closes it.
  `IsDropDownOpen` is two way.
- **No value**: `Value` is a `DateTime?`. With `ShowCheckBox` a check box in front tells whether there is a value: when
  it is unchecked `Value` is `null` and the last value is shown dimmed (Space toggles it). Without a check box an empty
  picker shows dashes or `PlaceholderText`, until a key or the drop-down gives it a value.
- **Limits**: `MinDate` and `MaxDate` keep the value between them (the calendar shows only those days).
- **ShowUpDown**: up / down buttons step the current field, in place of the drop-down.
- The fields' logic (`RiceDateTimeSegments`: split a format, step, type digits) is public for tests and other controls.

## Properties

| Property | Default | Description |
|----------|---------|-------------|
| `Value` | `null` | The date and time (two way). |
| `Format` | `Short` | `Long`, `Short`, `Time`, `ShortTime`, `DateTime`, `Custom`. |
| `CustomFormat` | `null` | The format for `Custom`. |
| `Culture` | current | The culture of the names and patterns. |
| `MinDate`, `MaxDate` | | The limits. |
| `ShowCheckBox` | `false` | A check box for "no value". |
| `ShowUpDown` | `false` | Up / down buttons instead of the drop-down. |
| `PlaceholderText` | `null` | The text while there is no value. |
| `IsDropDownOpen` | `false` | The drop-down is open (two way). |
| `EffectiveFormat`, `Segments`, `ActiveSegment`, `Text` | | Read only. |

Methods: `SelectSegment(index)`, `StepSegment(delta)`. Event: `ValueChanged`. Texts: `RiceStrings.DateTimePickerToday`,
`DateTimePickerNow`, `DateTimePickerOpen`.
