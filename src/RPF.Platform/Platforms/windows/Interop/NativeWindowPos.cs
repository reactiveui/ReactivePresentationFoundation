// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>WINDOWPOS</c> that <c>WM_WINDOWPOSCHANGED</c> carries.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeWindowPos
{
    /// <summary>Gets or sets the window.</summary>
    internal nint Window { get; set; }

    /// <summary>Gets or sets the window that this one is placed after.</summary>
    internal nint InsertAfter { get; set; }

    /// <summary>Gets or sets the left edge in screen pixels.</summary>
    internal int X { get; set; }

    /// <summary>Gets or sets the top edge in screen pixels.</summary>
    internal int Y { get; set; }

    /// <summary>Gets or sets the width in pixels.</summary>
    internal int Width { get; set; }

    /// <summary>Gets or sets the height in pixels.</summary>
    internal int Height { get; set; }

    /// <summary>Gets or sets the <c>SWP_*</c> flags.</summary>
    internal uint Flags { get; set; }
}
