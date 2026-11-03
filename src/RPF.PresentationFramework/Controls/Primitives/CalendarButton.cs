// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Primitives;

/// <summary>Displays a calendar navigation button and reports the state of the range it moves to.</summary>
public sealed class CalendarButton : Button
{
    /// <summary>Identifies whether the range the button moves to has selected days.</summary>
    public static readonly DependencyProperty HasSelectedDaysProperty;

    /// <summary>Identifies whether the range the button moves to is outside the displayed range.</summary>
    public static readonly DependencyProperty IsInactiveProperty;

    /// <summary>Authorizes the calendar to set whether the range has selected days.</summary>
    private static readonly DependencyPropertyKey HasSelectedDaysPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSelectedDays),
        typeof(bool),
        typeof(CalendarButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>Authorizes the calendar to set whether the range is outside the displayed range.</summary>
    private static readonly DependencyPropertyKey IsInactivePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsInactive),
        typeof(bool),
        typeof(CalendarButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>Initializes the public state properties from their keys.</summary>
    static CalendarButton()
    {
        HasSelectedDaysProperty = HasSelectedDaysPropertyKey.DependencyProperty;
        IsInactiveProperty = IsInactivePropertyKey.DependencyProperty;
    }

    /// <summary>Gets whether the range the button moves to has selected days.</summary>
    public bool HasSelectedDays => (bool)GetValue(HasSelectedDaysProperty)!;

    /// <summary>Gets whether the range the button moves to is outside the displayed range.</summary>
    public bool IsInactive => (bool)GetValue(IsInactiveProperty)!;

    /// <summary>Sets the state of the button as the calendar reports it.</summary>
    /// <param name="hasSelectedDays">Whether the range has selected days.</param>
    /// <param name="isInactive">Whether the range is outside the displayed range.</param>
    internal void SetButtonState(bool hasSelectedDays, bool isInactive)
    {
        SetValue(HasSelectedDaysPropertyKey, hasSelectedDays);
        SetValue(IsInactivePropertyKey, isInactive);
    }

    /// <summary>Creates the automation peer of the button, which is the calendar button peer.</summary>
    /// <returns>The calendar button peer.</returns>
    protected override AutomationPeer? OnCreateAutomationPeer() => new CalendarButtonAutomationPeer(this);
}
