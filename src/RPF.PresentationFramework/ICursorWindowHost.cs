// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation;

/// <summary>Allows a presentation host to show the mouse cursor over its native window. This interface is an RPF addition to WPF.</summary>
public interface ICursorWindowHost
{
    /// <summary>Shows a cursor while the pointer is over the window.</summary>
    /// <param name="type">The predefined cursor kind, or <see cref="CursorType.None"/> for the hidden cursor or for a cursor loaded from data.</param>
    /// <param name="customCursor">The bytes of a cursor file for a cursor loaded from data, or an empty array for a predefined cursor.</param>
    /// <returns>Whether the native window applied the cursor.</returns>
    bool SetCursor(CursorType type, byte[]? customCursor);
}
