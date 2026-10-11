// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>Maps the predefined cursors to the standard cursors of AppKit.</summary>
internal static class MacCursors
{
    /// <summary>Gets the standard cursor that is closest to a predefined cursor.</summary>
    /// <param name="type">The cursor kind.</param>
    /// <returns>The cursor, or null for the cursor that hides the pointer.</returns>
    /// <remarks>
    /// AppKit has no public busy, diagonal resize, pen or arrow-with-extras cursor, so those use the arrow or the crosshair.
    /// </remarks>
    internal static NSCursor? CursorOf(CursorType type) => type switch
    {
        CursorType.None => null,
        CursorType.No => NSCursor.OperationNotAllowedCursor,
        CursorType.Cross or CursorType.Pen or CursorType.SizeNESW or CursorType.SizeNWSE
            or CursorType.ScrollNW or CursorType.ScrollNE or CursorType.ScrollSW or CursorType.ScrollSE => NSCursor.CrosshairCursor,
        CursorType.Help => NSCursor.ContextualMenuCursor,
        CursorType.IBeam => NSCursor.IBeamCursor,
        _ => MovementCursorOf(type),
    };

    /// <summary>Gets a movement cursor, directional scroll cursor, or the default arrow.</summary>
    /// <param name="type">The cursor kind.</param>
    /// <returns>The matching cursor, or the arrow for other kinds.</returns>
    private static NSCursor MovementCursorOf(CursorType type) => type switch
    {
        CursorType.SizeAll or CursorType.ScrollAll => NSCursor.OpenHandCursor,
        CursorType.SizeNS or CursorType.ScrollNS => NSCursor.ResizeUpDownCursor,
        CursorType.SizeWE or CursorType.ScrollWE => NSCursor.ResizeLeftRightCursor,
        CursorType.Hand => NSCursor.PointingHandCursor,
        _ => DirectionalCursorOf(type),
    };

    /// <summary>Gets a directional scroll cursor, or the default arrow.</summary>
    /// <param name="type">The cursor kind.</param>
    /// <returns>The directional cursor, or the arrow for other kinds.</returns>
    private static NSCursor DirectionalCursorOf(CursorType type) => type switch
    {
        CursorType.ScrollN => NSCursor.ResizeUpCursor,
        CursorType.ScrollS => NSCursor.ResizeDownCursor,
        CursorType.ScrollW => NSCursor.ResizeLeftCursor,
        CursorType.ScrollE => NSCursor.ResizeRightCursor,
        _ => NSCursor.ArrowCursor,
    };
}
