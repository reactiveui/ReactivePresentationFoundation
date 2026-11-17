// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>Shows the mouse cursor over the content of the window.</summary>
internal sealed partial class MacWindow
{
    /// <summary>The predefined cursor shown over the content.</summary>
    private CursorType _cursor = CursorType.Arrow;

    /// <summary>Whether the pointer is hidden by this window.</summary>
    private bool _pointerHidden;

    /// <summary>Chooses the cursor shown over the content and shows it at once.</summary>
    /// <param name="type">The predefined cursor kind.</param>
    internal void SetCursor(CursorType type)
    {
        _cursor = type;
        ApplyCursor();
    }

    /// <summary>Shows the chosen cursor, which AppKit resets whenever the pointer moves over a view without cursor rectangles.</summary>
    private void ApplyCursor()
    {
        var cursor = MacCursors.CursorOf(_cursor);
        if (cursor is null)
        {
            if (!_pointerHidden)
            {
                NSCursor.Hide();
                _pointerHidden = true;
            }

            return;
        }

        ReleasePointer();
        cursor.Set();
    }

    /// <summary>Shows the pointer again when this window hid it.</summary>
    private void ReleasePointer()
    {
        if (!_pointerHidden)
        {
            return;
        }

        NSCursor.Unhide();
        _pointerHidden = false;
    }
}
