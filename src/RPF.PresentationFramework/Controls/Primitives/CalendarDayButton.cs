// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Primitives;

/// <summary>Displays one day of a calendar and reports the state of that day.</summary>
public sealed partial class CalendarDayButton : Button
{
    /// <summary>Identifies whether the day is blacked out.</summary>
    public static readonly DependencyProperty IsBlackedOutProperty;

    /// <summary>Identifies whether the day is highlighted.</summary>
    public static readonly DependencyProperty IsHighlightedProperty;

    /// <summary>Identifies whether the day is outside the displayed month.</summary>
    public static readonly DependencyProperty IsInactiveProperty;

    /// <summary>Identifies whether the day is selected.</summary>
    public static readonly DependencyProperty IsSelectedProperty;

    /// <summary>Identifies whether the day is today.</summary>
    public static readonly DependencyProperty IsTodayProperty;

    /// <summary>Authorizes the calendar to set whether a day is blacked out.</summary>
    private static readonly DependencyPropertyKey IsBlackedOutPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsBlackedOut),
        typeof(bool),
        typeof(CalendarDayButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>Authorizes the calendar to set whether a day is highlighted.</summary>
    private static readonly DependencyPropertyKey IsHighlightedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsHighlighted),
        typeof(bool),
        typeof(CalendarDayButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>Authorizes the calendar to set whether a day is outside the displayed month.</summary>
    private static readonly DependencyPropertyKey IsInactivePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsInactive),
        typeof(bool),
        typeof(CalendarDayButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>Authorizes the calendar to set whether a day is selected.</summary>
    private static readonly DependencyPropertyKey IsSelectedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsSelected),
        typeof(bool),
        typeof(CalendarDayButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>Authorizes the calendar to set whether a day is today.</summary>
    private static readonly DependencyPropertyKey IsTodayPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsToday),
        typeof(bool),
        typeof(CalendarDayButton),
        new FrameworkPropertyMetadata(false));

    /// <summary>Initializes the public day state properties from their keys.</summary>
    static CalendarDayButton()
    {
        IsBlackedOutProperty = IsBlackedOutPropertyKey.DependencyProperty;
        IsHighlightedProperty = IsHighlightedPropertyKey.DependencyProperty;
        IsInactiveProperty = IsInactivePropertyKey.DependencyProperty;
        IsSelectedProperty = IsSelectedPropertyKey.DependencyProperty;
        IsTodayProperty = IsTodayPropertyKey.DependencyProperty;
        RegisterDefaultPresentation();
    }

    /// <summary>Gets whether the day is blacked out.</summary>
    public bool IsBlackedOut => (bool)GetValue(IsBlackedOutProperty)!;

    /// <summary>Gets whether the day is highlighted.</summary>
    public bool IsHighlighted => (bool)GetValue(IsHighlightedProperty)!;

    /// <summary>Gets whether the day is outside the displayed month.</summary>
    public bool IsInactive => (bool)GetValue(IsInactiveProperty)!;

    /// <summary>Gets whether the day is selected.</summary>
    public bool IsSelected => (bool)GetValue(IsSelectedProperty)!;

    /// <summary>Gets whether the day is today.</summary>
    public bool IsToday => (bool)GetValue(IsTodayProperty)!;

    /// <summary>Sets the state of the day as the calendar reports it.</summary>
    /// <param name="isBlackedOut">Whether the day is blacked out.</param>
    /// <param name="isHighlighted">Whether the day is highlighted.</param>
    /// <param name="isInactive">Whether the day is outside the displayed month.</param>
    /// <param name="isSelected">Whether the day is selected.</param>
    /// <param name="isToday">Whether the day is today.</param>
    internal void SetDayState(bool isBlackedOut, bool isHighlighted, bool isInactive, bool isSelected, bool isToday)
    {
        SetValue(IsBlackedOutPropertyKey, isBlackedOut);
        SetValue(IsHighlightedPropertyKey, isHighlighted);
        SetValue(IsInactivePropertyKey, isInactive);
        SetValue(IsSelectedPropertyKey, isSelected);
        SetValue(IsTodayPropertyKey, isToday);
    }

    /// <summary>Creates the automation peer of the day, which is the calendar button peer.</summary>
    /// <returns>The calendar button peer.</returns>
    protected override AutomationPeer? OnCreateAutomationPeer() => new CalendarButtonAutomationPeer(this);
}
