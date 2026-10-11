// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Shows the mouse cursor over the client area of the window.</summary>
internal sealed partial class WindowsWindow
{
    /// <summary>The mask of the low word of a message parameter.</summary>
    private const uint WordMask = 0xFFFF;

    /// <summary>The hit test code of the client area (HTCLIENT).</summary>
    private const int HitClient = 1;

    /// <summary>The IMAGE_CURSOR image type.</summary>
    private const uint ImageCursor = 2;

    /// <summary>The LR_LOADFROMFILE load flag.</summary>
    private const uint LoadFromFile = 0x0010;

    /// <summary>The cursor shown over the client area, or zero to hide the pointer.</summary>
    private nint _cursor;

    /// <summary>Whether a cursor was requested; otherwise the class cursor applies.</summary>
    private bool _cursorRequested;

    /// <summary>The cursor loaded from a file that must be destroyed when it is replaced.</summary>
    private nint _ownedCursor;

    /// <summary>Chooses the cursor shown over the client area and shows it when the pointer is over the window.</summary>
    /// <param name="type">The predefined cursor kind.</param>
    /// <param name="customCursor">The bytes of a cursor file, or an empty array for a predefined cursor.</param>
    /// <returns>Whether the cursor could be loaded.</returns>
    internal bool SetCursor(CursorType type, byte[] customCursor)
    {
        var cursor = customCursor.Length == 0 ? LoadPredefined(type) : LoadCustom(customCursor);
        if (customCursor.Length != 0 && cursor == 0)
        {
            return false;
        }

        _cursor = cursor;
        _cursorRequested = true;
        if (!_tracking)
        {
            return true;
        }

        _ = UnsafeNativeMethods.SetCursor(_cursor);
        return true;
    }

    /// <summary>Loads a cursor of the system.</summary>
    /// <param name="type">The cursor kind.</param>
    /// <returns>The cursor, or zero for the hidden cursor.</returns>
    private static nint LoadPredefined(CursorType type)
    {
        var id = WindowsCursors.IdOf(type);
        return id == 0 ? 0 : UnsafeNativeMethods.LoadCursor(0, id);
    }

    /// <summary>Answers the request of the system for the cursor over the window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The window under the pointer.</param>
    /// <param name="longParameter">The hit test code in the low word.</param>
    /// <returns>One when the cursor was set; otherwise the default handling.</returns>
    private nint CursorRequested(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        if (!_cursorRequested || (int)((uint)longParameter & WordMask) != HitClient)
        {
            return Default(window, message, wordParameter, longParameter);
        }

        _ = UnsafeNativeMethods.SetCursor(_cursor);
        return 1;
    }

    /// <summary>Loads a cursor from the bytes of a cursor file and releases the previous custom cursor.</summary>
    /// <param name="data">The bytes of the cursor file.</param>
    /// <returns>The cursor, or zero when the data cannot be loaded.</returns>
    private nint LoadCustom(byte[] data)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.cur");
        try
        {
            File.WriteAllBytes(path, data);
            var cursor = UnsafeNativeMethods.LoadImage(0, path, ImageCursor, 0, 0, LoadFromFile);
            if (cursor == 0)
            {
                return 0;
            }

            var previous = _ownedCursor;
            _ownedCursor = cursor;
            if (previous != 0 && previous != _cursor)
            {
                _ = UnsafeNativeMethods.DestroyCursor(previous);
            }

            return cursor;
        }
        finally
        {
            File.Delete(path);
        }
    }
}
