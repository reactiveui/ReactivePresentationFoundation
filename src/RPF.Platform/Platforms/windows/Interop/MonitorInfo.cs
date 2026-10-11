// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>MONITORINFO</c>.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct MonitorInfo
{
    /// <summary>Gets or sets the structure size in bytes, which the caller must set.</summary>
    internal uint Size { get; set; }

    /// <summary>Gets or sets the full monitor rectangle.</summary>
    internal NativeRect Monitor { get; set; }

    /// <summary>Gets or sets the work area, which excludes the taskbar.</summary>
    internal NativeRect Work { get; set; }

    /// <summary>Gets or sets the monitor flags.</summary>
    internal uint Flags { get; set; }
}
