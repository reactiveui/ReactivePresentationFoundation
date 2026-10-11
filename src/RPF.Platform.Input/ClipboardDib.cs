// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Platform.Input;

/// <summary>Converts the clipboard device independent bitmaps (Windows <c>CF_DIB</c> and <c>CF_DIBV5</c>) to bitmap files that an image decoder reads.</summary>
internal static class ClipboardDib
{
    /// <summary>The size of a BITMAPFILEHEADER.</summary>
    internal const int FileHeaderSize = 14;

    /// <summary>The size of a BITMAPINFOHEADER.</summary>
    internal const int InfoHeaderSize = 40;

    /// <summary>The compression value of an uncompressed bitmap.</summary>
    private const uint Rgb = 0;

    /// <summary>The compression value of a bitmap whose channel masks follow the header.</summary>
    private const uint BitFields = 3;

    /// <summary>The compression value of a bitmap whose channel masks and alpha mask follow the header.</summary>
    private const uint AlphaBitFields = 6;

    /// <summary>The "BM" signature as a little-endian word.</summary>
    private const ushort Signature = 0x4D42;

    /// <summary>The bytes of one color table entry.</summary>
    private const int ColorTableEntrySize = 4;

    /// <summary>The bytes of the three channel masks.</summary>
    private const int MaskBytes = 12;

    /// <summary>The bytes of the four channel masks.</summary>
    private const int AlphaMaskBytes = 16;

    /// <summary>The offset of the bit count in the info header.</summary>
    private const int BitCountOffset = 14;

    /// <summary>The offset of the compression in the info header.</summary>
    private const int CompressionOffset = 16;

    /// <summary>The offset of the color count in the info header.</summary>
    private const int ColorsUsedOffset = 32;

    /// <summary>The most bits per pixel of a bitmap with a color table.</summary>
    private const int MaximumIndexedBitCount = 8;

    /// <summary>Wraps a device independent bitmap in a bitmap file header.</summary>
    /// <param name="dib">The clipboard bytes: an info header, optional masks and color table, and the pixels.</param>
    /// <returns>The bitmap file, or null when the header is not a bitmap header or the data is truncated.</returns>
    internal static byte[]? ToBitmapFile(ReadOnlySpan<byte> dib)
    {
        if (dib.Length < InfoHeaderSize)
        {
            return null;
        }

        var headerSize = (int)BinaryPrimitives.ReadUInt32LittleEndian(dib);
        if (headerSize < InfoHeaderSize || headerSize > dib.Length)
        {
            return null;
        }

        var pixels = FileHeaderSize + PixelOffset(dib, headerSize);
        if (pixels > FileHeaderSize + dib.Length)
        {
            return null;
        }

        var file = new byte[FileHeaderSize + dib.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(file, Signature);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(sizeof(ushort)), (uint)file.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(FileHeaderSize - sizeof(uint)), (uint)pixels);
        dib.CopyTo(file.AsSpan(FileHeaderSize));
        return file;
    }

    /// <summary>Gets the offset of the pixels from the start of the device independent bitmap.</summary>
    /// <param name="dib">The bitmap.</param>
    /// <param name="headerSize">The size of its header.</param>
    /// <returns>The offset, counting the masks and the color table.</returns>
    internal static int PixelOffset(ReadOnlySpan<byte> dib, int headerSize)
    {
        var bitCount = BinaryPrimitives.ReadUInt16LittleEndian(dib[BitCountOffset..]);
        var compression = BinaryPrimitives.ReadUInt32LittleEndian(dib[CompressionOffset..]);
        var colorsUsed = (int)BinaryPrimitives.ReadUInt32LittleEndian(dib[ColorsUsedOffset..]);
        return headerSize + MaskSize(headerSize, compression) + ColorTableSize(bitCount, compression, colorsUsed);
    }

    /// <summary>Gets the size of the channel masks that follow a plain info header.</summary>
    /// <param name="headerSize">The header size.</param>
    /// <param name="compression">The compression.</param>
    /// <returns>The bytes of the masks.</returns>
    private static int MaskSize(int headerSize, uint compression) => (headerSize == InfoHeaderSize, compression) switch
    {
        (true, BitFields) => MaskBytes,
        (true, AlphaBitFields) => AlphaMaskBytes,
        _ => 0,
    };

    /// <summary>Gets the size of the color table.</summary>
    /// <param name="bitCount">The bits per pixel.</param>
    /// <param name="compression">The compression.</param>
    /// <param name="colorsUsed">The number of entries the header states, or zero.</param>
    /// <returns>The bytes of the table.</returns>
    private static int ColorTableSize(int bitCount, uint compression, int colorsUsed)
    {
        var entries = colorsUsed;
        if (entries == 0 && bitCount <= MaximumIndexedBitCount && compression is Rgb or BitFields or AlphaBitFields)
        {
            entries = 1 << bitCount;
        }

        return entries * ColorTableEntrySize;
    }
}
