// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optional native support for changing the shape of the mouse cursor over a window.</summary>
/// <remarks>
/// The backend keeps the cursor of the window and shows it again whenever the pointer enters the window or the system asks for it,
/// so the host sends a cursor only when it changes.
/// </remarks>
internal interface INativeCursorBackend
{
    /// <summary>Shows a cursor while the pointer is over a window.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="type">The predefined cursor kind. <see cref="CursorType.None"/> hides the cursor unless custom cursor data is supplied.</param>
    /// <param name="customCursor">The bytes of a cursor file, or an empty array for a predefined cursor.</param>
    /// <returns>Whether the backend applied the cursor.</returns>
    bool SetCursor(ulong handle, CursorType type, byte[] customCursor);
}
