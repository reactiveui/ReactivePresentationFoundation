// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>WINDOWPLACEMENT</c> structure.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeWindowPlacement
{
    /// <summary>Gets or sets the structure size in bytes.</summary>
    internal uint Length { get; set; }

    /// <summary>Gets or sets the placement flags.</summary>
    internal uint Flags { get; set; }

    /// <summary>Gets or sets the current show state.</summary>
    internal uint ShowCommand { get; set; }

    /// <summary>Gets or sets the minimized position.</summary>
    internal NativePoint MinPosition { get; set; }

    /// <summary>Gets or sets the maximized position.</summary>
    internal NativePoint MaxPosition { get; set; }

    /// <summary>Gets or sets the restored window rectangle.</summary>
    internal NativeRect NormalPosition { get; set; }
}
