// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Provides a calendar with selectable dates and blackout ranges.</summary>
[TemplatePart(Name = "PART_Root", Type = typeof(Panel))]
[TemplatePart(Name = "PART_CalendarItem", Type = typeof(CalendarItem))]
[SuppressMessage("Usage", "SST2016", Justification = "DateTime is required by the canonical WPF calendar contract.")]
[SuppressMessage("Usage", "SST2017", Justification = "Calendar arithmetic returns DateTime values required by the canonical selection collection.")]
public partial class Calendar
{
    /// <summary>Identifies the selection change routed event.</summary>
    public static readonly RoutedEvent SelectedDatesChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(SelectedDatesChanged),
            RoutingStrategy.Direct,
            typeof(EventHandler<SelectionChangedEventArgs>),
            typeof(Calendar));

    /// <summary>Provides the updatingSelection operation or state.</summary>
    private bool _updatingSelection;

    /// <summary>Stores the item owned by the currently applied template.</summary>
    private CalendarItem? _monthControl;

    /// <summary>Initializes a new instance of the <see cref="Calendar"/> class.</summary>
    [SuppressMessage("Usage", "SST2403", Justification = "Owned collections store this reference without observing owner state during construction.")]
    public Calendar()
    {
        BlackoutDates = new(this);
        SelectedDates = new(this);
    }

    /// <summary>Occurs when the displayed date changes.</summary>
    public event EventHandler<CalendarDateChangedEventArgs>? DisplayDateChanged;

    /// <summary>Occurs when the displayed mode changes.</summary>
    public event EventHandler<CalendarModeChangedEventArgs>? DisplayModeChanged;

    /// <summary>Occurs when the selection mode changes.</summary>
    public event EventHandler<EventArgs>? SelectionModeChanged;

    /// <summary>Occurs when selected dates change.</summary>
    public event EventHandler<SelectionChangedEventArgs> SelectedDatesChanged { add => AddHandler(SelectedDatesChangedEvent, value); remove => RemoveHandler(SelectedDatesChangedEvent, value); }

    /// <summary>Gets the unavailable date ranges.</summary>
    public CalendarBlackoutDatesCollection BlackoutDates { get; }

    /// <summary>Gets the selected dates.</summary>
    public SelectedDatesCollection SelectedDates { get; }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        if (_monthControl is not null)
        {
            _monthControl.Owner = null;
        }

        base.OnApplyTemplate();
        _monthControl = GetTemplateChild("PART_CalendarItem") as CalendarItem;
        if (_monthControl is null)
        {
            return;
        }

        _monthControl.Owner = this;
    }

    /// <inheritdoc/>
    public override string ToString() => SelectedDate?.ToString(CalendarDateCulture.GetDateFormat(this)) ?? string.Empty;

    /// <summary>Updates the currently owned template without changing application templates.</summary>
    internal void RefreshPresentation() => _monthControl?.UpdatePresentation();

    /// <summary>Provides the SelectionChanged operation or state.</summary>
    /// <param name="removed">The removed value.</param>
    /// <param name="added">The added value.</param>
    internal void SelectionChanged(DateTime[] removed, DateTime[] added)
    {
        _updatingSelection = true;
        try
        {
            SetCurrentValue(SelectedDateProperty, SelectedDates.Count == 0 ? null : SelectedDates[0]);
        }
        finally
        {
            _updatingSelection = false;
        }

        CoerceValue(DisplayDateStartProperty);
        CoerceValue(DisplayDateEndProperty);
        RefreshPresentation();
        if (removed.Length == 0 && added.Length == 0)
        {
            return;
        }

        OnSelectedDatesChanged(new CalendarSelectionChangedEventArgs(SelectedDatesChangedEvent, removed, added));
        (UIElementAutomationPeer.FromElement(this) as CalendarAutomationPeer)?.RaiseSelectionEvents(removed, added);
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new CalendarAutomationPeer(this);

    /// <summary>Raises the display date event.</summary>
    /// <param name="e">The e value.</param>
    protected virtual void OnDisplayDateChanged(CalendarDateChangedEventArgs e) => DisplayDateChanged?.Invoke(this, e);

    /// <summary>Raises the display mode event.</summary>
    /// <param name="e">The e value.</param>
    protected virtual void OnDisplayModeChanged(CalendarModeChangedEventArgs e) => DisplayModeChanged?.Invoke(this, e);

    /// <summary>Raises the selection event.</summary>
    /// <param name="e">The e value.</param>
    protected virtual void OnSelectedDatesChanged(SelectionChangedEventArgs e) => RaiseEvent(e);

    /// <summary>Raises the selection mode event.</summary>
    /// <param name="e">The e value.</param>
    protected virtual void OnSelectionModeChanged(EventArgs e) => SelectionModeChanged?.Invoke(this, e);

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        const int daysInWeek = 7;
        var days = ToLogicalHorizontalKey(e.Key, FlowDirection) switch
        {
            Key.Left => -1,
            Key.Right => 1,
            Key.Up => -daysInWeek,
            Key.Down => daysInWeek,
            _ => 0
        };
        if (days != 0)
        {
            e.Handled = NavigateDays(days);
        }
        else if (e.Key is Key.PageDown or Key.PageUp)
        {
            e.Handled = NavigatePage(e.Key == Key.PageDown ? 1 : -1);
        }
    }

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1181", Justification = "Preserves the canonical Calendar override.")]
    protected override void OnKeyUp(KeyEventArgs e) => base.OnKeyUp(e);

    /// <summary>Updates the culture-derived week start without replacing application values.</summary>
    /// <param name="owner">The calendar whose language changed.</param>
    /// <param name="e">The language change.</param>
    private static void OnLanguageChanged(DependencyObject owner, DependencyPropertyChangedEventArgs e)
    {
        var calendar = (Calendar)owner;
        if (DependencyPropertyHelper.GetValueSource(calendar, FirstDayOfWeekProperty).BaseValueSource != BaseValueSource.Default)
        {
            return;
        }

        calendar.SetCurrentValue(FirstDayOfWeekProperty, CalendarDateCulture.GetDateFormat(calendar).FirstDayOfWeek);
        calendar.RefreshPresentation();
    }

    /// <summary>Provides the OnDatePropertyChanged operation or state.</summary>
    /// <param name="owner">The owner value.</param>
    /// <param name="e">The e value.</param>
    private static void OnDatePropertyChanged(DependencyObject owner, DependencyPropertyChangedEventArgs e)
    {
        var calendar = (Calendar)owner;
        if (e.Property == SelectedDateProperty && !calendar._updatingSelection)
        {
            calendar.SelectedDates.Replace((DateTime?)e.NewValue);
        }
        else if (e.Property == SelectionModeProperty)
        {
            calendar.SelectedDates.Clear();
            calendar.OnSelectionModeChanged(EventArgs.Empty);
        }
        else if (e.Property == DisplayDateProperty)
        {
            calendar.OnDisplayDateChanged(new((DateTime?)e.OldValue, (DateTime?)e.NewValue));
        }
        else if (e.Property == DisplayModeProperty)
        {
            calendar.OnDisplayModeChanged(new((CalendarMode)e.OldValue!, (CalendarMode)e.NewValue!));
        }

        if (e.Property == DisplayDateStartProperty)
        {
            calendar.CoerceValue(DisplayDateEndProperty);
        }

        calendar.RefreshPresentation();

        if (e.Property != DisplayDateStartProperty && e.Property != DisplayDateEndProperty)
        {
            return;
        }

        calendar.CoerceValue(DisplayDateProperty);
    }

    /// <summary>Provides the CoerceDateProperty operation or state.</summary>
    /// <param name="name">The name value.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The resulting value.</returns>
    private object? CoerceDateProperty(string name, object? value)
    {
        if (value is not DateTime date)
        {
            return value;
        }

        return name switch
        {
            nameof(SelectedDate) => ValidateSelectedDate(date),
            nameof(DisplayDateStart) => SelectedDates.Count > 0 && date > SelectionBoundary(false) ? SelectionBoundary(false) : date,
            nameof(DisplayDateEnd) => CoerceEnd(date),
            nameof(DisplayDate) => CoerceDisplayDate(date),
            _ => value,
        };
    }

    /// <summary>Finds a selected boundary without allocating an iterator.</summary>
    /// <param name="maximum">The maximum value.</param>
    /// <returns>The resulting value.</returns>
    private DateTime SelectionBoundary(bool maximum)
    {
        var boundary = SelectedDates[0];
        foreach (var date in SelectedDates)
        {
            if (maximum ? date > boundary : date < boundary)
            {
                boundary = date;
            }
        }

        return boundary;
    }

    /// <summary>Moves the displayed and selected day when representable.</summary>
    /// <param name="days">The days value.</param>
    /// <returns>The resulting value.</returns>
    private bool NavigateDays(int days)
    {
        var current = SelectedDate ?? DisplayDate;
        var offset = days > 0 ? DateTime.MaxValue - current : current - DateTime.MinValue;
        if (offset.TotalDays < Math.Abs(days))
        {
            return false;
        }

        var next = current.AddDays(days);
        DisplayDate = next;
        if (SelectionMode == CalendarSelectionMode.None || BlackoutDates.Contains(next))
        {
            return true;
        }

        SelectedDate = next;
        return true;
    }

    /// <summary>Moves to the adjacent display page within the representable range.</summary>
    /// <param name="direction">The direction value.</param>
    /// <returns>The resulting value.</returns>
    private bool NavigatePage(int direction)
    {
        const int monthsInYear = 12;
        const int yearsInDecade = 10;
        var months = DisplayMode switch
        {
            CalendarMode.Month => direction,
            CalendarMode.Year => direction * monthsInYear,
            _ => direction * monthsInYear * yearsInDecade
        };
        var position = ((DisplayDate.Year - 1) * monthsInYear) + DisplayDate.Month - 1;
        var finalPosition = ((DateTime.MaxValue.Year - 1) * monthsInYear) + DateTime.MaxValue.Month - 1;
        if (position + months < 0 || position + months > finalPosition)
        {
            return false;
        }

        DisplayDate = DisplayDate.AddMonths(months);
        return true;
    }

    /// <summary>Rejects unavailable dates before selection is published.</summary>
    /// <param name="date">The date value.</param>
    /// <returns>The resulting value.</returns>
    private DateTime ValidateSelectedDate(DateTime date)
    {
        if (SelectionMode == CalendarSelectionMode.None || BlackoutDates.Contains(date))
        {
            throw new ArgumentOutOfRangeException(nameof(date), "The date cannot be selected.");
        }

        return date;
    }

    /// <summary>Constrains the display end around its start and selection.</summary>
    /// <param name="date">The date value.</param>
    /// <returns>The resulting value.</returns>
    private DateTime CoerceEnd(DateTime date)
    {
        if (DisplayDateStart is DateTime start && date < start)
        {
            date = start;
        }

        if (SelectedDates.Count > 0 && date < SelectionBoundary(true))
        {
            date = SelectionBoundary(true);
        }

        return date;
    }

    /// <summary>Constrains a displayed date to the visible bounds.</summary>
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
}
