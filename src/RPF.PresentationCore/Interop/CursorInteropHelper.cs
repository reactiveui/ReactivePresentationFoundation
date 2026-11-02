// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace System.Windows.Interop;

/// <summary>Creates cursors from native cursor handles.</summary>
public static class CursorInteropHelper
{
    /// <summary>Creates a cursor from a native cursor handle. Native cursor handles are not supported on this platform, so this always throws.</summary>
    /// <param name="cursorHandle">The native cursor handle.</param>
    /// <returns>Never returns a cursor.</returns>
    /// <exception cref="PlatformNotSupportedException">Always thrown.</exception>
    public static Cursor Create(SafeHandle cursorHandle)
    {
        ArgumentNullException.ThrowIfNull(cursorHandle);
        throw new PlatformNotSupportedException("Native cursor handles are not supported on this platform.");
    }
}
