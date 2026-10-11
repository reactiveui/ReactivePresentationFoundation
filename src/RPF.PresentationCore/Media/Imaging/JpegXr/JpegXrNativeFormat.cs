// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (jxrgluelib/JXRGlue.c, pixelInfo),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Describes the pixel format a JPEG XR container stores, as the reference decoder writes it.</summary>
/// <param name="FormatIndex">The last byte of the pixel format GUID.</param>
/// <param name="ColorFormat">The color format of the output samples.</param>
/// <param name="BitDepth">The sample format.</param>
/// <param name="BitsPerPixel">The number of bits of one pixel.</param>
/// <param name="Bgr">Whether 8-bit color samples are in blue, green, red order.</param>
/// <param name="HasAlpha">Whether the pixel has an alpha sample.</param>
/// <param name="Premultiplied">Whether the color samples are premultiplied by alpha.</param>
internal readonly record struct JpegXrNativeFormat(
    int FormatIndex,
    JpegXrColorFormat ColorFormat,
    JpegXrBitDepth BitDepth,
    int BitsPerPixel,
    bool Bgr,
    bool HasAlpha,
    bool Premultiplied)
{
    /// <summary>The number of bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>Gets the number of bytes of one sample element.</summary>
    internal int ElementSize => BitDepth switch
    {
        JpegXrBitDepth.Bits16 or JpegXrBitDepth.Bits16Signed or JpegXrBitDepth.Bits16Float
            or JpegXrBitDepth.Bits5 or JpegXrBitDepth.Bits565 => sizeof(short),
        JpegXrBitDepth.Bits32 or JpegXrBitDepth.Bits32Signed or JpegXrBitDepth.Bits32Float
            or JpegXrBitDepth.Bits10 => sizeof(int),
        _ => 1,
    };

    /// <summary>Gets the number of bytes of one pixel; zero for the bilevel format.</summary>
    internal int PixelSize => BitsPerPixel / ByteBits;

    /// <summary>Returns the number of bytes of one tightly packed row.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <returns>The number of bytes.</returns>
    internal int RowSize(int width) => (int)((((long)width * BitsPerPixel) + ByteBits - 1) / ByteBits);
}
