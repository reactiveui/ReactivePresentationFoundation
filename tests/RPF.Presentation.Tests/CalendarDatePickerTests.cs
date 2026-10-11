// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using Calendar = System.Windows.Controls.Calendar;

namespace RPF.Presentation.Tests;

/// <summary>Verifies calendar and date editor state without a native window.</summary>
public sealed class CalendarDatePickerTests
{
    /// <summary>The selected dates expected when a three-day range contains one blackout date.</summary>
    private const int SelectedRangeCount = 2;

    /// <summary>The native notifications raised by picker-originated selection coercion.</summary>
    private const int PickerSelectionNotifications = 2;

    /// <summary>Selection and blackout edits preserve their common invariant.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionAndBlackoutStayConsistentAsync()
    {
        var calendar = new Calendar
        {
            SelectionMode = CalendarSelectionMode.MultipleRange
        };
        var changes = 0;
        calendar.SelectedDatesChanged += (_, _) => changes++;
        var start = DateTime.Parse("2026-10-10", CultureInfo.InvariantCulture);
        calendar.BlackoutDates.Add(new(start.AddDays(1)));
        calendar.SelectedDates.AddRange(start, start.AddDays(SelectedRangeCount));
        await Assert.That(calendar.SelectedDates.Count).IsEqualTo(SelectedRangeCount);
        await Assert.That(calendar.SelectedDate).IsEqualTo(start);
        await Assert.That(changes).IsEqualTo(1);
        var range = calendar.BlackoutDates[0];
        var rejected = false;
        try
        {
            range.Start = start;
        }
        catch (ArgumentOutOfRangeException)
        {
            rejected = true;
        }

        await Assert.That(rejected).IsTrue();
        await Assert.That(range.Start).IsEqualTo(start.AddDays(1));
        calendar.SelectionMode = CalendarSelectionMode.None;
        await Assert.That(calendar.SelectedDate).IsNull();
        await Assert.That(calendar.SelectedDates.Count).IsEqualTo(0);
    }

    /// <summary>Display boundaries constrain navigation while selected dates expand the range.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisplayBoundariesAndSelectionCoerceAsync()
    {
        const int daysAfterMonth = 9;
        var start = DateTime.Parse("2026-01-01", CultureInfo.InvariantCulture);
        var calendar = new Calendar
        {
            DisplayDateStart = start,
            DisplayDateEnd = start.AddMonths(1).AddDays(-1),
            DisplayDate = start.AddDays(-1)
        };
        await Assert.That(calendar.DisplayDate).IsEqualTo(start);
        calendar.SelectedDate = start.AddMonths(1).AddDays(daysAfterMonth);
        await Assert.That(calendar.DisplayDateEnd).IsEqualTo(start.AddMonths(1).AddDays(daysAfterMonth));
        calendar.SelectedDates.Clear();
        await Assert.That(calendar.SelectedDate).IsNull();
    }

    /// <summary>Culture formatted text updates selection and reports invalid input.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextDateAndValidationEventsSynchronizeAsync()
    {
        var picker = new DatePicker
        {
            SelectedDateFormat = DatePickerFormat.Short
        };
        var date = DateTime.Parse("2026-10-21", CultureInfo.InvariantCulture);
        var changes = 0;
        var failures = 0;
        picker.SelectedDateChanged += (_, _) => changes++;
        picker.DateValidationError += (_, _) => failures++;
        picker.Text = date.ToString("d", CultureInfo.CurrentCulture);
        await Assert.That(picker.SelectedDate).IsEqualTo(date);
        await Assert.That(changes).IsEqualTo(PickerSelectionNotifications);
        picker.Text = "not a date";
        await Assert.That(failures).IsEqualTo(1);
        await Assert.That(picker.SelectedDate).IsEqualTo(date);
        await Assert.That(picker.Text).IsEqualTo(date.ToString("d", CultureInfo.CurrentCulture));
        picker.SelectedDate = null;
        await Assert.That(picker.Text).IsEqualTo(date.ToString("d", CultureInfo.CurrentCulture));
    }
}
