// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>BITMAP</c> that describes a GDI bitmap.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeBitmap
{
    /// <summary>Gets or sets the bitmap type, which is zero.</summary>
    internal int Type { get; set; }

    /// <summary>Gets or sets the width in pixels.</summary>
    internal int Width { get; set; }

    /// <summary>Gets or sets the height in pixels.</summary>
    internal int Height { get; set; }

    /// <summary>Gets or sets the bytes in each scan line.</summary>
    internal int WidthBytes { get; set; }

    /// <summary>Gets or sets the colour planes.</summary>
    internal ushort Planes { get; set; }

    /// <summary>Gets or sets the bits in each pixel.</summary>
    internal ushort BitsPixel { get; set; }

    /// <summary>Gets or sets the pixel data pointer, which is null for bitmaps that GDI owns.</summary>
    internal nint Bits { get; set; }
}
