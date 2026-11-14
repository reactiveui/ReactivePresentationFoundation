// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Controls.Primitives;

/// <summary>Provides bounded calendar arithmetic and the portable day appearance.</summary>
public sealed partial class CalendarItem
{
    /// <summary>Updates one month or year tile.</summary>
    /// <param name="button">The generated period tile.</param>
    /// <param name="owner">The owning calendar.</param>
    /// <param name="year">The tile's Gregorian year.</param>
    /// <param name="index">The tile's position in the grid.</param>
    private static void UpdatePeriod(CalendarButton button, Calendar owner, int year, int index)
    {
        button.Style = owner.CalendarButtonStyle;
        if (year is < 1 or > MaximumYear)
        {
            button.DataContext = null;
            button.Content = null;
            button.Visibility = Visibility.Hidden;
            button.IsEnabled = false;
            button.SetButtonState(false, true);
            return;
        }

        var decade = owner.DisplayDate.Year - (owner.DisplayDate.Year % YearsPerDecade);
        var period = new DateOnly(year, owner.DisplayMode == CalendarMode.Decade ? 1 : index + 1, 1);
        DateOnly end = owner.DisplayMode == CalendarMode.Decade
            ? new(year, MonthsPerYear, LastDecemberDay)
            : new(year, period.Month, DateTime.DaysInMonth(year, period.Month));
        button.DataContext = period.ToDateTime(TimeOnly.MinValue);
        button.Content = owner.DisplayMode == CalendarMode.Decade ? year.ToString(CultureInfo.CurrentCulture) : CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedMonthNames[index];
        button.Visibility = Visibility.Visible;
        button.IsEnabled = PeriodIntersectsRange(period, end, owner);
        button.SetButtonState(IsPeriodSelected(period, end, owner), owner.DisplayMode == CalendarMode.Decade && (year < decade || year > decade + LastYearOffset));
    }

    /// <summary>Finds a selected day within a displayed tile.</summary>
    /// <param name="start">The first represented day.</param>
    /// <param name="end">The last represented day.</param>
    /// <param name="owner">The owning calendar.</param>
    /// <returns>Whether the tile contains any selected day.</returns>
    private static bool IsPeriodSelected(DateOnly start, DateOnly end, Calendar owner)
    {
        foreach (var selection in owner.SelectedDates)
        {
            var day = DateOnly.FromDateTime(selection);
            if (day >= start && day <= end)
            {
                return true;
            }
        }

        return false;
    }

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

    /// <summary>Supplies the canonical grid dimensions when the template omits definitions.</summary>
    /// <param name="grid">The named grid.</param>
    /// <param name="rows">The required rows.</param>
    /// <param name="columns">The required columns.</param>
    private static void EnsureGrid(Grid grid, int rows, int columns)
    {
        while (grid.RowDefinitions.Count < rows)
        {
            grid.RowDefinitions.Add(new());
        }

        while (grid.ColumnDefinitions.Count < columns)
        {
            grid.ColumnDefinitions.Add(new());
        }
    }

    /// <summary>Applies the optional today outline while application styles retain their own border choices.</summary>
    /// <param name="button">The day to update.</param>
    /// <param name="highlightToday">Whether the current day receives an outline.</param>
    private static void UpdateDayAppearance(CalendarDayButton button, bool highlightToday)
    {
        if (button.Style is not null)
        {
            return;
        }

        var outlineToday = button.IsToday && highlightToday && !button.IsBlackedOut;
        button.SetStyleValue(BorderBrushProperty, outlineToday ? Brushes.Gray : Brushes.Transparent, BaseValueSourceInternal.ThemeStyle);
        button.SetStyleValue(BorderThicknessProperty, new Thickness(outlineToday ? 1 : 0), BaseValueSourceInternal.ThemeStyle);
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
}
