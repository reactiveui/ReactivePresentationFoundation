// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/VisualStates.cs.
namespace System.Windows.Controls;

/// <summary>Names the visual states of the controls that use them from code, and moves a control to the first state its template has.</summary>
internal static class VisualStates
{
    /// <summary>The state of a day that is today.</summary>
    internal const string StateToday = "Today";

    /// <summary>The state of a day that is not today.</summary>
    internal const string StateRegularDay = "RegularDay";

    /// <summary>The state of a day that is blacked out.</summary>
    internal const string StateBlackoutDay = "BlackoutDay";

    /// <summary>The state of a day that is not blacked out.</summary>
    internal const string StateNormalDay = "NormalDay";

    /// <summary>The state of a calendar button that has no keyboard focus.</summary>
    internal const string StateCalendarButtonUnfocused = "CalendarButtonUnfocused";

    /// <summary>The state of a calendar button that has the keyboard focus.</summary>
    internal const string StateCalendarButtonFocused = "CalendarButtonFocused";

    /// <summary>The state of a control that is enabled and has no mouse or press.</summary>
    internal const string StateNormal = "Normal";

    /// <summary>The state of a control that the mouse is over.</summary>
    internal const string StateMouseOver = "MouseOver";

    /// <summary>The state of a text box that is read only.</summary>
    internal const string StateReadOnly = "ReadOnly";

    /// <summary>The state of a button that is pressed.</summary>
    internal const string StatePressed = "Pressed";

    /// <summary>The state of a control that is disabled.</summary>
    internal const string StateDisabled = "Disabled";

    /// <summary>The state of a control that has no keyboard focus.</summary>
    internal const string StateUnfocused = "Unfocused";

    /// <summary>The state of a control that has the keyboard focus.</summary>
    internal const string StateFocused = "Focused";

    /// <summary>The state of a calendar button whose range has selected days.</summary>
    internal const string StateSelected = "Selected";

    /// <summary>The state of a calendar button whose range has no selected days.</summary>
    internal const string StateUnselected = "Unselected";

    /// <summary>The state of a calendar button whose range is displayed.</summary>
    internal const string StateActive = "Active";

    /// <summary>The state of a calendar button whose range is not displayed.</summary>
    internal const string StateInactive = "Inactive";

    /// <summary>The state of a date picker text box that shows its watermark.</summary>
    internal const string StateWatermarked = "Watermarked";

    /// <summary>The state of a date picker text box that shows no watermark.</summary>
    internal const string StateUnwatermarked = "Unwatermarked";

    /// <summary>Moves a control to the first of two states that its template has.</summary>
    /// <param name="control">The control.</param>
    /// <param name="useTransitions">Whether the change plays a transition.</param>
    /// <param name="first">The state to try first.</param>
    /// <param name="second">The state to try when the template has no first state.</param>
    internal static void GoToState(Control control, bool useTransitions, string first, string second)
    {
        if (VisualStateManager.GoToState(control, first, useTransitions))
        {
            return;
        }

        _ = VisualStateManager.GoToState(control, second, useTransitions);
    }
}
