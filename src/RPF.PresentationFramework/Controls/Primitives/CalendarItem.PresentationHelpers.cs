// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls.Primitives;

/// <summary>Provides bounded calendar arithmetic for the month, year and decade presentations.</summary>
public sealed partial class CalendarItem
{
    /// <summary>Toggles a day without replacing other selected ranges.</summary>
    /// <param name="day">The clicked day.</param>
    /// <param name="owner">The owning calendar.</param>
    private static void ToggleDay(DateOnly day, Calendar owner)
    {
        var value = day.ToDateTime(TimeOnly.MinValue);
        if (owner.SelectedDates.Contains(value))
        {
            _ = owner.SelectedDates.Remove(value);
            return;
        }

        owner.SelectedDates.Add(value);
    }

    /// <summary>Determines whether an adjacent page intersects the visible range.</summary>
    /// <param name="date">The current display day.</param>
    /// <param name="owner">The owning calendar.</param>
    /// <param name="direction">The page direction.</param>
    /// <returns>Whether the adjacent page is available.</returns>
    private static bool CanNavigate(DateOnly date, Calendar owner, int direction)
    {
        var start = owner.DisplayDateStart is { } lower ? DateOnly.FromDateTime(lower) : DateOnly.MinValue;
        var end = owner.DisplayDateEnd is { } upper ? DateOnly.FromDateTime(upper) : DateOnly.MaxValue;
        var current = PageIndex(date, owner.DisplayMode);
        return direction < 0 ? PageIndex(start, owner.DisplayMode) < current : current < PageIndex(end, owner.DisplayMode);
    }

    /// <summary>Gets an ordered page number without overflowing date arithmetic.</summary>
    /// <param name="day">The date to classify.</param>
    /// <param name="mode">The current display mode.</param>
    /// <returns>The page index.</returns>
    private static int PageIndex(DateOnly day, CalendarMode mode) => mode switch
    {
        CalendarMode.Month => (day.Year * MonthsPerYear) + day.Month,
        CalendarMode.Year => day.Year,
        _ => day.Year / YearsPerDecade
    };

    /// <summary>Determines whether a date falls within the owner's visible bounds.</summary>
    /// <param name="day">The date to classify.</param>
    /// <param name="owner">The owning calendar.</param>
    /// <returns>Whether it is visible.</returns>
    private static bool IsInRange(DateOnly day, Calendar owner) => PeriodIntersectsRange(day, day, owner);

    /// <summary>Determines whether a tile intersects the owner's visible bounds.</summary>
    /// <param name="start">The first day.</param>
    /// <param name="end">The last day.</param>
    /// <param name="owner">The owning calendar.</param>
    /// <returns>Whether the period intersects the display bounds.</returns>
    private static bool PeriodIntersectsRange(DateOnly start, DateOnly end, Calendar owner) =>
        (owner.DisplayDateStart is not { } lower || end >= DateOnly.FromDateTime(lower)) &&
        (owner.DisplayDateEnd is not { } upper || start <= DateOnly.FromDateTime(upper));

    /// <summary>Updates one month or year tile.</summary>
    /// <param name="button">The generated period tile.</param>
    /// <param name="owner">The owning calendar.</param>
    /// <param name="year">The tile's Gregorian year.</param>
    /// <param name="index">The tile's position in the grid.</param>
    private void UpdatePeriod(CalendarButton button, Calendar owner, int year, int index)
    {
        button.Owner = owner;
        if (year is < 1 or > MaximumYear)
        {
            button.DataContext = null;

            // WPF leaves the recycled label and states intact for an unrepresentable year.
            button.IsEnabled = false;
            button.Opacity = 0;
            return;
        }

        var decade = owner.DisplayDate.Year - (owner.DisplayDate.Year % YearsPerDecade);
        var period = new DateOnly(year, owner.DisplayMode == CalendarMode.Decade ? 1 : index + 1, 1);
        DateOnly end = owner.DisplayMode == CalendarMode.Decade
            ? new(year, MonthsPerYear, LastDecemberDay)
            : new(year, period.Month, DateTime.DaysInMonth(year, period.Month));
        button.DataContext = period.ToDateTime(TimeOnly.MinValue);
        var content = owner.DisplayMode == CalendarMode.Decade ? year.ToString(CalendarDateCulture.GetCulture(this)) : CalendarDateCulture.GetDateFormat(this).AbbreviatedMonthNames[index];
        button.SetCurrentValue(ContentControl.ContentProperty, content);
        button.Visibility = Visibility.Visible;
        var displayDate = DateOnly.FromDateTime(owner.DisplayDate);
        button.SetHasSelectedDays(displayDate >= period && displayDate <= end);
        var inRange = PeriodIntersectsRange(period, end, owner);
        button.IsEnabled = inRange;
        button.Opacity = inRange ? 1 : 0;
        button.SetInactive(owner.DisplayMode == CalendarMode.Decade && (year < decade || year > decade + LastYearOffset));
    }
}
