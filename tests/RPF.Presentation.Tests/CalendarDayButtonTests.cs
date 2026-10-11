// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the day state and automation peer of a calendar day button.</summary>
public sealed class CalendarDayButtonTests
{
    /// <summary>A new day button reports no special state.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NewDayButtonReportsNoSpecialState()
    {
        CalendarDayButton day = new();

        await Assert.That(day.IsBlackedOut).IsFalse();
        await Assert.That(day.IsHighlighted).IsFalse();
        await Assert.That(day.IsInactive).IsFalse();
        await Assert.That(day.IsSelected).IsFalse();
        await Assert.That(day.IsToday).IsFalse();
    }

    /// <summary>The calendar sets the state of a day, and the day reports it.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SetDayStateIsReportedByTheDay()
    {
        CalendarDayButton day = new();

        _ = typeof(CalendarDayButton)
            .GetMethod("SetDayState", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(day, [true, false, true, false, true]);

        await Assert.That(day.IsBlackedOut).IsTrue();
        await Assert.That(day.IsHighlighted).IsFalse();
        await Assert.That(day.IsInactive).IsTrue();
        await Assert.That(day.IsSelected).IsFalse();
        await Assert.That(day.IsToday).IsTrue();
    }

    /// <summary>The day state properties are read-only to clients.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DayStatePropertiesAreReadOnly()
    {
        await Assert.That(CalendarDayButton.IsTodayProperty.ReadOnly).IsTrue();
        await Assert.That(CalendarDayButton.IsBlackedOutProperty.ReadOnly).IsTrue();
    }

    /// <summary>A day button is a button.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DayButtonIsAButton()
    {
        Button button = new CalendarDayButton();

        await Assert.That(button is CalendarDayButton).IsTrue();
    }

    /// <summary>A day button exposes the calendar button automation peer.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DayButtonExposesTheCalendarButtonPeer()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new CalendarDayButton());

        await Assert.That(peer is CalendarButtonAutomationPeer).IsTrue();
    }
}
