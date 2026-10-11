// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the resolution of JPEG images from their JFIF and EXIF segments.</summary>
internal static partial class ImageHeaderProbe
{
    /// <summary>The first application marker, which holds the JFIF fields.</summary>
    private const byte JpegApp0 = 0xE0;

    /// <summary>The second application marker, which holds the EXIF fields.</summary>
    private const byte JpegApp1 = 0xE1;

    /// <summary>The size of the length field of a segment.</summary>
    private const int JpegLengthSize = 2;

    /// <summary>The size of the JFIF fields that follow the identifier, with the identifier, up to the thumbnail size.</summary>
    private const int JfifRequiredBytes = 14;

    /// <summary>The offset of the density unit in the JFIF segment.</summary>
    private const int JfifUnitOffset = 7;

    /// <summary>The offset of the horizontal density in the JFIF segment.</summary>
    private const int JfifXOffset = 8;

    /// <summary>The offset of the vertical density in the JFIF segment.</summary>
    private const int JfifYOffset = 10;

    /// <summary>The offset of the thumbnail width in the JFIF segment.</summary>
    private const int JfifThumbnailWidthOffset = 12;

    /// <summary>The offset of the thumbnail height in the JFIF segment.</summary>
    private const int JfifThumbnailHeightOffset = 13;

    /// <summary>The number of bytes of a thumbnail pixel in the JFIF segment.</summary>
    private const int JfifThumbnailChannels = 3;

    /// <summary>The size of the EXIF identifier, which is followed by the TIFF header.</summary>
    private const int ExifIdentifierLength = 6;

    /// <summary>The tag of the horizontal resolution.</summary>
    private const ushort ExifResolutionXTag = 0x011A;

    /// <summary>The tag of the vertical resolution.</summary>
    private const ushort ExifResolutionYTag = 0x011B;

    /// <summary>The tag of the resolution unit.</summary>
    private const ushort ExifUnitTag = 0x0128;

    /// <summary>The unit value of inches in an EXIF directory.</summary>
    private const ushort ExifInchUnit = 2;

    /// <summary>The unit value of centimeters in an EXIF directory.</summary>
    private const ushort ExifCentimeterUnit = 3;

    /// <summary>The unit value of inches in the JFIF segment.</summary>
    private const byte JfifInchUnit = 1;

    /// <summary>The unit value of centimeters in the JFIF segment.</summary>
    private const byte JfifCentimeterUnit = 2;

    /// <summary>The number of bytes of the TIFF magic number position.</summary>
    private const int ExifMagicOffset = 2;

    /// <summary>The magic number of a TIFF header.</summary>
    private const ushort ExifMagic = 42;

    /// <summary>The unit of a JPEG density.</summary>
    private enum JpegDensityUnit
    {
        /// <summary>The unit is not stated.</summary>
        Unspecified,

        /// <summary>Dots per inch.</summary>
        Inch,

        /// <summary>Dots per centimeter.</summary>
        Centimeter,
    }

    /// <summary>Reads the resolution that the segments before the first scan state, as the image host does, and gives the header that resolution.</summary>
    /// <param name="jpeg">The encoded image, or its first bytes.</param>
    /// <param name="frame">The header of the frame, without resolution.</param>
    /// <param name="header">The header with the resolution.</param>
    /// <returns>Ready; NeedMore when the bytes end before the first scan; Invalid for a JFIF or EXIF segment that the image host rejects.</returns>
    private static ImageHeaderStatus ReadJpegDensity(ReadOnlySpan<byte> jpeg, ImageHeader frame, out ImageHeader? header)
    {
        header = null;
        var density = new JpegDensity();
        int position = MarkerSize;
        while (TryFindMarker(jpeg, ref position, out byte marker))
        {
            if (marker is StartOfScan or EndOfImage)
            {
                var (dpiX, dpiY) = density.ToDpi();
                header = frame with { DpiX = dpiX, DpiY = dpiY, HasDpi = true };
                return ImageHeaderStatus.Ready;
            }

            if (marker == 0 || HasNoLength(marker))
            {
                continue;
            }

            if (position > jpeg.Length - JpegLengthSize)
            {
                return ImageHeaderStatus.NeedMore;
            }

            int size = BinaryPrimitives.ReadUInt16BigEndian(jpeg[position..]);
            if (size < JpegLengthSize)
            {
                return ImageHeaderStatus.Invalid;
            }

            if (size > jpeg.Length - position)
            {
                return ImageHeaderStatus.NeedMore;
            }

            if (!TryApplyJpegSegment(marker, jpeg.Slice(position + JpegLengthSize, size - JpegLengthSize), ref density))
            {
                return ImageHeaderStatus.Invalid;
            }

            position += size;
        }

        return ImageHeaderStatus.NeedMore;
    }

    /// <summary>Finds the next marker, skipping fill bytes and data between segments.</summary>
    /// <param name="jpeg">The encoded image.</param>
    /// <param name="position">The position to start at; receives the position after the marker.</param>
    /// <param name="marker">The marker code.</param>
    /// <returns>Whether a marker was found.</returns>
    private static bool TryFindMarker(ReadOnlySpan<byte> jpeg, ref int position, out byte marker)
    {
        marker = 0;
        while (position < jpeg.Length && jpeg[position] != MarkerPrefix)
        {
            position++;
        }

        while (position < jpeg.Length && jpeg[position] == MarkerPrefix)
        {
            position++;
        }

        if (position >= jpeg.Length)
        {
            return false;
        }

        marker = jpeg[position];
        position++;
        return true;
    }

    /// <summary>Applies a JFIF or EXIF segment to the resolution.</summary>
    /// <param name="marker">The marker code.</param>
    /// <param name="payload">The segment payload.</param>
    /// <param name="density">The resolution state.</param>
    /// <returns>False when the segment is damaged in a way that the image host rejects.</returns>
    private static bool TryApplyJpegSegment(byte marker, ReadOnlySpan<byte> payload, ref JpegDensity density)
    {
        if (marker == JpegApp0)
        {
            return TryReadJfif(payload, ref density);
        }

        if (marker != JpegApp1 || payload.IsEmpty)
        {
            return true;
        }

        bool apply = !density.SeenApp1;
        density.SeenApp1 = true;
        return !payload.StartsWith("Exif\0\0"u8) || TryReadExif(payload[ExifIdentifierLength..], apply, ref density);
    }

    /// <summary>Reads the density fields of a JFIF segment.</summary>
    /// <param name="payload">The segment payload.</param>
    /// <param name="density">The resolution state.</param>
    /// <returns>False when the segment is shorter than its fields and thumbnail.</returns>
    private static bool TryReadJfif(ReadOnlySpan<byte> payload, ref JpegDensity density)
    {
        if (!payload.StartsWith("JFIF\0"u8))
        {
            return true;
        }

        if (payload.Length < JfifRequiredBytes ||
            payload.Length - JfifRequiredBytes < payload[JfifThumbnailWidthOffset] * payload[JfifThumbnailHeightOffset] * JfifThumbnailChannels)
        {
            return false;
        }

        density.X = BinaryPrimitives.ReadUInt16BigEndian(payload[JfifXOffset..]);
        density.Y = BinaryPrimitives.ReadUInt16BigEndian(payload[JfifYOffset..]);
        density.Unit = payload[JfifUnitOffset] switch
        {
            JfifInchUnit => JpegDensityUnit.Inch,
            JfifCentimeterUnit => JpegDensityUnit.Centimeter,
            _ => JpegDensityUnit.Unspecified,
        };
        return true;
    }

    /// <summary>Reads the resolution entries of the first directory of an EXIF segment.</summary>
    /// <param name="tiff">The TIFF data that follows the EXIF identifier.</param>
    /// <param name="apply">Whether this segment supplies the values, which only the first application segment 1 does.</param>
    /// <param name="density">The resolution state.</param>
    /// <returns>False when the TIFF header or the directory is damaged in a way that the image host rejects.</returns>
    private static bool TryReadExif(ReadOnlySpan<byte> tiff, bool apply, ref JpegDensity density)
    {
        if (tiff.Length < TiffHeaderSize || !(tiff.StartsWith("II"u8) || tiff.StartsWith("MM"u8)))
        {
            return false;
        }

        bool bigEndian = tiff[0] == (byte)'M';
        if (ReadTiffUInt16(tiff[ExifMagicOffset..], bigEndian) != ExifMagic)
        {
            return false;
        }

        uint directory = ReadTiffUInt32(tiff[TiffLinkSize..], bigEndian);
        if (directory > int.MaxValue || directory > tiff.Length - TiffCountSize)
        {
            return false;
        }

        int count = ReadTiffUInt16(tiff[(int)directory..], bigEndian);
        int entries = (int)directory + TiffCountSize;
        if (((long)count * TiffEntrySize) + TiffLinkSize > tiff.Length - entries)
        {
            return false;
        }

        for (int index = 0; apply && index < count; index++)
        {
            ApplyExifEntry(tiff, entries + (index * TiffEntrySize), bigEndian, ref density);
        }

        return true;
    }

    /// <summary>Applies a resolution or unit entry of an EXIF directory.</summary>
    /// <param name="tiff">The TIFF data.</param>
    /// <param name="offset">The position of the entry.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="density">The resolution state.</param>
    private static void ApplyExifEntry(ReadOnlySpan<byte> tiff, int offset, bool bigEndian, ref JpegDensity density)
    {
        var entry = tiff.Slice(offset, TiffEntrySize);
        ushort tag = ReadTiffUInt16(entry, bigEndian);
        ushort type = ReadTiffUInt16(entry[TiffTypeOffset..], bigEndian);
        if (ReadTiffUInt32(entry[TiffEntryCountOffset..], bigEndian) != 1)
        {
            return;
        }

        if (tag == ExifUnitTag && type == TiffShort)
        {
            density.Unit = ReadTiffUInt16(entry[TiffValueOffset..], bigEndian) switch
            {
                ExifInchUnit => JpegDensityUnit.Inch,
                ExifCentimeterUnit => JpegDensityUnit.Centimeter,
                _ => JpegDensityUnit.Unspecified,
            };
        }
        else if (tag is ExifResolutionXTag or ExifResolutionYTag && type == TiffRational &&
                 TryReadExifRational(tiff, ReadTiffUInt32(entry[TiffValueOffset..], bigEndian), bigEndian, out ushort value))
        {
            if (tag == ExifResolutionXTag)
            {
                density.X = value;
            }
            else
            {
                density.Y = value;
            }
        }
    }

    /// <summary>Reads a rational as the image host does: signed, divided as integers and truncated to 16 bits.</summary>
    /// <param name="tiff">The TIFF data.</param>
    /// <param name="offset">The position of the rational.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="value">The density.</param>
    /// <returns>Whether the rational lies inside the data and has a denominator.</returns>
    private static bool TryReadExifRational(ReadOnlySpan<byte> tiff, uint offset, bool bigEndian, out ushort value)
    {
        value = 0;
        if (offset > int.MaxValue || offset > tiff.Length - TiffRationalSize)
        {
            return false;
        }

        var rational = tiff[(int)offset..];
        int numerator = unchecked((int)ReadTiffUInt32(rational, bigEndian));
        int denominator = unchecked((int)ReadTiffUInt32(rational[TiffDenominatorOffset..], bigEndian));
        if (denominator == 0)
        {
            return false;
        }

        value = unchecked((ushort)((long)numerator / denominator));
        return true;
    }

    /// <summary>The latest density fields of a JPEG image.</summary>
    private struct JpegDensity
    {
        /// <summary>Initializes a new instance of the <see cref="JpegDensity"/> struct.</summary>
        public JpegDensity()
        {
            X = 1;
            Y = 1;
        }

        /// <summary>Gets or sets the horizontal density.</summary>
        internal ushort X { get; set; }

        /// <summary>Gets or sets the vertical density.</summary>
        internal ushort Y { get; set; }

        /// <summary>Gets or sets the unit.</summary>
        internal JpegDensityUnit Unit { get; set; }

        /// <summary>Gets or sets a value indicating whether a non-empty application segment 1 was met.</summary>
        internal bool SeenApp1 { get; set; }

        /// <summary>Converts the fields to a resolution in dots per inch, through single precision as the image host does.</summary>
        /// <returns>The horizontal and vertical resolution.</returns>
        internal readonly (double X, double Y) ToDpi() => Unit switch
        {
            JpegDensityUnit.Inch => (X, Y),
            JpegDensityUnit.Centimeter => ((float)(X * CentimetersPerInch), (float)(Y * CentimetersPerInch)),
            _ => (DefaultDpi, DefaultDpi),
        };
    }
}
