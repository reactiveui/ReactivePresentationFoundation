// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>POINT</c>: two 32-bit coordinates.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativePoint
{
    /// <summary>Gets or sets the horizontal coordinate.</summary>
    internal int X { get; set; }

    /// <summary>Gets or sets the vertical coordinate.</summary>
    internal int Y { get; set; }
}
