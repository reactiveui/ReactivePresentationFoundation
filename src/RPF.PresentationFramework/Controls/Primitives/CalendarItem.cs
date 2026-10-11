// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

/// <summary>Represents the currently displayed month or year on a <see cref="Calendar"/>.</summary>
/// <remarks>A calendar owns its named PART_CalendarItem while that template remains applied.</remarks>
public sealed partial class CalendarItem : Control
{
    /// <summary>Stores the resource key of the day title template.</summary>
    private static ComponentResourceKey? _dayTitleTemplateResourceKey;

    /// <summary>Gets the key of the template for the day titles of a month.</summary>
    public static ComponentResourceKey DayTitleTemplateResourceKey => _dayTitleTemplateResourceKey ??= new(typeof(CalendarItem), "DayTitleTemplate");

    /// <summary>Gets or sets the calendar whose applied template contains this item.</summary>
    internal Calendar? Owner
    {
        get;
        set
        {
            field = value;
            UpdatePresentation();
        }
    }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        DetachPresentation();
        base.OnApplyTemplate();
        AttachPresentation();
        UpdatePresentation();
    }

    /// <summary>Moves the item to the disabled or the normal state, as <c>CalendarItem.ChangeVisualState</c> of WPF does.</summary>
    /// <param name="useTransitions">Whether the state change should use transitions.</param>
    internal override void ChangeVisualState(bool useTransitions)
    {
        _ = VisualStateManager.GoToState(this, IsEnabled ? VisualStates.StateNormal : VisualStates.StateDisabled, useTransitions);
        base.ChangeVisualState(useTransitions);
    }

    /// <inheritdoc/>
    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        ReleaseCapture();
    }

    /// <inheritdoc/>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        ReleaseCapture();
    }

    /// <summary>Releases the mouse capture when this control holds it.</summary>
    private void ReleaseCapture()
    {
        if (!ReferenceEquals(Mouse.Captured, this))
        {
            return;
        }

        ReleaseMouseCapture();
    }
}
