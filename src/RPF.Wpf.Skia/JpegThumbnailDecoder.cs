// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Reads an embedded JPEG thumbnail from the EXIF IFD1 of a JPEG frame.</summary>
internal static class JpegThumbnailDecoder
{
    /// <summary>The largest supported image dimension.</summary>
    private const int MaximumDimension = 32_768;

    /// <summary>The largest supported image area.</summary>
    private const long MaximumPixels = 67_108_864;

    /// <summary>The thumbnail resolution in dots per inch.</summary>
    private const double ThumbnailDpi = 96;

    /// <summary>The size of a TIFF directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The number of bytes in the EXIF identifier.</summary>
    private const int ExifIdentifierSize = 6;

    /// <summary>The number of bytes in a TIFF header.</summary>
    private const int TiffHeaderSize = 8;

    /// <summary>The offset of an entry's type field.</summary>
    private const int EntryTypeOffset = 2;

    /// <summary>The offset of an entry's count field.</summary>
    private const int EntryCountOffset = 4;

    /// <summary>The offset of an entry's value field.</summary>
    private const int EntryValueOffset = 8;

    /// <summary>The TIFF marker identifying its format.</summary>
    private const int TiffMagic = 42;

    /// <summary>The TIFF compression value that identifies uncompressed data.</summary>
    private const int Uncompressed = 1;

    /// <summary>The number of bytes in a BGRA pixel.</summary>
    private const int BgraPixelSize = 4;

    /// <summary>The number of bytes in a BGR pixel.</summary>
    private const int BgrPixelSize = 3;

    /// <summary>The size of a two-byte encoded field.</summary>
    private const int ShortSize = 2;

    /// <summary>The size of a four-byte encoded field.</summary>
    private const int LongSize = 4;

    /// <summary>The TIFF type identifier for an unsigned short.</summary>
    private const int ShortType = 3;

    /// <summary>The TIFF type identifier for an unsigned long.</summary>
    private const int LongType = 4;

    /// <summary>The offset of the red channel within a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>Decodes the embedded thumbnail, if present and valid.</summary>
    /// <param name="bytes">The complete encoded image.</param>
    /// <param name="frameIndex">The requested frame index.</param>
    /// <returns>A frozen Bgr24 thumbnail, or null.</returns>
    internal static BitmapSource? Decode(ReadOnlySpan<byte> bytes, int frameIndex) =>
        frameIndex != 0 || !IsJpeg(bytes) ? null : FindThumbnail(bytes);

    /// <summary>Validates thumbnail metadata that WPF reads while loading a JPEG decoder.</summary>
    /// <param name="bytes">The complete encoded image.</param>
    internal static void ValidateOnLoad(ReadOnlySpan<byte> bytes)
    {
        if (!IsJpeg(bytes))
        {
            return;
        }

        int position = 2;
        while (position < bytes.Length && TryReadMarker(bytes, ref position, out byte marker) && marker is not (0xda or 0xd9))
        {
            if (IsStandaloneMarker(marker))
            {
                continue;
            }

            if (!TryReadSegment(bytes, ref position, out ReadOnlySpan<byte> payload))
            {
                return;
            }

            if (marker == 0xe1 && payload.StartsWith("Exif\0\0"u8))
            {
                ValidateExif(payload[ExifIdentifierSize..]);
            }
        }
    }

    /// <summary>Validates the thumbnail directory and its unsigned data range.</summary>
    /// <param name="tiff">The TIFF data following the EXIF identifier.</param>
    private static void ValidateExif(ReadOnlySpan<byte> tiff)
    {
        if (tiff.Length < TiffHeaderSize)
        {
            return;
        }

        bool littleEndian = tiff[0] == (byte)'I' && tiff[1] == (byte)'I';
        if (!HasValidTiffHeader(tiff, littleEndian) || !TryGetDirectory(tiff, Read32(tiff[LongSize..], littleEndian), littleEndian, out _, out int nextOffset))
        {
            return;
        }

        uint ifd1 = Read32(tiff[nextOffset..], littleEndian);
        if (ifd1 == 0 || ifd1 >= (uint)tiff.Length)
        {
            return;
        }

        if (ifd1 > (uint)(tiff.Length - ShortSize))
        {
            throw new IOException("The EXIF thumbnail directory is incomplete.");
        }

        int first = (int)ifd1 + ShortSize;
        int count = Read16(tiff[(int)ifd1..], littleEndian);
        if (((long)count * EntrySize) > tiff.Length - first)
        {
            throw new ArgumentException("The EXIF thumbnail directory is incomplete.");
        }

        ExifNestedIfdValidator.ValidateUnrelated(tiff, littleEndian, first, count);
        ValidateThumbnailRange(tiff, littleEndian, first, count);
    }

    /// <summary>Checks the TIFF byte order and signature.</summary>
    /// <param name="tiff">The TIFF header.</param>
    /// <param name="littleEndian">Whether the header is little endian.</param>
    /// <returns>Whether the header is recognized.</returns>
    private static bool HasValidTiffHeader(ReadOnlySpan<byte> tiff, bool littleEndian) =>
        (littleEndian || (tiff[0] == (byte)'M' && tiff[1] == (byte)'M')) && Read16(tiff[ShortSize..], littleEndian) == TiffMagic;

    /// <summary>Checks the thumbnail's declared range for unsigned overflow.</summary>
    /// <param name="tiff">The TIFF bytes.</param>
    /// <param name="littleEndian">Whether the TIFF data is little endian.</param>
    /// <param name="first">The first directory entry.</param>
    /// <param name="count">The number of entries.</param>
    private static void ValidateThumbnailRange(ReadOnlySpan<byte> tiff, bool littleEndian, int first, int count)
    {
        var compression = FindThumbnailField(tiff, littleEndian, first, count, 0x0103);
        if (compression.IsEmpty)
        {
            return;
        }

        var offsetField = FindThumbnailField(tiff, littleEndian, first, count, 0x0201);
        if (ShouldDeferNestedCompression(compression, offsetField, littleEndian))
        {
            return;
        }

        ValidateScalarField(tiff, compression, littleEndian, ShortType, false);
        if (offsetField.IsEmpty)
        {
            return;
        }

        ValidateScalarField(tiff, offsetField, littleEndian, LongType, true);
        var lengthField = FindThumbnailField(tiff, littleEndian, first, count, 0x0202);
        if (lengthField.IsEmpty)
        {
            return;
        }

        ValidateScalarField(tiff, lengthField, littleEndian, LongType, true);
        if (Read16(offsetField[EntryTypeOffset..], littleEndian) != LongType ||
            Read32(offsetField[EntryCountOffset..], littleEndian) != 1 || Read32(lengthField[EntryCountOffset..], littleEndian) != 1)
        {
            return;
        }

        uint offset = Read32(offsetField[EntryValueOffset..], littleEndian);
        uint length = Read16(lengthField[EntryTypeOffset..], littleEndian) == ShortType
            ? Read16(lengthField[EntryValueOffset..], littleEndian)
            : Read32(lengthField[EntryValueOffset..], littleEndian);
        if (length <= uint.MaxValue - offset)
        {
            return;
        }

        throw new OverflowException("The EXIF thumbnail data range overflows.");
    }

    /// <summary>Checks whether a nested compression field is deferred without an offset.</summary>
    /// <param name="compression">The compression field.</param>
    /// <param name="offset">The offset field.</param>
    /// <param name="littleEndian">Whether fields are little endian.</param>
    /// <returns>Whether the field should be deferred.</returns>
    private static bool ShouldDeferNestedCompression(ReadOnlySpan<byte> compression, ReadOnlySpan<byte> offset, bool littleEndian)
    {
        const ushort IfdType = 13;
        return offset.IsEmpty && Read16(compression[EntryTypeOffset..], littleEndian) == IfdType;
    }

    /// <summary>Finds a readable TIFF thumbnail field, allowing a long offset to replace a short one.</summary>
    /// <param name="tiff">The TIFF bytes.</param>
    /// <param name="littleEndian">Whether the TIFF data is little endian.</param>
    /// <param name="first">The first directory entry.</param>
    /// <param name="count">The number of entries.</param>
    /// <param name="tag">The field tag.</param>
    /// <returns>The selected entry, or an empty span.</returns>
    private static ReadOnlySpan<byte> FindThumbnailField(ReadOnlySpan<byte> tiff, bool littleEndian, int first, int count, ushort tag)
    {
        ReadOnlySpan<byte> fallback = default;
        for (int i = 0; i < count; i++)
        {
            var entry = tiff.Slice(first + (i * EntrySize), EntrySize);
            if (Read16(entry, littleEndian) != tag || !HasReadableFieldValue(tiff, entry, littleEndian))
            {
                continue;
            }

            if (tag == 0x0201 && Read16(entry[EntryTypeOffset..], littleEndian) == ShortType)
            {
                fallback = entry;
                continue;
            }

            return entry;
        }

        return fallback;
    }

    /// <summary>Checks whether a recognized TIFF value fits inside the segment.</summary>
    /// <param name="tiff">The TIFF bytes.</param>
    /// <param name="entry">The directory entry.</param>
    /// <param name="littleEndian">Whether the TIFF data is little endian.</param>
    /// <returns>Whether the field can be read.</returns>
    private static bool HasReadableFieldValue(ReadOnlySpan<byte> tiff, ReadOnlySpan<byte> entry, bool littleEndian)
    {
        ReadOnlySpan<byte> sizes = [0, 1, 1, ShortSize, LongSize, TiffHeaderSize, 1, 1, ShortSize, LongSize, TiffHeaderSize, LongSize, TiffHeaderSize];
        ushort type = Read16(entry[EntryTypeOffset..], littleEndian);
        const ushort IfdType = 13;
        if (type == IfdType)
        {
            return ExifNestedIfdValidator.IsReadable(tiff, entry, littleEndian);
        }

        if (type >= sizes.Length || sizes[type] == 0)
        {
            return false;
        }

        ulong bytes = (ulong)sizes[type] * Read32(entry[EntryCountOffset..], littleEndian);
        uint offset = Read32(entry[EntryValueOffset..], littleEndian);
        return bytes <= LongSize || (offset <= (uint)tiff.Length && bytes <= (ulong)((uint)tiff.Length - offset));
    }

    /// <summary>Validates the WPF scalar type and count for a thumbnail field.</summary>
    /// <param name="tiff">The TIFF payload.</param>
    /// <param name="entry">The TIFF directory entry.</param>
    /// <param name="littleEndian">Whether the TIFF data is little endian.</param>
    /// <param name="expectedType">The expected TIFF type.</param>
    /// <param name="allowShort">Whether a short value is also accepted.</param>
    private static void ValidateScalarField(ReadOnlySpan<byte> tiff, ReadOnlySpan<byte> entry, bool littleEndian, ushort expectedType, bool allowShort)
    {
        ushort type = Read16(entry[EntryTypeOffset..], littleEndian);
        const ushort IfdType = 13;
        if (type == IfdType)
        {
            ExifNestedIfdValidator.ValidateEntry(tiff, entry, littleEndian);
        }

        uint count = Read32(entry[EntryCountOffset..], littleEndian);
        if ((type == expectedType || (allowShort && type == ShortType)) && count <= 1)
        {
            return;
        }

        throw new FileFormatException("The EXIF thumbnail field has an invalid type or count.");
    }

    /// <summary>Scans a JPEG frame for the first EXIF thumbnail.</summary>
    /// <param name="bytes">The complete encoded image.</param>
    /// <returns>A decoded thumbnail, or null.</returns>
    private static BitmapSource? FindThumbnail(ReadOnlySpan<byte> bytes)
    {
        int position = 2;
        while (position < bytes.Length)
        {
            if (!TryReadMarker(bytes, ref position, out byte marker) || marker is 0xda or 0xd9)
            {
                return null;
            }

            if (IsStandaloneMarker(marker))
            {
                continue;
            }

            if (!TryReadSegment(bytes, ref position, out ReadOnlySpan<byte> payload))
            {
                return null;
            }

            if (marker == 0xe1 && payload.StartsWith("Exif\0\0"u8))
            {
                var thumbnail = DecodeExif(payload);
                if (thumbnail is not null)
                {
                    return thumbnail;
                }
            }
        }

        return null;
    }

    /// <summary>Decodes the thumbnail contained in an EXIF segment.</summary>
    /// <param name="payload">The EXIF segment payload.</param>
    /// <returns>The decoded thumbnail, or null.</returns>
    private static BitmapSource? DecodeExif(ReadOnlySpan<byte> payload) =>
        TryGetThumbnail(payload[ExifIdentifierSize..], out int offset, out int size)
            ? DecodePixels(payload.Slice(ExifIdentifierSize + offset, size))
            : null;

    /// <summary>Tests the JPEG start-of-image marker.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>Whether the marker is present.</returns>
    private static bool IsJpeg(ReadOnlySpan<byte> bytes) => bytes.Length >= 2 && bytes[0] == 0xff && bytes[1] == 0xd8;

    /// <summary>Tests whether a JPEG marker has no segment payload.</summary>
    /// <param name="marker">The marker byte.</param>
    /// <returns>Whether the marker is standalone.</returns>
    private static bool IsStandaloneMarker(byte marker) => marker is 0x01 or >= 0xd0 and <= 0xd8;

    /// <summary>Reads a length-prefixed JPEG segment.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <param name="position">The position of the length, advanced past the segment.</param>
    /// <param name="payload">Receives the segment payload.</param>
    /// <returns>Whether the entire segment was available.</returns>
    private static bool TryReadSegment(ReadOnlySpan<byte> bytes, ref int position, out ReadOnlySpan<byte> payload)
    {
        payload = default;
        if (position > bytes.Length - ShortSize)
        {
            return false;
        }

        int length = BinaryPrimitives.ReadUInt16BigEndian(bytes[position..]);
        if (length < ShortSize || length > bytes.Length - position)
        {
            return false;
        }

        payload = bytes.Slice(position + ShortSize, length - ShortSize);
        position += length;
        return true;
    }

    /// <summary>Reads a JPEG marker and skips its fill bytes.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <param name="position">The current position, advanced past the marker.</param>
    /// <param name="marker">Receives the marker byte.</param>
    /// <returns>Whether a complete marker was read.</returns>
    private static bool TryReadMarker(ReadOnlySpan<byte> bytes, ref int position, out byte marker)
    {
        marker = 0;
        if (bytes[position] != 0xff)
        {
            return false;
        }

        position++;
        while (position < bytes.Length && bytes[position] == 0xff)
        {
            position++;
        }

        if (position >= bytes.Length)
        {
            return false;
        }

        marker = bytes[position];
        position++;
        return true;
    }

    /// <summary>Finds the JPEG interchange data in a bounded TIFF payload.</summary>
    /// <param name="tiff">The TIFF header and data.</param>
    /// <param name="offset">Receives the image offset relative to the TIFF header.</param>
    /// <param name="size">Receives the image length.</param>
    /// <returns>Whether a valid image range was found.</returns>
    private static bool TryGetThumbnail(ReadOnlySpan<byte> tiff, out int offset, out int size)
    {
        offset = 0;
        size = 0;
        if (tiff.Length < TiffHeaderSize)
        {
            return false;
        }

        bool littleEndian = tiff[0] == (byte)'I' && tiff[1] == (byte)'I';
        if ((!littleEndian && (tiff[0] != (byte)'M' || tiff[1] != (byte)'M')) || Read16(tiff[ShortSize..], littleEndian) != TiffMagic)
        {
            return false;
        }

        uint ifd0 = Read32(tiff[LongSize..], littleEndian);
        if (!TryGetDirectory(tiff, ifd0, littleEndian, out _, out int nextOffset))
        {
            return false;
        }

        uint ifd1 = Read32(tiff[nextOffset..], littleEndian);
        if (ifd1 == 0 || !TryGetDirectory(tiff, ifd1, littleEndian, out int entries, out int end))
        {
            return false;
        }

        return TryReadThumbnailEntries(tiff, littleEndian, entries, end, out offset, out size);
    }

    /// <summary>Reads and validates thumbnail fields in the second directory.</summary>
    /// <param name="tiff">The TIFF header and data.</param>
    /// <param name="littleEndian">Whether the data is little endian.</param>
    /// <param name="entries">The first entry offset.</param>
    /// <param name="end">The end of the entries.</param>
    /// <param name="offset">Receives the image offset.</param>
    /// <param name="size">Receives the image length.</param>
    /// <returns>Whether a valid image range was found.</returns>
    private static bool TryReadThumbnailEntries(ReadOnlySpan<byte> tiff, bool littleEndian, int entries, int end, out int offset, out int size)
    {
        offset = 0;
        size = 0;
        uint compression = 0;
        uint imageOffset = 0;
        uint imageLength = 0;

        // WPF selects the first usable entry when a thumbnail tag is duplicated.
        for (int entry = end - EntrySize; entry >= entries; entry -= EntrySize)
        {
            ReadThumbnailEntry(tiff.Slice(entry, EntrySize), littleEndian, ref compression, ref imageOffset, ref imageLength);
        }

        if (compression == Uncompressed || imageOffset > (uint)tiff.Length || imageLength == 0 || imageLength > (uint)tiff.Length - imageOffset)
        {
            return false;
        }

        offset = (int)imageOffset;
        size = (int)imageLength;
        return true;
    }

    /// <summary>Reads a recognized thumbnail field from a TIFF entry.</summary>
    /// <param name="item">The directory entry.</param>
    /// <param name="littleEndian">Whether the data is little endian.</param>
    /// <param name="compression">The current compression value.</param>
    /// <param name="imageOffset">The current image offset.</param>
    /// <param name="imageLength">The current image length.</param>
    private static void ReadThumbnailEntry(ReadOnlySpan<byte> item, bool littleEndian, ref uint compression, ref uint imageOffset, ref uint imageLength)
    {
        ushort tag = Read16(item, littleEndian);
        ushort type = Read16(item[EntryTypeOffset..], littleEndian);
        if (Read32(item[EntryCountOffset..], littleEndian) != 1)
        {
            return;
        }

        if (tag == 0x0103 && type == ShortType)
        {
            compression = Read16(item[EntryValueOffset..], littleEndian);
        }
        else if (tag == 0x0201 && type == LongType)
        {
            uint value = Read32(item[EntryValueOffset..], littleEndian);
            if (value != 0)
            {
                imageOffset = value;
            }
        }
        else if (tag == 0x0202 && type == LongType)
        {
            uint value = Read32(item[EntryValueOffset..], littleEndian);
            if (value != 0)
            {
                imageLength = value;
            }
        }
    }

    /// <summary>Validates an IFD and returns its entry range and next-IFD field.</summary>
    /// <param name="tiff">The TIFF header and data.</param>
    /// <param name="offset">The directory offset relative to the TIFF header.</param>
    /// <param name="littleEndian">Whether the TIFF data is little endian.</param>
    /// <param name="entries">Receives the first entry offset.</param>
    /// <param name="nextOffset">Receives the offset of the next-directory field.</param>
    /// <returns>Whether the directory is fully contained in the payload.</returns>
    private static bool TryGetDirectory(ReadOnlySpan<byte> tiff, uint offset, bool littleEndian, out int entries, out int nextOffset)
    {
        entries = 0;
        nextOffset = 0;
        if (offset > (uint)(tiff.Length - ShortSize))
        {
            return false;
        }

        int start = (int)offset;
        int count = Read16(tiff[start..], littleEndian);
        int first = start + ShortSize;
        long end = first + ((long)count * EntrySize);
        if (end > tiff.Length - LongSize)
        {
            return false;
        }

        entries = first;
        nextOffset = (int)end;
        return true;
    }

    /// <summary>Reads a TIFF unsigned short in the declared byte order.</summary>
    /// <param name="bytes">The data to read.</param>
    /// <param name="littleEndian">Whether the data is little endian.</param>
    /// <returns>The decoded value.</returns>
    private static ushort Read16(ReadOnlySpan<byte> bytes, bool littleEndian) => littleEndian
        ? BinaryPrimitives.ReadUInt16LittleEndian(bytes)
        : BinaryPrimitives.ReadUInt16BigEndian(bytes);

    /// <summary>Reads a TIFF unsigned integer in the declared byte order.</summary>
    /// <param name="bytes">The data to read.</param>
    /// <param name="littleEndian">Whether the data is little endian.</param>
    /// <returns>The decoded value.</returns>
    private static uint Read32(ReadOnlySpan<byte> bytes, bool littleEndian) => littleEndian
        ? BinaryPrimitives.ReadUInt32LittleEndian(bytes)
        : BinaryPrimitives.ReadUInt32BigEndian(bytes);

    /// <summary>Decodes bounded JPEG data into an independent Bgr24 snapshot.</summary>
    /// <param name="jpeg">The embedded JPEG data.</param>
    /// <returns>The decoded thumbnail, or null if the data is invalid.</returns>
    private static BitmapSource? DecodePixels(ReadOnlySpan<byte> jpeg)
    {
        if (!IsJpeg(jpeg))
        {
            return null;
        }

        using var source = new SKMemoryStream(jpeg.ToArray());
        using var codec = SKCodec.Create(source, out var result);
        if (result != SKCodecResult.Success || codec.EncodedFormat != SKEncodedImageFormat.Jpeg)
        {
            return null;
        }

        int width = codec.Info.Width;
        int height = codec.Info.Height;
        if (!AreDimensionsValid(width, height))
        {
            return null;
        }

        var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var bgra = new byte[checked(width * height * BgraPixelSize)];
        if (codec.GetPixels(info, bgra) != SKCodecResult.Success)
        {
            return null;
        }

        int stride = checked(width * BgrPixelSize);
        var bgr = new byte[checked(stride * height)];
        int sourceOffset = 0;
        for (int targetOffset = 0; targetOffset < bgr.Length; targetOffset += BgrPixelSize)
        {
            bgr[targetOffset] = bgra[sourceOffset];
            bgr[targetOffset + 1] = bgra[sourceOffset + 1];
            bgr[targetOffset + RedOffset] = bgra[sourceOffset + RedOffset];
            sourceOffset += BgraPixelSize;
        }

        var thumbnail = BitmapSource.Create(width, height, ThumbnailDpi, ThumbnailDpi, PixelFormats.Bgr24, null, bgr, stride);
        thumbnail.Freeze();
        return thumbnail;
    }

    /// <summary>Checks the bounds on decoded dimensions and area.</summary>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <returns>Whether the dimensions are supported.</returns>
    private static bool AreDimensionsValid(int width, int height) =>
        width is > 0 and <= MaximumDimension && height is > 0 and <= MaximumDimension && (long)width * height <= MaximumPixels;
}
