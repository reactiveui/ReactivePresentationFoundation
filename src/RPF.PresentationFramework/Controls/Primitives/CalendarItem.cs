// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

/// <summary>Represents the currently displayed month or year on a <see cref="Calendar"/>.</summary>
/// <remarks>
/// RPF's <see cref="Calendar"/> does not use a template, so this control is not created by it. It supplies the public
/// surface of the WPF type, and releases mouse capture when the mouse button is released or capture is lost.
/// </remarks>
public sealed class CalendarItem : Control
{
    /// <summary>Stores the resource key of the day title template.</summary>
    private static ComponentResourceKey? _dayTitleTemplateResourceKey;

    /// <summary>Gets the key of the template for the day titles of a month.</summary>
    public static ComponentResourceKey DayTitleTemplateResourceKey => _dayTitleTemplateResourceKey ??= new(typeof(CalendarItem), "DayTitleTemplate");

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1181", Justification = "Preserves the canonical WPF override.")]
    public override void OnApplyTemplate() => base.OnApplyTemplate();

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
