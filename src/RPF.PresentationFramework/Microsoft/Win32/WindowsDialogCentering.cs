// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Microsoft.Win32;

/// <summary>Centers a legacy common dialog on its owner's monitor work area.</summary>
[SupportedOSPlatform("windows")]
internal static partial class WindowsDialogCentering
{
    /// <summary>Centers a native dialog without changing its size, z-order or activation.</summary>
    /// <param name="dialog">The native dialog window.</param>
    /// <param name="owner">The owner window used to select a monitor.</param>
    internal static void Center(nint dialog, nint owner)
    {
        const uint nearestMonitor = 2;
        const uint noSize = 0x0001;
        const uint noZOrder = 0x0004;
        const uint noActivate = 0x0010;
        const double half = 2;
        var monitor = NativeMethods.MonitorFromWindow(owner, nearestMonitor);
        if (monitor == 0)
        {
            return;
        }

        var info = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
        _ = NativeMethods.GetMonitorInfo(monitor, ref info);
        _ = NativeMethods.GetWindowRect(dialog, out var rect);
        var left = info.Work.Left + (((double)info.Work.Right - info.Work.Left - (rect.Right - rect.Left)) / half);
        var top = info.Work.Top + (((double)info.Work.Bottom - info.Work.Top - (rect.Bottom - rect.Top)) / half);
        _ = NativeMethods.SetWindowPos(dialog, 0, (int)Math.Round(left), (int)Math.Round(top), 0, 0, noSize | noZOrder | noActivate);
    }

    /// <summary>A native rectangle in device coordinates.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        /// <summary>Gets or sets the left edge.</summary>
        internal int Left { get; set; }

        /// <summary>Gets or sets the top edge.</summary>
        internal int Top { get; set; }

        /// <summary>Gets or sets the right edge.</summary>
        internal int Right { get; set; }

        /// <summary>Gets or sets the bottom edge.</summary>
        internal int Bottom { get; set; }
    }

    /// <summary>The monitor bounds and work area.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        /// <summary>Gets or sets the native structure size.</summary>
        internal uint Size { get; set; }

        /// <summary>Gets or sets the monitor bounds.</summary>
        internal NativeRect Monitor { get; set; }

        /// <summary>Gets or sets the monitor work area.</summary>
        internal NativeRect Work { get; set; }

        /// <summary>Gets or sets the native flags.</summary>
        internal uint Flags { get; set; }
    }

    /// <summary>Native monitor and positioning operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Finds the monitor nearest a window.</summary>
        /// <param name="window">The owner window.</param>
        /// <param name="flags">The monitor fallback policy.</param>
        /// <returns>The native monitor handle.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial nint MonitorFromWindow(nint window, uint flags);

        /// <summary>Reads monitor geometry.</summary>
        /// <param name="monitor">The monitor handle.</param>
        /// <param name="info">The native monitor information.</param>
        /// <returns>Nonzero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
        internal static partial int GetMonitorInfo(nint monitor, ref MonitorInfo info);

        /// <summary>Reads a window's screen rectangle.</summary>
        /// <param name="window">The window handle.</param>
        /// <param name="rect">The screen rectangle.</param>
        /// <returns>Nonzero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial int GetWindowRect(nint window, out NativeRect rect);

        /// <summary>Moves a window.</summary>
        /// <param name="window">The window handle.</param>
        /// <param name="insertAfter">The z-order window.</param>
        /// <param name="x">The horizontal position.</param>
        /// <param name="y">The vertical position.</param>
        /// <param name="width">The ignored width.</param>
        /// <param name="height">The ignored height.</param>
        /// <param name="flags">The positioning flags.</param>
        /// <returns>Nonzero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial int SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);
    }
}
