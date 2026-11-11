// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Calendar = System.Windows.Controls.Calendar;

namespace System.Windows.Automation.Peers;

/// <summary>
/// Computes the grid of dates that a <see cref="Calendar"/> displays in each <see cref="CalendarMode"/>. RPF calendars have no
/// per-date elements, so the calendar peers derive their layout from the calendar state with the same arithmetic WPF uses to fill its buttons.
/// </summary>
[SuppressMessage("Usage", "SST2017", Justification = "Calendar arithmetic uses DateTime values required by the canonical calendar contract.")]
[SuppressMessage("Usage", "SST1451", Justification = "Calendar dates carry no time zone; they are dates in the calendar's own frame.")]
internal static class CalendarGrid
{
    /// <summary>The number of days in a week, which is the number of columns of the month grid.</summary>
    internal const int DaysInWeek = 7;

    /// <summary>The number of weeks that the month grid shows.</summary>
    internal const int WeekRows = 6;

    /// <summary>The number of columns of the year and decade grids.</summary>
    internal const int YearColumns = 4;

    /// <summary>The number of rows of the year and decade grids.</summary>
    internal const int YearRows = 3;

    /// <summary>The number of years in a decade.</summary>
    private const int YearsInDecade = 10;

    /// <summary>The number of months in a year.</summary>
    private const int MonthsInYear = 12;

    /// <summary>Gets the number of columns of the grid of a mode.</summary>
    /// <param name="mode">The display mode.</param>
    /// <returns>The column count.</returns>
    internal static int GetColumnCount(CalendarMode mode) => mode == CalendarMode.Month ? DaysInWeek : YearColumns;

    /// <summary>Gets the number of rows of the grid of a mode, not counting the day titles.</summary>
    /// <param name="mode">The display mode.</param>
    /// <returns>The row count.</returns>
    internal static int GetRowCount(CalendarMode mode) => mode == CalendarMode.Month ? WeekRows : YearRows;

    /// <summary>Gets the date at a cell of the grid.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <param name="mode">The display mode.</param>
    /// <param name="index">The zero-based cell index in row-major order.</param>
    /// <returns>The date, or null when the cell lies outside the supported date range.</returns>
    internal static DateTime? GetDate(Calendar calendar, CalendarMode mode, int index)
    {
        var first = GetFirstCell(calendar.DisplayDate, mode, calendar.FirstDayOfWeek);
        try
        {
            return mode switch
            {
                CalendarMode.Month => first.AddDays(index),
                CalendarMode.Year => first.AddMonths(index),
                _ => first.AddYears(index),
            };
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary>Gets the cell index of a date in the grid that a calendar currently displays.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <param name="mode">The display mode of the date.</param>
    /// <param name="date">The date.</param>
    /// <returns>The zero-based row-major index, or -1 when the grid of the calendar does not show the date.</returns>
    internal static int IndexOf(Calendar calendar, CalendarMode mode, DateTime date)
    {
        if (calendar.DisplayMode != mode)
        {
            return -1;
        }

        var first = GetFirstCell(calendar.DisplayDate, mode, calendar.FirstDayOfWeek);
        var index = mode switch
        {
            CalendarMode.Month => (date.Date - first).Days,
            CalendarMode.Year => ((date.Year - first.Year) * MonthsInYear) + date.Month - first.Month,
            _ => date.Year - first.Year,
        };

        return index >= 0 && index < GetRowCount(mode) * GetColumnCount(mode) ? index : -1;
    }

    /// <summary>Gets the date that a grid cell identifies in the key used to compare peers.</summary>
    /// <param name="mode">The display mode.</param>
    /// <param name="date">The date to normalise.</param>
    /// <returns>The first day of the day, month or year that the date falls in.</returns>
    internal static DateTime Normalize(CalendarMode mode, DateTime date) => mode switch
    {
        CalendarMode.Month => date.Date,
        CalendarMode.Year => new(date.Year, date.Month, 1),
        _ => new(date.Year, 1, 1),
    };

    /// <summary>Formats the name of a cell.</summary>
    /// <param name="mode">The display mode.</param>
    /// <param name="date">The date of the cell.</param>
    /// <returns>The long date, year and month, or year text.</returns>
    internal static string FormatName(CalendarMode mode, DateTime date)
    {
        var culture = CultureInfo.CurrentCulture;
        return mode switch
        {
            CalendarMode.Month => date.ToString("D", culture),
            CalendarMode.Year => date.ToString(culture.DateTimeFormat.YearMonthPattern, culture),
            _ => date.Year.ToString(culture),
        };
    }

    /// <summary>Gets the date of the first cell of the grid.</summary>
    /// <param name="displayDate">The display date.</param>
    /// <param name="mode">The display mode.</param>
    /// <param name="firstDayOfWeek">The first day of the week.</param>
    /// <returns>The first cell's date, clamped to the supported range.</returns>
    private static DateTime GetFirstCell(DateTime displayDate, CalendarMode mode, DayOfWeek firstDayOfWeek)
    {
        switch (mode)
        {
            case CalendarMode.Month:
            {
                var firstOfMonth = new DateTime(displayDate.Year, displayDate.Month, 1);
                var offset = ((int)firstOfMonth.DayOfWeek - (int)firstDayOfWeek + DaysInWeek) % DaysInWeek;
                offset = offset == 0 ? DaysInWeek : offset;
                return firstOfMonth > DateTime.MinValue.AddDays(offset) ? firstOfMonth.AddDays(-offset) : DateTime.MinValue;
            }

            case CalendarMode.Year:
                return new(displayDate.Year, 1, 1);

            default:
            {
                var decadeStart = displayDate.Year - (displayDate.Year % YearsInDecade);
                return new(Math.Max(1, decadeStart - 1), 1, 1);
            }
        }
    }
}
