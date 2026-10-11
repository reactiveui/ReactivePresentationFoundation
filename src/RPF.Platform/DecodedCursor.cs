// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>The images of a cursor file and the order and time in which they are shown.</summary>
/// <param name="Frames">The distinct images.</param>
/// <param name="Sequence">The index into <paramref name="Frames"/> that each step shows.</param>
/// <param name="DelaysMilliseconds">The time each step is shown.</param>
internal readonly record struct DecodedCursor(CursorFrame[] Frames, int[] Sequence, int[] DelaysMilliseconds)
{
    /// <summary>Gets a value indicating whether the cursor has more than one step, so that it must be redrawn over time.</summary>
    internal bool IsAnimated => Sequence.Length > 1;
}
