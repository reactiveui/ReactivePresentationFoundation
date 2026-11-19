// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Connects the mouse cursor of the framework to the native window.</summary>
public sealed partial class PlatformWpfWindow : ICursorWindowHost
{
    /// <summary>Records that a pointer packet is being routed, so the cursor is sent once the deepest element under the pointer answered.</summary>
    private bool _deferCursor;

    /// <summary>Stores the cursor kind last sent to the native window.</summary>
    private CursorType _appliedCursorType = CursorType.Arrow;

    /// <summary>Stores the custom cursor bytes last sent to the native window.</summary>
    private byte[] _appliedCursorData = [];

    /// <inheritdoc />
    bool ICursorWindowHost.SetCursor(CursorType type, byte[]? customCursor)
    {
        VerifyAccess();
        return ApplyCursor(type, customCursor is { Length: > 0 } ? customCursor : []);
    }

    /// <summary>Asks the element under the pointer or the element that captured the mouse for its cursor and shows it.</summary>
    /// <param name="position">The logical client position of the pointer.</param>
    private void UpdateCursor(Point position)
    {
        if (!CanPump || _inputSuppressed || _backend is not INativeCursorBackend)
        {
            return;
        }

        _ = WindowCursorRouter.UpdateCursor(_window, RPF.Wpf.Skia.VisualHitTester.HitTest(_window, position), position);
    }

    /// <summary>Sends a cursor to the native window when it differs from the one shown.</summary>
    /// <param name="type">The predefined cursor kind.</param>
    /// <param name="customCursor">The bytes of a cursor file, or an empty array.</param>
    /// <returns>Whether the native window shows the cursor.</returns>
    private bool ApplyCursor(CursorType type, byte[] customCursor)
    {
        if (!CanPump || _backend is not INativeCursorBackend backend)
        {
            return false;
        }

        if (_deferCursor)
        {
            return true;
        }

        if (type == _appliedCursorType && ReferenceEquals(customCursor, _appliedCursorData))
        {
            return true;
        }

        if (!backend.SetCursor(_handle, type, customCursor))
        {
            return false;
        }

        _appliedCursorType = type;
        _appliedCursorData = customCursor;
        return true;
    }
}
