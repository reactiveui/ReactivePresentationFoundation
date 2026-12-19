// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (jxrgluelib/JXRGlue.c, pixelInfo and the pixel format GUIDs of JXRGlue.h),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Finds the container pixel formats of JPEG XR files.</summary>
internal static class JpegXrPixelFormats
{
    /// <summary>The flag of a format whose 8-bit color samples are in blue, green, red order.</summary>
    private const int BgrFlag = 1;

    /// <summary>The flag of a format with an alpha sample.</summary>
    private const int AlphaFlag = 2;

    /// <summary>The flag of a format whose color samples are premultiplied.</summary>
    private const int PremultipliedFlag = 4;

    /// <summary>The number of bytes of a row of <see cref="Table"/>.</summary>
    private const int RowLength = 5;

    /// <summary>The length of a GUID.</summary>
    private const int GuidLength = 16;

    /// <summary>The position of the column of the color format in a row of <see cref="Table"/>.</summary>
    private const int ColorColumn = 1;

    /// <summary>The position of the column of the sample format in a row of <see cref="Table"/>.</summary>
    private const int DepthColumn = 2;

    /// <summary>The position of the column of the bits per pixel in a row of <see cref="Table"/>.</summary>
    private const int BitsColumn = 3;

    /// <summary>The position of the column of the flags in a row of <see cref="Table"/>.</summary>
    private const int FlagsColumn = 4;

    /// <summary>The index given to the 32 bits per pixel RGB format, whose GUID has another base.</summary>
    private const int Rgb32Index = 0x80;

    /// <summary>The index given to the 96 bits per pixel RGB float format.</summary>
    private const int RgbFloat96Index = 0x81;

    /// <summary>The index given to the 32 bits per pixel RGBA format.</summary>
    private const int Rgba32Index = 0x82;

    /// <summary>The index given to the 32 bits per pixel premultiplied RGBA format.</summary>
    private const int Prgba32Index = 0x83;

    /// <summary>The GUID of the 32 bits per pixel RGB format.</summary>
    private static readonly Guid Rgb32 = new("d98c6b95-3efe-47d6-bb25-eb1748ab0cf1");

    /// <summary>The GUID of the 96 bits per pixel RGB float format.</summary>
    private static readonly Guid RgbFloat96 = new("e3fed78f-e8db-4acf-84c1-e97f6136b327");

    /// <summary>The GUID of the 32 bits per pixel RGBA format.</summary>
    private static readonly Guid Rgba32 = new("f5c7ad2d-6a8d-43dd-a7a8-a29935261ae9");

    /// <summary>The GUID of the 32 bits per pixel premultiplied RGBA format.</summary>
    private static readonly Guid Prgba32 = new("3cc4a650-a527-4d37-a916-3142c7ebedba");

    /// <summary>The first fifteen bytes of the GUIDs of the WIC pixel formats, as a file stores them.</summary>
    private static readonly byte[] FormatBase = [0x24, 0xC3, 0xDD, 0x6F, 0x03, 0x4E, 0xFE, 0x4B, 0xB1, 0x85, 0x3D, 0x77, 0x76, 0x8D, 0xC9];

    /// <summary>The formats the reference decoder writes: index, color format, sample format, bits per pixel and flags.</summary>
    private static readonly byte[] Table =
    [
        0x05, 0, 0, 1, 0,
        0x08, 0, 1, 8, 0,
        0x0B, 0, 2, 16, 0,
        0x13, 0, 3, 16, 0,
        0x3E, 0, 4, 16, 0,
        0x3F, 0, 6, 32, 0,
        0x11, 0, 7, 32, 0,
        0x0D, 7, 1, 24, 0,
        0x0C, 7, 1, 24, 1,
        0x0E, 7, 1, 32, 1,
        0x15, 7, 2, 48, 0,
        0x12, 7, 3, 48, 0,
        0x3B, 7, 4, 48, 0,
        0x40, 7, 3, 64, 0,
        0x42, 7, 4, 64, 0,
        0x18, 7, 6, 96, 0,
        0x41, 7, 6, 128, 0,
        0x1B, 7, 7, 128, 0,
        0x0F, 7, 1, 32, 3,
        0x16, 7, 2, 64, 2,
        0x1D, 7, 3, 64, 2,
        0x3A, 7, 4, 64, 2,
        0x1E, 7, 6, 128, 2,
        0x19, 7, 7, 128, 2,
        0x10, 7, 1, 32, 7,
        0x17, 7, 2, 64, 6,
        0x1A, 7, 7, 128, 6,
        0x09, 7, 8, 16, 0,
        0x0A, 7, 10, 16, 0,
        0x14, 7, 9, 32, 0,
        0x1C, 4, 1, 32, 0,
        0x2C, 4, 1, 40, 2,
        0x1F, 4, 2, 64, 0,
        0x2D, 4, 2, 80, 2,
        0x3D, 8, 1, 32, 0,
        0x80, 7, 1, 32, 0,
        0x81, 7, 7, 96, 0,
        0x82, 7, 1, 32, 2,
        0x83, 7, 1, 32, 6,
    ];

    /// <summary>Writes the stored GUID of a WIC pixel format.</summary>
    /// <param name="index">The last byte of the GUID.</param>
    /// <param name="destination">The sixteen bytes of the GUID as a file stores them.</param>
    internal static void WriteGuid(int index, Span<byte> destination)
    {
        FormatBase.CopyTo(destination);
        destination[GuidLength - 1] = (byte)index;
    }

    /// <summary>Returns the format of a WIC pixel format index.</summary>
    /// <param name="index">The last byte of the GUID.</param>
    /// <returns>The format.</returns>
    internal static JpegXrNativeFormat Get(int index)
    {
        Span<byte> stored = stackalloc byte[GuidLength];
        WriteGuid(index, stored);
        return Find(stored);
    }

    /// <summary>Finds the format of a pixel format GUID as a file stores it.</summary>
    /// <param name="stored">The sixteen bytes of the GUID.</param>
    /// <returns>The format.</returns>
    /// <exception cref="NotSupportedException">The format is a JPEG XR format this decoder does not write, such as an n-channel or YCbCr format.</exception>
    /// <exception cref="FileFormatException">The GUID is not a pixel format.</exception>
    internal static JpegXrNativeFormat Find(ReadOnlySpan<byte> stored)
    {
        var index = Index(stored);
        ReadOnlySpan<byte> table = Table;
        for (var row = 0; row < table.Length; row += RowLength)
        {
            if (table[row] != index)
            {
                continue;
            }

            var flags = table[row + FlagsColumn];
            return new(
                index,
                (JpegXrColorFormat)table[row + ColorColumn],
                (JpegXrBitDepth)table[row + DepthColumn],
                table[row + BitsColumn],
                (flags & BgrFlag) != 0,
                (flags & AlphaFlag) != 0,
                (flags & PremultipliedFlag) != 0);
        }

        throw new NotSupportedException("The pixel format of the JPEG XR image is not supported.");
    }

    /// <summary>Returns the index of a pixel format GUID.</summary>
    /// <param name="stored">The sixteen bytes of the GUID.</param>
    /// <returns>The last byte of a WIC pixel format GUID, or the index given to a GUID with another base.</returns>
    private static int Index(ReadOnlySpan<byte> stored)
    {
        if (stored.Length < GuidLength)
        {
            throw JpegXrImageHeader.Invalid();
        }

        if (stored[..(GuidLength - 1)].SequenceEqual(FormatBase))
        {
            return stored[GuidLength - 1];
        }

        var guid = new Guid(stored[..GuidLength]);
        if (guid == Rgb32)
        {
            return Rgb32Index;
        }

        if (guid == RgbFloat96)
        {
            return RgbFloat96Index;
        }

        if (guid == Rgba32)
        {
            return Rgba32Index;
        }

        return guid == Prgba32 ? Prgba32Index : throw JpegXrImageHeader.Invalid();
    }
}
