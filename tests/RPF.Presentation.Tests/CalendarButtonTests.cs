// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the range state and automation peer of a calendar navigation button.</summary>
public sealed class CalendarButtonTests
{
    /// <summary>A new navigation button reports no special state.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NewButtonReportsNoSpecialState()
    {
        CalendarButton button = new();

        await Assert.That(button.HasSelectedDays).IsFalse();
        await Assert.That(button.IsInactive).IsFalse();
    }

    /// <summary>The calendar sets the state of the button, and the button reports it.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SetButtonStateIsReportedByTheButton()
    {
        CalendarButton button = new();

        const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;
        _ = typeof(CalendarButton).GetMethod("SetHasSelectedDays", Flags)!.Invoke(button, [true]);
        _ = typeof(CalendarButton).GetMethod("SetInactive", Flags)!.Invoke(button, [true]);

        await Assert.That(button.HasSelectedDays).IsTrue();
        await Assert.That(button.IsInactive).IsTrue();
    }

    /// <summary>The button state properties are read-only to clients.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ButtonStatePropertiesAreReadOnly()
    {
        await Assert.That(CalendarButton.HasSelectedDaysProperty.ReadOnly).IsTrue();
        await Assert.That(CalendarButton.IsInactiveProperty.ReadOnly).IsTrue();
    }

    /// <summary>A calendar button is sealed, as in WPF.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task CalendarButtonIsSealed()
    {
        await Assert.That(typeof(CalendarButton).IsSealed).IsTrue();
    }

    /// <summary>A calendar button exposes the calendar button automation peer.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task CalendarButtonExposesTheCalendarButtonPeer()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new CalendarButton());

        await Assert.That(peer is CalendarButtonAutomationPeer).IsTrue();
    }
}
