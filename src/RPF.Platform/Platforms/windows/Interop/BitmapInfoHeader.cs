// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>BITMAPINFOHEADER</c>; a 32-bit uncompressed bitmap needs no colour table after it.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct BitmapInfoHeader
{
    /// <summary>Gets or sets the header size in bytes.</summary>
    internal uint Size { get; set; }

    /// <summary>Gets or sets the width in pixels.</summary>
    internal int Width { get; set; }

    /// <summary>Gets or sets the height; negative for a top-down bitmap.</summary>
    internal int Height { get; set; }

    /// <summary>Gets or sets the plane count, which must be one.</summary>
    internal ushort Planes { get; set; }

    /// <summary>Gets or sets the bits per pixel.</summary>
    internal ushort BitCount { get; set; }

    /// <summary>Gets or sets the compression; zero is BI_RGB.</summary>
    internal uint Compression { get; set; }

    /// <summary>Gets or sets the image size in bytes, which may be zero for BI_RGB.</summary>
    internal uint SizeImage { get; set; }

    /// <summary>Gets or sets the horizontal resolution in pixels per metre.</summary>
    internal int XPelsPerMeter { get; set; }

    /// <summary>Gets or sets the vertical resolution in pixels per metre.</summary>
    internal int YPelsPerMeter { get; set; }

    /// <summary>Gets or sets the number of palette colours used.</summary>
    internal uint ColorsUsed { get; set; }

    /// <summary>Gets or sets the number of important palette colours.</summary>
    internal uint ColorsImportant { get; set; }
}
