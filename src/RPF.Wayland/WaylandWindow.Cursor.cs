// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>Holds the custom cursor of the window and moves an animated cursor on.</summary>
internal sealed partial class WaylandWindow
{
    /// <summary>The time in milliseconds at which an animated cursor shows its next step.</summary>
    private double _nextCursorStep;

    /// <summary>Gets or sets the cursor made of images shown while the pointer is over this window, or null when the window shows a shape of <see cref="CursorShape"/>.</summary>
    internal WaylandCustomCursor? CustomCursor { get; set; }

    /// <summary>Gets or sets the step of the custom cursor that is shown.</summary>
    internal int CursorStep { get; set; }

    /// <summary>Gets the time before an animated cursor shows its next step, or minus one when no cursor animates over this window.</summary>
    internal int CursorAnimationTimeout => CustomCursor is not { IsAnimated: true } || !_client.HoldsPointer(this)
        ? Timeout.Infinite
        : (int)Math.Clamp(Math.Ceiling(_nextCursorStep - ElapsedMilliseconds()), 0, int.MaxValue);

    /// <summary>Records when an animated cursor shows its next step.</summary>
    /// <param name="delayMilliseconds">The time in milliseconds from now.</param>
    internal void ScheduleCursorStep(int delayMilliseconds) => _nextCursorStep = ElapsedMilliseconds() + delayMilliseconds;

    /// <summary>Shows the next step of an animated cursor when its time has come.</summary>
    private void PumpCursorAnimation()
    {
        if (CustomCursor is not { IsAnimated: true } cursor || !_client.HoldsPointer(this) || ElapsedMilliseconds() < _nextCursorStep)
        {
            return;
        }

        CursorStep = (CursorStep + 1) % cursor.Sequence.Length;
        _client.ShowCursorStep(this);
    }
}
