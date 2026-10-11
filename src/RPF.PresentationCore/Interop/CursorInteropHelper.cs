// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Input;
using RPF.Presentation.Native;

namespace System.Windows.Interop;

/// <summary>Creates cursors from native cursor handles.</summary>
/// <remarks>
/// On Windows the handle is an HCURSOR and on macOS an NSCursor pointer, which the platform registers a reader for through <see cref="RPF.Presentation.NativeCursorHandles"/>.
/// Wayland and X11 have no cursor handles, so there this throws <see cref="PlatformNotSupportedException"/>.
/// </remarks>
public static class CursorInteropHelper
{
    /// <summary>Creates a cursor from a native cursor handle. The cursor keeps the handle alive until the cursor is collected.</summary>
    /// <param name="cursorHandle">The native cursor handle. An invalid handle gives a cursor that hides the pointer.</param>
    /// <returns>The cursor.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="cursorHandle"/> is null.</exception>
    /// <exception cref="PlatformNotSupportedException">The platform has no native cursor handles.</exception>
    public static Cursor Create(SafeHandle cursorHandle)
    {
        ArgumentNullException.ThrowIfNull(cursorHandle);
        if (cursorHandle.IsInvalid)
        {
            return Cursors.None;
        }

        if (!InteropImageReader.TryReadCursor(InteropNative.Current, cursorHandle, out var image))
        {
            throw new ArgumentException("The handle is not a cursor that can be read.", nameof(cursorHandle));
        }

        var data = CursorFileEncoder.Encode(image.Width, image.Height, image.Bgra, image.HotspotX, image.HotspotY);
        return Cursor.CreateFromHandle(data, cursorHandle);
    }
}
