// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Reads what the operating system knows about the pointer that a pointer message reports.</summary>
internal interface IPointerInfoReader
{
    /// <summary>Reads the kind of a pointer.</summary>
    /// <param name="pointerId">The identifier of the pointer.</param>
    /// <param name="pointerType">The PT_ value.</param>
    /// <returns>Whether the operating system knows the pointer.</returns>
    bool TryReadType(uint pointerId, out uint pointerType);

    /// <summary>Reads the state of a pen pointer.</summary>
    /// <param name="pointerId">The identifier of the pointer.</param>
    /// <param name="info">The state.</param>
    /// <returns>Whether the state could be read.</returns>
    bool TryReadPen(uint pointerId, out NativePointerPenInfo info);

    /// <summary>Reads the state of a touch pointer.</summary>
    /// <param name="pointerId">The identifier of the pointer.</param>
    /// <param name="info">The state.</param>
    /// <returns>Whether the state could be read.</returns>
    bool TryReadTouch(uint pointerId, out NativePointerTouchInfo info);

    /// <summary>Converts a point from screen pixels to the pixels of the client area of the window.</summary>
    /// <param name="screen">The point in screen pixels.</param>
    /// <param name="x">The horizontal client coordinate.</param>
    /// <param name="y">The vertical client coordinate.</param>
    /// <returns>Whether the conversion succeeded.</returns>
    bool TryScreenToClient(NativePoint screen, out int x, out int y);
}
