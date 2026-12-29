using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Calendar = Avalonia.Controls.Calendar;

namespace KD.UI.Rice.Controls;

/// <summary>The format of a <see cref="RiceDateTimePicker"/>.</summary>
public enum RiceDateTimePickerFormat
{
    /// <summary>The culture's long date ("Wednesday, December 23, 2026").</summary>
    Long,
    /// <summary>The culture's short date ("12/23/2026").</summary>
    Short,
    /// <summary>The culture's long time, with seconds ("3:45:10 PM").</summary>
    Time,
    /// <summary>The culture's short time ("3:45 PM").</summary>
    ShortTime,
    /// <summary>The short date and the short time.</summary>
    DateTime,
    /// <summary><see cref="RiceDateTimePicker.CustomFormat"/>.</summary>
    Custom,
}

/// <summary>
/// A date and a time in one box: every field (year, month, day, hour, minute,
/// second, AM / PM) is edited on its own – click it or move with Left / Right, step it with Up / Down or the mouse
/// wheel, type its digits – and the drop-down (F4, Alt+Down or the button) shows a calendar and the time.
/// <see cref="Format"/> picks the culture's long or short date, the time or both, or <see cref="CustomFormat"/>
/// ("yyyy-MM-dd HH:mm"). With <see cref="ShowCheckBox"/> a check box in front tells whether there is a value at all;
/// <see cref="ShowUpDown"/> shows up / down buttons in place of the drop-down.
/// </summary>
[TemplatePart("PART_Segments", typeof(StackPanel))]
[TemplatePart("PART_Check", typeof(CheckBox))]
[TemplatePart("PART_DropDownButton", typeof(Button))]
[TemplatePart("PART_Spinner", typeof(ButtonSpinner))]
[TemplatePart("PART_Popup", typeof(Popup))]
[TemplatePart("PART_Calendar", typeof(Calendar))]
[TemplatePart("PART_TimeRow", typeof(Control))]
[TemplatePart("PART_Hour", typeof(NumericUpDown))]
[TemplatePart("PART_Minute", typeof(NumericUpDown))]
[TemplatePart("PART_Second", typeof(NumericUpDown))]
[TemplatePart("PART_Today", typeof(Button))]
[PseudoClasses(":empty", ":unchecked", ":dropdown-open", ":updown")]
public class RiceDateTimePicker : TemplatedControl
{
    public static readonly StyledProperty<DateTime?> ValueProperty =
        AvaloniaProperty.Register<RiceDateTimePicker, DateTime?>(nameof(Value), defaultBindingMode: BindingMode.TwoWay,
            coerce: (o, v) => v is { } d && o is RiceDateTimePicker p ? RiceDateTimeSegments.Clamp(d, p.MinDate, p.MaxDate) : v);

    public static readonly StyledProperty<RiceDateTimePickerFormat> FormatProperty =
        AvaloniaProperty.Register<RiceDateTimePicker, RiceDateTimePickerFormat>(nameof(Format), RiceDateTimePickerFormat.Short);

    public static readonly StyledProperty<string?> CustomFormatProperty =
        AvaloniaProperty.Register<RiceDateTimePicker, string?>(nameof(CustomFormat));

    public static readonly StyledProperty<DateTime> MinDateProperty =
        AvaloniaProperty.Register<RiceDateTimePicker, DateTime>(nameof(MinDate), DateTime.MinValue);

    public static readonly StyledProperty<DateTime> MaxDateProperty =
        AvaloniaProperty.Register<RiceDateTimePicker, DateTime>(nameof(MaxDate), DateTime.MaxValue);

    public static readonly StyledProperty<bool> ShowCheckBoxProperty =
        AvaloniaProperty.Register<RiceDateTimePicker, bool>(nameof(ShowCheckBox));

    public static readonly StyledProperty<bool> ShowUpDownProperty =
        AvaloniaProperty.Register<RiceDateTimePicker, bool>(nameof(ShowUpDown));

    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<RiceDateTimePicker, string?>(nameof(PlaceholderText));

    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<RiceDateTimePicker, bool>(nameof(IsDropDownOpen), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>The culture of the names and patterns; the current culture when not set.</summary>
    public static readonly StyledProperty<CultureInfo?> CultureProperty =
        AvaloniaProperty.Register<RiceDateTimePicker, CultureInfo?>(nameof(Culture));

    public static readonly RoutedEvent<RoutedEventArgs> ValueChangedEvent =
        RoutedEvent.Register<RiceDateTimePicker, RoutedEventArgs>(nameof(ValueChanged), RoutingStrategies.Bubble);

    private IReadOnlyList<RiceDateTimeSegment> _segments = [];
    private readonly List<Border> _segmentBorders = [];
    private int _active = -1;
    private string _digits = "";
    // The value shown while there is none (unchecked): the last one, or today.
    private DateTime? _lastValue;
    private bool _syncing;

    private StackPanel? _segmentsPanel;
    private CheckBox? _check;
    private Button? _dropDownButton;
    private ButtonSpinner? _spinner;
    private Popup? _popup;
    private Calendar? _calendar;
    private Control? _timeRow;
    private NumericUpDown? _hour;
    private NumericUpDown? _minute;
    private NumericUpDown? _second;
    private Button? _today;

    static RiceDateTimePicker()
    {
        FocusableProperty.OverrideDefaultValue<RiceDateTimePicker>(true);
    }

    /// <summary>The date and time; <c>null</c> when there is none (the check box is unchecked).</summary>
    public DateTime? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public RiceDateTimePickerFormat Format
    {
        get => GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    /// <summary>A custom date and time format ("yyyy-MM-dd HH:mm", "dddd, MMMM d"), used when <see cref="Format"/> is <c>Custom</c>.</summary>
    public string? CustomFormat
    {
        get => GetValue(CustomFormatProperty);
        set => SetValue(CustomFormatProperty, value);
    }

    public DateTime MinDate
    {
        get => GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }

    public DateTime MaxDate
    {
        get => GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }

    /// <summary>A check box in front: unchecked, <see cref="Value"/> is <c>null</c>.</summary>
    public bool ShowCheckBox
    {
        get => GetValue(ShowCheckBoxProperty);
        set => SetValue(ShowCheckBoxProperty, value);
    }

    /// <summary>Up / down buttons that step the current field, in place of the drop-down.</summary>
    public bool ShowUpDown
    {
        get => GetValue(ShowUpDownProperty);
        set => SetValue(ShowUpDownProperty, value);
    }

    /// <summary>The text while there is no value (without <see cref="ShowCheckBox"/>); dashes when not set.</summary>
    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <inheritdoc cref="CultureProperty"/>
    public CultureInfo? Culture
    {
        get => GetValue(CultureProperty);
        set => SetValue(CultureProperty, value);
    }

    /// <summary>Whether there is a value: the check box of <see cref="ShowCheckBox"/>.</summary>
    public bool IsChecked => Value is not null;

    /// <summary>The value changed.</summary>
    public event EventHandler<RoutedEventArgs>? ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    private CultureInfo EffectiveCulture => Culture ?? CultureInfo.CurrentCulture;

    /// <summary>The custom format the box shows, from <see cref="Format"/> and the culture.</summary>
    public string EffectiveFormat
    {
        get
        {
            var info = EffectiveCulture.DateTimeFormat;
            return Format switch
            {
                RiceDateTimePickerFormat.Long => info.LongDatePattern,
                RiceDateTimePickerFormat.Time => info.LongTimePattern,
                RiceDateTimePickerFormat.ShortTime => info.ShortTimePattern,
                RiceDateTimePickerFormat.DateTime => info.ShortDatePattern + " " + info.ShortTimePattern,
                RiceDateTimePickerFormat.Custom when !string.IsNullOrEmpty(CustomFormat) => CustomFormat,
                _ => info.ShortDatePattern,
            };
        }
    }

    /// <summary>The fields of <see cref="EffectiveFormat"/>.</summary>
    public IReadOnlyList<RiceDateTimeSegment> Segments => _segments;

    /// <summary>The field the keys change (an index into <see cref="Segments"/>), -1 when none.</summary>
    public int ActiveSegment => _active;

    /// <summary>The text the box shows.</summary>
    public string Text => Value is null && !ShowCheckBox
        ? PlaceholderText ?? string.Concat(_segments.Select(s => s.IsEditable ? new string('–', Math.Max(2, s.Pattern.Length)) : s.Format(Shown, EffectiveCulture)))
        : RiceDateTimeSegments.Format(_segments, Shown, EffectiveCulture);

    // The value the fields show: the value, the last one, or today.
    private DateTime Shown => Value ?? _lastValue ?? RiceDateTimeSegments.Clamp(DateTime.Today, MinDate, MaxDate);

    private bool CanEdit => IsEffectivelyEnabled && (Value is not null || !ShowCheckBox);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_check is not null)
            _check.IsCheckedChanged -= OnCheckChanged;
        if (_dropDownButton is not null)
            _dropDownButton.Click -= OnDropDownClick;
        if (_spinner is not null)
            _spinner.Spin -= OnSpin;
        if (_calendar is not null)
            _calendar.SelectedDatesChanged -= OnCalendarChanged;
        foreach (var box in new[] { _hour, _minute, _second })
        {
            if (box is not null)
                box.ValueChanged -= OnTimeChanged;
        }
        if (_today is not null)
            _today.Click -= OnTodayClick;
        if (_popup is not null)
            _popup.Closed -= OnPopupClosed;

        _segmentsPanel = e.NameScope.Find<StackPanel>("PART_Segments");
        _check = e.NameScope.Find<CheckBox>("PART_Check");
        _dropDownButton = e.NameScope.Find<Button>("PART_DropDownButton");
        _spinner = e.NameScope.Find<ButtonSpinner>("PART_Spinner");
        _popup = e.NameScope.Find<Popup>("PART_Popup");
        _calendar = e.NameScope.Find<Calendar>("PART_Calendar");
        _timeRow = e.NameScope.Find<Control>("PART_TimeRow");
        _hour = e.NameScope.Find<NumericUpDown>("PART_Hour");
        _minute = e.NameScope.Find<NumericUpDown>("PART_Minute");
        _second = e.NameScope.Find<NumericUpDown>("PART_Second");
        _today = e.NameScope.Find<Button>("PART_Today");

        if (_check is not null)
            _check.IsCheckedChanged += OnCheckChanged;
        if (_dropDownButton is not null)
            _dropDownButton.Click += OnDropDownClick;
        if (_spinner is not null)
            _spinner.Spin += OnSpin;
        if (_calendar is not null)
            _calendar.SelectedDatesChanged += OnCalendarChanged;
        foreach (var box in new[] { _hour, _minute, _second })
        {
            if (box is not null)
                box.ValueChanged += OnTimeChanged;
        }
        if (_today is not null)
            _today.Click += OnTodayClick;
        if (_popup is not null)
            _popup.Closed += OnPopupClosed;

        BuildSegments();
        SyncParts();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == FormatProperty || change.Property == CustomFormatProperty || change.Property == CultureProperty)
        {
            BuildSegments();
            SyncParts();
        }
        else if (change.Property == ValueProperty)
        {
            if (change.GetNewValue<DateTime?>() is { } value)
                _lastValue = value;
            UpdateTexts();
            SyncParts();
            RaiseEvent(new RoutedEventArgs(ValueChangedEvent));
        }
        else if (change.Property == MinDateProperty || change.Property == MaxDateProperty)
        {
            CoerceValue(ValueProperty);
            SyncParts();
        }
        else if (change.Property == ShowCheckBoxProperty || change.Property == ShowUpDownProperty || change.Property == PlaceholderTextProperty)
        {
            UpdateTexts();
            SyncParts();
        }
        else if (change.Property == IsDropDownOpenProperty)
        {
            PseudoClasses.Set(":dropdown-open", IsDropDownOpen);
            if (IsDropDownOpen)
                SyncParts();
        }
    }

    // One text per field, in a row.
    private void BuildSegments()
    {
        _segments = RiceDateTimeSegments.Parse(EffectiveFormat);
        _digits = "";
        if (_active >= _segments.Count || _active >= 0 && !_segments[_active].IsEditable)
            _active = -1;
        _segmentBorders.Clear();
        if (_segmentsPanel is null)
            return;
        _segmentsPanel.Children.Clear();
        for (var i = 0; i < _segments.Count; i++)
        {
            var segment = _segments[i];
            var border = new Border
            {
                Tag = i,
                Child = new TextBlock { VerticalAlignment = VerticalAlignment.Center },
            };
            // made in code, not by the template: styled in RiceDateTimePicker.Styles.axaml
            border.Classes.Add("rice-dtp-segment");
            if (segment.IsEditable)
            {
                border.Classes.Add("editable");
                border.PointerPressed += OnSegmentPressed;
            }
            _segmentBorders.Add(border);
            _segmentsPanel.Children.Add(border);
        }
        UpdateTexts();
    }

    private void UpdateTexts()
    {
        var empty = Value is null && !ShowCheckBox;
        PseudoClasses.Set(":empty", empty);
        PseudoClasses.Set(":unchecked", Value is null && ShowCheckBox);
        PseudoClasses.Set(":updown", ShowUpDown);
        if (_segmentsPanel is null)
            return;
        if (empty && PlaceholderText is { } placeholder)
        {
            // the placeholder in the first text, the others empty
            for (var i = 0; i < _segmentBorders.Count; i++)
                ((TextBlock)_segmentBorders[i].Child!).Text = i == 0 ? placeholder : "";
        }
        else
        {
            var culture = EffectiveCulture;
            var shown = Shown;
            for (var i = 0; i < _segments.Count; i++)
            {
                var segment = _segments[i];
                var text = empty && segment.IsEditable
                    ? new string('–', Math.Max(2, segment.Pattern.Length))
                    : i == _active && _digits.Length > 0 && segment.Field == RiceDateTimeField.Year
                        ? _digits.PadLeft(RiceDateTimeSegments.MaxDigits(segment), '0')
                        : segment.Format(shown, culture);
                ((TextBlock)_segmentBorders[i].Child!).Text = text;
            }
        }
        for (var i = 0; i < _segmentBorders.Count; i++)
            _segmentBorders[i].Classes.Set("active", i == _active);
    }

    // The check box, the buttons and the drop-down follow the value.
    private void SyncParts()
    {
        _syncing = true;
        try
        {
            if (_check is not null)
                _check.IsChecked = Value is not null;
            var hasDate = RiceDateTimeSegments.HasDate(_segments);
            var hasTime = RiceDateTimeSegments.HasTime(_segments);
            if (_calendar is not null)
            {
                _calendar.IsVisible = hasDate;
                _calendar.DisplayDateStart = MinDate == DateTime.MinValue ? null : MinDate.Date;
                _calendar.DisplayDateEnd = MaxDate == DateTime.MaxValue ? null : MaxDate.Date;
                var date = Shown.Date;
                _calendar.SelectedDate = Value?.Date;
                _calendar.DisplayDate = date;
            }
            if (_timeRow is not null)
                _timeRow.IsVisible = hasTime;
            if (_hour is not null)
                _hour.Value = Shown.Hour;
            if (_minute is not null)
                _minute.Value = Shown.Minute;
            if (_second is not null)
            {
                _second.IsVisible = _segments.Any(s => s.Field == RiceDateTimeField.Second);
                _second.Value = Shown.Second;
            }
            if (_today is not null)
                _today.Content = hasDate ? RiceStrings.DateTimePickerToday : RiceStrings.DateTimePickerNow;
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>Sets the value, kept between <see cref="MinDate"/> and <see cref="MaxDate"/>.</summary>
    private void Set(DateTime value) => SetCurrentValue(ValueProperty, RiceDateTimeSegments.Clamp(value, MinDate, MaxDate));

    /// <summary>Makes a field the current one (an index into <see cref="Segments"/>; only an editable one).</summary>
    public void SelectSegment(int index)
    {
        if (index < 0 || index >= _segments.Count || !_segments[index].IsEditable)
            return;
        _active = index;
        _digits = "";
        UpdateTexts();
    }

    private void MoveSegment(int direction)
    {
        var editable = Enumerable.Range(0, _segments.Count).Where(i => _segments[i].IsEditable).ToList();
        if (editable.Count == 0)
            return;
        var at = editable.IndexOf(_active);
        var next = at < 0 ? (direction > 0 ? 0 : editable.Count - 1) : Math.Clamp(at + direction, 0, editable.Count - 1);
        SelectSegment(editable[next]);
    }

    /// <summary>Steps the current field (the first one when none is) up or down.</summary>
    public void StepSegment(int delta)
    {
        if (!CanEdit)
            return;
        if (_active < 0)
            MoveSegment(1);
        if (_active < 0)
            return;
        _digits = "";
        if (Value is null)
        {
            // the first step gives the value shown
            Set(Shown);
            return;
        }
        Set(RiceDateTimeSegments.Step(Shown, _segments[_active], delta));
        UpdateTexts();
    }

    private void OnSegmentPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Border { Tag: int index } && CanEdit)
            SelectSegment(index);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.Handled && e.Source is not Button)
            Focus(NavigationMethod.Pointer);
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        if (_active < 0 && CanEdit)
        {
            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
                MoveSegment(-1);
            else
                MoveSegment(1);
        }
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        _digits = "";
        UpdateTexts();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Handled || !IsKeyboardFocusWithin || e.Delta.Y == 0 || !CanEdit)
            return;
        StepSegment(e.Delta.Y > 0 ? 1 : -1);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
            return;
        var alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt);
        switch (e.Key)
        {
            case Key.F4:
            case Key.Down when alt:
            case Key.Up when alt:
                if (!ShowUpDown && CanEdit)
                    SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
                break;
            case Key.Escape when IsDropDownOpen:
                SetCurrentValue(IsDropDownOpenProperty, false);
                break;
            case Key.Left:
                MoveSegment(-1);
                break;
            case Key.Right:
                MoveSegment(1);
                break;
            case Key.Home:
                MoveSegment(-_segments.Count);
                break;
            case Key.End:
                MoveSegment(_segments.Count);
                break;
            case Key.Up:
                StepSegment(1);
                break;
            case Key.Down:
                StepSegment(-1);
                break;
            case Key.Space when ShowCheckBox:
                ToggleChecked();
                break;
            case Key.Back:
                _digits = "";
                UpdateTexts();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (e.Handled || string.IsNullOrEmpty(e.Text) || !CanEdit)
            return;
        foreach (var c in e.Text)
            Type(c);
        e.Handled = true;
    }

    private void Type(char c)
    {
        if (_active < 0)
            MoveSegment(1);
        if (_active < 0)
            return;
        var segment = _segments[_active];
        if (c is >= '0' and <= '9' && RiceDateTimeSegments.MaxDigits(segment) > 0)
        {
            var value = RiceDateTimeSegments.TypeDigits(Shown, segment, _digits + c, EffectiveCulture.Calendar, out var complete, out var kept);
            _digits = complete ? "" : kept;
            Set(value);
            if (complete)
                MoveSegment(1);
            UpdateTexts();
        }
        else if (segment.Field == RiceDateTimeField.AmPm && char.IsLetter(c))
        {
            Set(RiceDateTimeSegments.TypeAmPm(Shown, c, EffectiveCulture.DateTimeFormat));
            MoveSegment(1);
        }
        else if (!char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c))
        {
            // a separator: on to the next field
            _digits = "";
            MoveSegment(1);
        }
    }

    private void ToggleChecked()
    {
        if (Value is null)
            Set(Shown);
        else
            SetCurrentValue(ValueProperty, null);
    }

    private void OnCheckChanged(object? sender, RoutedEventArgs e)
    {
        if (_syncing || _check is null)
            return;
        if (_check.IsChecked == true && Value is null)
            Set(Shown);
        else if (_check.IsChecked != true && Value is not null)
            SetCurrentValue(ValueProperty, null);
        if (Value is not null)
            Focus();
    }

    private void OnDropDownClick(object? sender, RoutedEventArgs e)
    {
        if (CanEdit)
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
        e.Handled = true;
    }

    private void OnSpin(object? sender, SpinEventArgs e)
    {
        Focus();
        StepSegment(e.Direction == SpinDirection.Increase ? 1 : -1);
        e.Handled = true;
    }

    private void OnCalendarChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_syncing || _calendar?.SelectedDate is not { } date)
            return;
        Set(date.Date + Shown.TimeOfDay);
        if (!RiceDateTimeSegments.HasTime(_segments))
            SetCurrentValue(IsDropDownOpenProperty, false);
    }

    private void OnTimeChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        if (_syncing)
            return;
        var shown = Shown;
        var time = new TimeSpan((int)(_hour?.Value ?? shown.Hour), (int)(_minute?.Value ?? shown.Minute), (int)(_second?.Value ?? shown.Second));
        Set(shown.Date + time);
    }

    private void OnTodayClick(object? sender, RoutedEventArgs e)
    {
        Set(RiceDateTimeSegments.HasTime(_segments) ? DateTime.Now : DateTime.Today + Shown.TimeOfDay);
        SetCurrentValue(IsDropDownOpenProperty, false);
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        SetCurrentValue(IsDropDownOpenProperty, false);
        Focus();
    }
}
