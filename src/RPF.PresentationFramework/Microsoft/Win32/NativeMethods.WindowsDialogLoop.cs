// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares Windows modal-loop timer entry points.</summary>
internal static unsafe partial class NativeMethods
{
    /// <summary>Creates an apartment-thread timer with a direct Native AOT-compatible function pointer.</summary>
    /// <param name="window">The owning window, or zero for a thread timer.</param>
    /// <param name="identifier">The requested timer identifier.</param>
    /// <param name="interval">The interval in milliseconds.</param>
    /// <param name="callback">The native timer callback.</param>
    /// <returns>The allocated identifier, or zero on failure.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", SetLastError = true)]
    internal static partial nuint SetTimer(nint window, nuint identifier, uint interval, delegate* unmanaged[Stdcall]<nint, uint, nuint, uint, void> callback);

    /// <summary>Stops delivery for a timer allocated by this scope.</summary>
    /// <param name="window">The owning window, or zero for a thread timer.</param>
    /// <param name="identifier">The allocated timer identifier.</param>
    /// <returns>Whether the timer was removed.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", SetLastError = true)]
    internal static partial int KillTimer(nint window, nuint identifier);
}
