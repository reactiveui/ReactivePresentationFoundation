// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Reads pointer information from the operating system for one window.</summary>
/// <param name="window">The window that receives the pointer messages.</param>
internal sealed unsafe class WindowsPointerReader(nint window) : IPointerInfoReader
{
    /// <inheritdoc />
    public bool TryReadType(uint pointerId, out uint pointerType)
    {
        uint type = 0;
        var succeeded = UnsafeNativeMethods.GetPointerType(pointerId, &type) != 0;
        pointerType = type;
        return succeeded;
    }

    /// <inheritdoc />
    public bool TryReadPen(uint pointerId, out NativePointerPenInfo info)
    {
        NativePointerPenInfo value = default;
        var succeeded = UnsafeNativeMethods.GetPointerPenInfo(pointerId, &value) != 0;
        info = value;
        return succeeded;
    }

    /// <inheritdoc />
    public bool TryReadTouch(uint pointerId, out NativePointerTouchInfo info)
    {
        NativePointerTouchInfo value = default;
        var succeeded = UnsafeNativeMethods.GetPointerTouchInfo(pointerId, &value) != 0;
        info = value;
        return succeeded;
    }

    /// <inheritdoc />
    public bool TryScreenToClient(NativePoint screen, out int x, out int y)
    {
        var point = screen;
        var succeeded = UnsafeNativeMethods.ScreenToClient(window, &point) != 0;
        x = point.X;
        y = point.Y;
        return succeeded;
    }
}
