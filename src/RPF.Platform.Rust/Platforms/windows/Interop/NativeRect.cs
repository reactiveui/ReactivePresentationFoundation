// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>RECT</c>: left, top, right and bottom edges as 32-bit integers.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeRect
{
    /// <summary>Gets or sets the left edge.</summary>
    internal int Left { get; set; }

    /// <summary>Gets or sets the top edge.</summary>
    internal int Top { get; set; }

    /// <summary>Gets or sets the right edge, exclusive.</summary>
    internal int Right { get; set; }

    /// <summary>Gets or sets the bottom edge, exclusive.</summary>
    internal int Bottom { get; set; }

    /// <summary>Gets the width.</summary>
    internal readonly int Width => Right - Left;

    /// <summary>Gets the height.</summary>
    internal readonly int Height => Bottom - Top;
}
