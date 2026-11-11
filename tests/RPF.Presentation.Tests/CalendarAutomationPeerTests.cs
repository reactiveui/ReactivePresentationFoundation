// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the calendar and date automation peers.</summary>
public sealed class CalendarAutomationPeerTests
{
    /// <summary>The year used by the tests.</summary>
    private const int Year = 2024;

    /// <summary>The month used by the tests.</summary>
    private const int Month = 2;

    /// <summary>The day used by the tests.</summary>
    private const int Day = 15;

    /// <summary>The number of cells of the month grid.</summary>
    private const int MonthCells = 42;

    /// <summary>The number of cells of the year grid.</summary>
    private const int YearCells = 12;

    /// <summary>The zero-based row of the test day in the month grid.</summary>
    private const int DayRow = 2;

    /// <summary>The zero-based column of the test day in the month grid.</summary>
    private const int DayColumn = 4;

    /// <summary>The number of columns of the month grid.</summary>
    private const int MonthColumns = 7;

    /// <summary>Verifies the calendar peer metadata and patterns.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CalendarPeerDescribesTheCalendar()
    {
        var calendar = CreateCalendar();
        var peer = (CalendarAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(calendar)!;

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Calendar);
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(Calendar));
        await Assert.That(ReferenceEquals(peer.GetPattern(PatternInterface.Grid), peer)).IsTrue();
        await Assert.That(ReferenceEquals(peer.GetPattern(PatternInterface.ItemContainer), peer)).IsTrue();
        await Assert.That(peer.GetChildren().Count).IsEqualTo(MonthCells);
        await Assert.That(((IGridProvider)peer).RowCount).IsEqualTo(MonthCells / MonthColumns);
        await Assert.That(((IGridProvider)peer).ColumnCount).IsEqualTo(MonthColumns);
    }

    /// <summary>Verifies a day peer reports its grid position and invoking it selects the date.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task InvokingADayPeerSelectsTheDate()
    {
        var calendar = CreateCalendar();
        var peer = new CalendarAutomationPeer(calendar);
        var day = (DateTimeAutomationPeer)peer.GetChildren()[(DayRow * MonthColumns) + DayColumn];

        await Assert.That(((IGridItemProvider)day).Row).IsEqualTo(DayRow);
        await Assert.That(((IGridItemProvider)day).Column).IsEqualTo(DayColumn);
        await Assert.That(day.GetAutomationControlType()).IsEqualTo(AutomationControlType.Button);
        await Assert.That(((ISelectionItemProvider)day).IsSelected).IsFalse();

        ((IInvokeProvider)day).Invoke();

        await Assert.That(calendar.SelectedDate).IsEqualTo(At(Year, Month, Day));
        await Assert.That(((ISelectionItemProvider)day).IsSelected).IsTrue();
        await Assert.That(((ISelectionProvider)peer).GetSelection()!.Length).IsEqualTo(1);
    }

    /// <summary>Verifies the multiple view provider switches the display mode and invoking a month drills down.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ViewsFollowTheDisplayMode()
    {
        var calendar = CreateCalendar();
        var peer = new CalendarAutomationPeer(calendar);
        var views = (IMultipleViewProvider)peer;

        views.SetCurrentView((int)CalendarMode.Year);

        await Assert.That(calendar.DisplayMode).IsEqualTo(CalendarMode.Year);
        await Assert.That(views.CurrentView).IsEqualTo((int)CalendarMode.Year);
        await Assert.That(views.GetSupportedViews().Length).IsEqualTo(Month + 1);
        await Assert.That(peer.GetChildren().Count).IsEqualTo(YearCells);

        ((IInvokeProvider)peer.GetChildren()[Month]).Invoke();

        await Assert.That(calendar.DisplayMode).IsEqualTo(CalendarMode.Month);
        await Assert.That(calendar.DisplayDate.Month).IsEqualTo(Month + 1);
    }

    /// <summary>Verifies a date that is not displayed throws when queried and is found through the item container.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DatesOutsideTheGridAreNotAvailable()
    {
        var calendar = CreateCalendar();
        var peer = new CalendarAutomationPeer(calendar);
        var day = (DateTimeAutomationPeer)peer.GetChildren()[0];
        calendar.DisplayDate = At(Year + 1, Month, 1);

        await Assert.That(day.GetPattern(PatternInterface.GridItem)).IsNull();
        await Assert.That(day.GetPattern(PatternInterface.VirtualizedItem)).IsNotNull();

        ((IVirtualizedItemProvider)day).Realize();

        await Assert.That(calendar.DisplayDate.Year).IsEqualTo(Year);
    }

    /// <summary>Creates a calendar with a fixed display date.</summary>
    /// <returns>The calendar.</returns>
    private static Calendar CreateCalendar() => new()
    {
        FirstDayOfWeek = DayOfWeek.Sunday,
        DisplayDate = At(Year, Month, 1),
    };

    /// <summary>Creates a local date.</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month.</param>
    /// <param name="day">The day.</param>
    /// <returns>The date at midnight.</returns>
    private static DateTime At(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Local);
}
