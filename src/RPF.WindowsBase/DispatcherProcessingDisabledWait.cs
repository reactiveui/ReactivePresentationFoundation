// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace System.Windows.Threading;

/// <summary>Waits for operating system handles without the message pumping of the default runtime wait.</summary>
internal static partial class DispatcherProcessingDisabledWait
{
    /// <summary>Waits for the handles directly through the operating system, which never dispatches window messages.</summary>
    /// <param name="waitHandles">The operating system handles to wait for.</param>
    /// <param name="waitAll">Whether all handles must be signaled.</param>
    /// <param name="millisecondsTimeout">The timeout in milliseconds, or -1 to wait indefinitely.</param>
    /// <returns>The satisfied handle index, or the wait timeout result.</returns>
    [SupportedOSPlatform("windows")]
    internal static int WaitForMultipleObjects(IntPtr[] waitHandles, bool waitAll, int millisecondsTimeout)
        => WaitForMultipleObjectsEx(waitHandles.Length, waitHandles, waitAll ? 1 : 0, millisecondsTimeout, 0);

    /// <summary>Waits for one or all of the specified objects to be signaled.</summary>
    /// <param name="count">The number of handles.</param>
    /// <param name="handles">The handles.</param>
    /// <param name="waitAll">Nonzero to wait for every handle.</param>
    /// <param name="milliseconds">The timeout in milliseconds.</param>
    /// <param name="alertable">Nonzero to return when an I/O completion routine or APC is queued.</param>
    /// <returns>The wait result.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "WaitForMultipleObjectsEx")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [SupportedOSPlatform("windows")]
    private static partial int WaitForMultipleObjectsEx(int count, [In] IntPtr[] handles, int waitAll, int milliseconds, int alertable);
}
