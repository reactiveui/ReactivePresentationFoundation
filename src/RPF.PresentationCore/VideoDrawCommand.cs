// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Retains a live media source identity instead of a transient pixel pointer.</summary>
/// <param name="Player">The shared playback source.</param>
/// <param name="Rect">The destination rectangle.</param>
/// <param name="RectangleClock">Optional rectangle animation.</param>
public sealed record VideoDrawCommand(MediaPlayer Player, Rect Rect, AnimationClock? RectangleClock = null) : DrawCommand
{
    /// <summary>Acquires the current independent render lease. The caller must dispose it after paint/upload.</summary>
    /// <returns>A retained current frame, or null before a frame is due.</returns>
    public IMediaFrameLease? AcquireFrame() => Player.AcquireVideoFrame();

    /// <summary>Gets the rectangle at the animation clock's current time.</summary>
    /// <returns>The current destination rectangle.</returns>
    public Rect GetRectangle() => RectangleClock is null ? Rect : (Rect)RectangleClock.GetCurrentValue(Rect, Rect);
}
