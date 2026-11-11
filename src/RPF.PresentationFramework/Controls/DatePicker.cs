// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Automation.Peers;

namespace System.Windows.Controls;

/// <summary>Provides a text date editor backed by calendar selection.</summary>
[SuppressMessage("Usage", "SST2016", Justification = "DateTime is required by the canonical WPF calendar contract.")]
[SuppressMessage("Usage", "SST2017", Justification = "Calendar arithmetic returns DateTime values required by the canonical selection collection.")]
public partial class DatePicker
{
    /// <summary>Identifies the selected date changed event.</summary>
    public static readonly RoutedEvent SelectedDateChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(SelectedDateChanged),
            RoutingStrategy.Direct,
            typeof(EventHandler<SelectionChangedEventArgs>),
            typeof(DatePicker));

    /// <summary>Provides the calendar operation or state.</summary>
    private readonly Calendar _calendar;

    /// <summary>Provides the syncing operation or state.</summary>
    private bool _syncing;

    /// <summary>Provides the textBox operation or state.</summary>
    private Primitives.DatePickerTextBox? _textBox;

    /// <summary>Initializes a new instance of the <see cref="DatePicker"/> class.</summary>
    public DatePicker() => _calendar = new();

    /// <summary>Occurs when the calendar closes.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "RoutedEventHandler is the canonical WPF event type.")]
    public event RoutedEventHandler? CalendarClosed;

    /// <summary>Occurs when the calendar opens.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "RoutedEventHandler is the canonical WPF event type.")]
    public event RoutedEventHandler? CalendarOpened;

    /// <summary>Occurs when date text cannot be selected.</summary>
    public event EventHandler<DatePickerDateValidationErrorEventArgs>? DateValidationError;

    /// <summary>Occurs when the selected date changes.</summary>
    public event EventHandler<SelectionChangedEventArgs> SelectedDateChanged { add => AddHandler(SelectedDateChangedEvent, value); remove => RemoveHandler(SelectedDateChangedEvent, value); }

    /// <summary>Gets the unavailable date ranges.</summary>
    public CalendarBlackoutDatesCollection BlackoutDates => _calendar.BlackoutDates;

    /// <summary>Gets the calendar used by the drop-down.</summary>
    internal Calendar CalendarPart => _calendar;

    /// <summary>Gets the text box part, when the template has been applied.</summary>
    internal Primitives.DatePickerTextBox? TextBoxPart => _textBox;

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        if (_textBox is not null)
        {
            _textBox.TextChanged -= OnTextBoxChanged;
        }

        base.OnApplyTemplate();
        _textBox = GetTemplateChild("PART_TextBox") as Primitives.DatePickerTextBox;
        if (_textBox is null)
        {
            return;
        }

        _textBox.Text = Text;
        _textBox.TextChanged += OnTextBoxChanged;
    }

    /// <inheritdoc/>
    public override string ToString() => SelectedDate?.ToString(CultureInfo.CurrentCulture) ?? string.Empty;

    /// <summary>Raises the calendar closed event.</summary>
    /// <param name="e">The e value.</param>
    protected virtual void OnCalendarClosed(RoutedEventArgs e) => CalendarClosed?.Invoke(this, e);

    /// <summary>Raises the calendar opened event.</summary>
    /// <param name="e">The e value.</param>
    protected virtual void OnCalendarOpened(RoutedEventArgs e) => CalendarOpened?.Invoke(this, e);

    /// <summary>Raises the date validation event.</summary>
    /// <param name="e">The e value.</param>
    protected virtual void OnDateValidationError(DatePickerDateValidationErrorEventArgs e) => DateValidationError?.Invoke(this, e);

    /// <summary>Raises the selected date event.</summary>
    /// <param name="e">The e value.</param>
    protected virtual void OnSelectedDateChanged(SelectionChangedEventArgs e) => RaiseEvent(e);

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new DatePickerAutomationPeer(this);

    /// <summary>Provides the OnDatePropertyChanged operation or state.</summary>
    /// <param name="owner">The owner value.</param>
    /// <param name="e">The e value.</param>
    private static void OnDatePropertyChanged(DependencyObject owner, DependencyPropertyChangedEventArgs e)
    {
        var picker = (DatePicker)owner;
        if (e.Property == SelectedDateProperty)
        {
            picker.SelectionChanged(e);
        }
        else if (e.Property == TextProperty)
        {
            picker.ParseText();
        }
        else if (e.Property == SelectedDateFormatProperty)
        {
            picker.UpdateText();
        }
        else if (e.Property == IsDropDownOpenProperty)
        {
            picker.DropDownChanged((bool)e.NewValue!);
        }
        else if (e.Property == DisplayDateStartProperty || e.Property == DisplayDateEndProperty)
        {
            picker.BoundsChanged(e.Property);
        }
    }

    /// <summary>Provides the OnTextBoxChanged operation or state.</summary>
    /// <param name="sender">The sender value.</param>
    /// <param name="e">The e value.</param>
    private void OnTextBoxChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncing || _textBox is null)
        {
            return;
        }

        SetCurrentValue(TextProperty, _textBox.Text);
    }

    /// <summary>Provides the UpdateText operation or state.</summary>
    private void UpdateText()
    {
        _syncing = true;
        try
        {
            SetCurrentValue(TextProperty, SelectedDate?.ToString(SelectedDateFormat == DatePickerFormat.Long ? "D" : "d", CultureInfo.CurrentCulture) ?? string.Empty);
            if (_textBox is not null)
            {
                _textBox.Text = Text;
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>Provides the ParseText operation or state.</summary>
    private void ParseText()
    {
        if (_syncing)
        {
            return;
        }

        if (string.IsNullOrEmpty(Text))
        {
            SetCurrentValue(SelectedDateProperty, null);
            return;
        }

        Exception? error = null;
        if (!DateTime.TryParse(Text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var date))
        {
            error = new FormatException("The text is not a valid date.");
        }
        else if (!IsSelectable(date))
        {
            error = new ArgumentOutOfRangeException(nameof(Text), "The date is outside the selectable range.");
        }

        if (error is not null)
        {
            var args = new DatePickerDateValidationErrorEventArgs(error, Text);
            OnDateValidationError(args);
            if (args.ThrowException)
            {
                throw error;
            }

            UpdateText();
            return;
        }

        SetCurrentValue(SelectedDateProperty, date.Date);
        UpdateText();
    }

    /// <summary>Provides the IsSelectable operation or state.</summary>
    /// <param name="date">The date value.</param>
    /// <returns>The resulting value.</returns>
    private bool IsSelectable(DateTime date) =>
        !BlackoutDates.Contains(date) &&
        (DisplayDateStart is null || date.Date >= DisplayDateStart.Value.Date) &&
        (DisplayDateEnd is null || date.Date <= DisplayDateEnd.Value.Date);

    /// <summary>Provides the CoerceDateProperty operation or state.</summary>
    /// <param name="name">The name value.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The resulting value.</returns>
    private object? CoerceDateProperty(string name, object? value)
    {
        if (name == nameof(Text))
        {
            return value ?? string.Empty;
        }

        if (value is not DateTime date)
        {
            return value;
        }

        return name switch
        {
            nameof(SelectedDate) => ValidateSelectedDate(date),
            nameof(DisplayDateEnd) => DisplayDateStart is DateTime start && date < start ? start : date,
            nameof(DisplayDate) => CoerceDisplayDate(date),
            _ => value,
        };
    }

    /// <summary>Validates a date before publishing selection.</summary>
    /// <param name="date">The date value.</param>
    /// <returns>The resulting value.</returns>
    private DateTime ValidateSelectedDate(DateTime date)
    {
        if (!IsSelectable(date))
        {
            throw new ArgumentOutOfRangeException(nameof(date), "The date cannot be selected.");
        }

        return date.Date;
    }

    /// <summary>Constrains display navigation to the configured bounds.</summary>
    /// <param name="date">The date value.</param>
    /// <returns>The resulting value.</returns>
    private DateTime CoerceDisplayDate(DateTime date)
    {
        if (DisplayDateStart is DateTime start && date < start)
        {
            date = start;
        }

        if (DisplayDateEnd is DateTime end && date > end)
        {
            date = end;
        }

        return date;
    }

    /// <summary>Synchronizes the selected date into calendar, text and event state.</summary>
    /// <param name="e">The e value.</param>
    private void SelectionChanged(DependencyPropertyChangedEventArgs e)
    {
        _calendar.SelectedDate = (DateTime?)e.NewValue;
        UpdateText();
        if (e.NewValue is DateTime selected)
        {
            SetCurrentValue(DisplayDateProperty, selected);
        }

        DateTime[] removed = e.OldValue is DateTime old ? [old] : [];
        DateTime[] added = e.NewValue is DateTime current ? [current] : [];
        OnSelectedDateChanged(new CalendarSelectionChangedEventArgs(SelectedDateChangedEvent, removed, added));
    }

    /// <summary>Notifies subscribers when popup state changes.</summary>
    /// <param name="open">The open value.</param>
    private void DropDownChanged(bool open)
    {
        if (open)
        {
            OnCalendarOpened(new());
        }
        else
        {
            OnCalendarClosed(new());
        }
    }

    /// <summary>Updates the dependent display and selected values when bounds change.</summary>
    /// <param name="property">The property value.</param>
    private void BoundsChanged(DependencyProperty property)
    {
        if (property == DisplayDateStartProperty)
        {
            CoerceValue(DisplayDateEndProperty);
        }

        CoerceValue(DisplayDateProperty);
        if (SelectedDate is not DateTime date || IsSelectable(date))
        {
            return;
        }

        SetCurrentValue(SelectedDateProperty, null);
    }
}
