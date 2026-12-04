// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>The rules by which the cursors of a cursor file become the cursors of AppKit, kept apart from AppKit so that they run on every platform.</summary>
internal static class MacCursorRules
{
    /// <summary>Gets the hot spot of an image kept inside the image, as AppKit requires; a cursor file may name a point outside.</summary>
    /// <param name="frame">The image.</param>
    /// <returns>The hot spot in points, where one pixel of the image is one point.</returns>
    internal static (int X, int Y) Hotspot(CursorFrame frame) => (Math.Clamp(frame.HotspotX, 0, frame.Width - 1), Math.Clamp(frame.HotspotY, 0, frame.Height - 1));

    /// <summary>Gets the step that follows another, wrapping to the first after the last.</summary>
    /// <param name="step">The current step.</param>
    /// <param name="count">The number of steps.</param>
    /// <returns>The next step.</returns>
    internal static int NextStep(int step, int count) => count <= 1 ? 0 : (step + 1) % count;

    /// <summary>Gets what the backend answers for a cursor request: a cursor file that cannot be decoded shows the arrow and is not applied.</summary>
    /// <param name="customCursor">The bytes of the cursor file, or an empty array for a predefined cursor.</param>
    /// <param name="decoded">Receives the decoded cursor when the file could be decoded.</param>
    /// <returns>Whether the request is for a cursor file that decoded.</returns>
    internal static bool TryDecodeCustom(byte[] customCursor, out DecodedCursor decoded)
    {
        decoded = default;
        return customCursor.Length != 0 && CursorFileDecoder.TryDecode(customCursor, out decoded);
    }
}
