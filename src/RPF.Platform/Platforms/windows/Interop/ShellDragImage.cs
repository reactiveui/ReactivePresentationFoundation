// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the shell's <c>SHDRAGIMAGE</c>: the size and offset of the drag image, its bitmap and the colour key.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct ShellDragImage
{
    /// <summary>Gets or sets the width of the image in pixels.</summary>
    internal int Width { get; set; }

    /// <summary>Gets or sets the height of the image in pixels.</summary>
    internal int Height { get; set; }

    /// <summary>Gets or sets the horizontal offset from the upper left of the image to the pointer.</summary>
    internal int OffsetX { get; set; }

    /// <summary>Gets or sets the vertical offset from the upper left of the image to the pointer.</summary>
    internal int OffsetY { get; set; }

    /// <summary>Gets or sets the <c>HBITMAP</c> of the image, a 32-bit bitmap with premultiplied alpha.</summary>
    internal nint Bitmap { get; set; }

    /// <summary>Gets or sets the <c>COLORREF</c> that is transparent when the bitmap has no alpha.</summary>
    internal uint ColorKey { get; set; }
}
