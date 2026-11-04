// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace System.Windows;

/// <summary>Manages the hidden Windows owner available during a blocking application run.</summary>
public partial class Application
{
    /// <summary>The hidden native window, owned by the application dispatcher thread.</summary>
    private nint _parkingWindow;

    /// <summary>Gets the borrowed parking HWND, including from a dialog on another thread.</summary>
    internal nint ParkingWindow => Volatile.Read(ref _parkingWindow);

    /// <summary>Creates the hidden owner before the application dispatcher begins running.</summary>
    private void CreateParkingWindow()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var handle = Microsoft.Win32.NativeMethods.CreateDialogOwner();
        if (handle == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        Volatile.Write(ref _parkingWindow, handle);
    }

    /// <summary>Destroys the owner after application exit handlers have completed.</summary>
    private void DestroyParkingWindow()
    {
        var handle = Interlocked.Exchange(ref _parkingWindow, 0);
        if (handle == 0)
        {
            return;
        }

        _ = Microsoft.Win32.NativeMethods.DestroyDialogOwner(handle);
    }
}
