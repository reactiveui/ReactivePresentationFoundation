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
        new FrameworkPropertyMetadata(false, Control.OnVisualStatePropertyChanged));

    /// <summary>Authorizes the calendar to set whether the range is outside the displayed range.</summary>
    private static readonly DependencyPropertyKey IsInactivePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsInactive),
        typeof(bool),
        typeof(CalendarButton),
        new FrameworkPropertyMetadata(false, Control.OnVisualStatePropertyChanged));

    /// <summary>Initializes the public state properties from their keys.</summary>
    static CalendarButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(CalendarButton), new FrameworkPropertyMetadata(typeof(CalendarButton)));
        HasSelectedDaysProperty = HasSelectedDaysPropertyKey.DependencyProperty;
        IsInactiveProperty = IsInactivePropertyKey.DependencyProperty;
    }

    /// <summary>Gets whether the range the button moves to has selected days.</summary>
    public bool HasSelectedDays => (bool)GetValue(HasSelectedDaysProperty)!;

    /// <summary>Gets whether the range the button moves to is outside the displayed range.</summary>
    public bool IsInactive => (bool)GetValue(IsInactiveProperty)!;

    /// <summary>Gets or sets the calendar that shows the button.</summary>
    internal Calendar? Owner { get; set; }

    /// <summary>Moves the button to the visual states of its properties, as <c>CalendarButton.ChangeVisualState</c> of WPF does.</summary>
    /// <param name="useTransitions">Whether the state change should use transitions.</param>
    internal override void ChangeVisualState(bool useTransitions)
    {
        if (HasSelectedDays)
        {
            VisualStates.GoToState(this, useTransitions, VisualStates.StateSelected, VisualStates.StateUnselected);
        }
        else
        {
            _ = VisualStateManager.GoToState(this, VisualStates.StateUnselected, useTransitions);
        }

        if (IsInactive)
        {
            _ = VisualStateManager.GoToState(this, VisualStates.StateInactive, useTransitions);
        }
        else
        {
            VisualStates.GoToState(this, useTransitions, VisualStates.StateActive, VisualStates.StateInactive);
        }

        if (IsKeyboardFocused)
        {
            VisualStates.GoToState(this, useTransitions, VisualStates.StateCalendarButtonFocused, VisualStates.StateCalendarButtonUnfocused);
        }
        else
        {
            _ = VisualStateManager.GoToState(this, VisualStates.StateCalendarButtonUnfocused, useTransitions);
        }

        base.ChangeVisualState(useTransitions);
    }

    /// <summary>Sets selection before the calendar updates the tile's availability.</summary>
    /// <param name="hasSelectedDays">Whether the range has selected days.</param>
    internal void SetHasSelectedDays(bool hasSelectedDays) => SetValue(HasSelectedDaysPropertyKey, hasSelectedDays);

    /// <summary>Sets the inactive state after the calendar updates the tile's availability.</summary>
    /// <param name="isInactive">Whether the range is outside the displayed range.</param>
    internal void SetInactive(bool isInactive) => SetValue(IsInactivePropertyKey, isInactive);

    /// <summary>Creates the automation peer of the button, which is the calendar button peer.</summary>
    /// <returns>The calendar button peer.</returns>
    protected override AutomationPeer? OnCreateAutomationPeer() => new CalendarButtonAutomationPeer(this);
}
