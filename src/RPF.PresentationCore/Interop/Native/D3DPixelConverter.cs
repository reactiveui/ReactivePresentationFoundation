// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows;

namespace RPF.Presentation.Native;

/// <summary>Converts the pixels of the surface formats that a Direct3D image accepts to 32 bit BGRA.</summary>
internal static class D3DPixelConverter
{
    /// <summary>The D3DFMT_A8R8G8B8 format.</summary>
    internal const uint A8R8G8B8 = 21;

    /// <summary>The D3DFMT_X8R8G8B8 format.</summary>
    internal const uint X8R8G8B8 = 22;

    /// <summary>The D3DFMT_A2R10G10B10 format.</summary>
    internal const uint A2R10G10B10 = 35;

    /// <summary>The bytes in one pixel of every supported format.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>The mask of a ten bit channel.</summary>
    private const uint TenBitMask = 0x3FF;

    /// <summary>The shift that reduces a ten bit channel to eight bits.</summary>
    private const int TenToEight = 2;

    /// <summary>The shift of the green channel in a ten bit pixel.</summary>
    private const int GreenShift = 10;

    /// <summary>The shift of the red channel in a ten bit pixel.</summary>
    private const int RedShift = 20;

    /// <summary>The shift of the two bit alpha in a ten bit pixel.</summary>
    private const int AlphaShift = 30;

    /// <summary>The factor that widens two bits of alpha to eight.</summary>
    private const int AlphaWiden = 85;

    /// <summary>The offset of the red byte in a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha byte in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>Gets whether a surface format is supported.</summary>
    /// <param name="format">The D3DFORMAT value.</param>
    /// <returns>Whether pixels of the format can be converted.</returns>
    internal static bool IsSupported(uint format) => format is A8R8G8B8 or X8R8G8B8 or A2R10G10B10;

    /// <summary>Gets whether a surface format carries alpha.</summary>
    /// <param name="format">The D3DFORMAT value.</param>
    /// <returns>Whether the format has an alpha channel.</returns>
    internal static bool HasAlpha(uint format) => format is A8R8G8B8 or A2R10G10B10;

    /// <summary>Converts a rectangle of rows to BGRA at its place in a buffer that holds the whole image.</summary>
    /// <param name="format">The D3DFORMAT value of the source.</param>
    /// <param name="source">The first pixel of the rectangle in the source, rows <paramref name="pitch"/> bytes apart.</param>
    /// <param name="pitch">The distance in bytes between the rows of the source.</param>
    /// <param name="rect">The rectangle in pixels.</param>
    /// <param name="destination">The buffer of the whole image.</param>
    /// <param name="imageWidth">The width of the whole image in pixels.</param>
    internal static void CopyRows(uint format, ReadOnlySpan<byte> source, int pitch, Int32Rect rect, byte[] destination, int imageWidth)
    {
        var rowBytes = rect.Width * BytesPerPixel;
        for (var row = 0; row < rect.Height; row++)
        {
            var from = source.Slice(row * pitch, rowBytes);
            var to = destination.AsSpan((((rect.Y + row) * imageWidth) + rect.X) * BytesPerPixel, rowBytes);
            if (format == A2R10G10B10)
            {
                ConvertTenBit(from, to);
            }
            else
            {
                from.CopyTo(to);
            }
        }
    }

    /// <summary>Reduces a row of ten bit pixels to eight bits.</summary>
    /// <param name="from">The ten bit pixels.</param>
    /// <param name="to">Receives the eight bit pixels.</param>
    private static void ConvertTenBit(ReadOnlySpan<byte> from, Span<byte> to)
    {
        for (var offset = 0; offset < from.Length; offset += BytesPerPixel)
        {
            var value = BinaryPrimitives.ReadUInt32LittleEndian(from[offset..]);
            to[offset] = (byte)((value & TenBitMask) >> TenToEight);
            to[offset + 1] = (byte)(((value >> GreenShift) & TenBitMask) >> TenToEight);
            to[offset + RedOffset] = (byte)(((value >> RedShift) & TenBitMask) >> TenToEight);
            to[offset + AlphaOffset] = (byte)((value >> AlphaShift) * AlphaWiden);
        }
    }
}
