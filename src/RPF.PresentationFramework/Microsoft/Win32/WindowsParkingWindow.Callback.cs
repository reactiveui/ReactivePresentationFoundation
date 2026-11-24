// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Owns a hidden top-level HWND without consuming other windows' messages.</summary>
internal sealed partial class WindowsParkingWindow
{
    /// <summary>Dispatches a native subclass callback without allowing managed exceptions to escape.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="message">The message identifier.</param>
    /// <param name="wordParameter">The first message argument.</param>
    /// <param name="longParameter">The second message argument.</param>
    /// <param name="subclassId">The subclass identifier.</param>
    /// <param name="reference">The managed root.</param>
    /// <returns>The native message result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint WindowProcedure(nint window, uint message, nuint wordParameter, nint longParameter, nuint subclassId, nuint reference)
    {
        WindowsParkingWindow? owner = null;
        try
        {
            owner = (WindowsParkingWindow?)GCHandle.FromIntPtr((nint)reference).Target;
            return owner is null
                ? NativeMethods.DefSubclassProc(window, message, wordParameter, longParameter)
                : owner.ProcessMessage(window, message, wordParameter, longParameter);
        }
        catch (Exception error)
        {
            if (owner is not null)
            {
                owner._failure ??= ExceptionDispatchInfo.Capture(error);
            }

            return message == 0x11 || owner?._nativeDestroyed == true
                ? 0
                : NativeMethods.DefSubclassProc(window, message, wordParameter, longParameter);
        }
    }
}
