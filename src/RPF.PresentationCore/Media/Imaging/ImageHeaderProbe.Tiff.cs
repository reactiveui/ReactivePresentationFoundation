// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the header of TIFF images.</summary>
internal static partial class ImageHeaderProbe
{
    /// <summary>The size of the TIFF header.</summary>
    private const int TiffHeaderSize = 8;

    /// <summary>The size of a directory entry.</summary>
    private const int TiffEntrySize = 12;

    /// <summary>The size of the entry count.</summary>
    private const int TiffCountSize = 2;

    /// <summary>The size of the link to the next directory, and the offset of the first directory in the header.</summary>
    private const int TiffLinkSize = 4;

    /// <summary>The offset of the type within an entry.</summary>
    private const int TiffTypeOffset = 2;

    /// <summary>The offset of the count within an entry.</summary>
    private const int TiffEntryCountOffset = 4;

    /// <summary>The offset of the value or value offset within an entry.</summary>
    private const int TiffValueOffset = 8;

    /// <summary>The size of a rational value.</summary>
    private const int TiffRationalSize = 8;

    /// <summary>The offset of the denominator within a rational value.</summary>
    private const int TiffDenominatorOffset = 4;

    /// <summary>The type of an unsigned 16-bit value.</summary>
    private const ushort TiffShort = 3;

    /// <summary>The type of an unsigned 32-bit value.</summary>
    private const ushort TiffLong = 4;

    /// <summary>The type of a rational value.</summary>
    private const ushort TiffRational = 5;

    /// <summary>The tag of the width.</summary>
    private const ushort TiffWidthTag = 256;

    /// <summary>The tag of the height.</summary>
    private const ushort TiffHeightTag = 257;

    /// <summary>The tag of the number of samples per pixel.</summary>
    private const ushort TiffSamplesTag = 277;

    /// <summary>The tag of the horizontal resolution.</summary>
    private const ushort TiffResolutionXTag = 282;

    /// <summary>The tag of the vertical resolution.</summary>
    private const ushort TiffResolutionYTag = 283;

    /// <summary>The tag of the resolution unit.</summary>
    private const ushort TiffUnitTag = 296;

    /// <summary>The tag of the meaning of the extra samples.</summary>
    private const ushort TiffExtraSamplesTag = 338;

    /// <summary>The resolution unit of centimeters.</summary>
    private const uint TiffCentimeterUnit = 3;

    /// <summary>The number of samples of an image with color and alpha.</summary>
    private const uint TiffAlphaSamples = 4;

    /// <summary>The extra sample value of associated, premultiplied alpha.</summary>
    private const uint TiffAssociatedAlpha = 1;

    /// <summary>The number of centimeters in an inch.</summary>
    private const double CentimetersPerInch = 2.54;

    /// <summary>Reads the header of a TIFF image from its first directory.</summary>
    /// <param name="tiff">The encoded image, or its first bytes.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome; Invalid for a directory that the image host rejects, so that decoding reports the failure.</returns>
    private static ImageHeaderStatus ReadTiff(ReadOnlySpan<byte> tiff, out ImageHeader? header)
    {
        header = null;
        if (tiff.Length < TiffHeaderSize)
        {
            return ImageHeaderStatus.NeedMore;
        }

        bool bigEndian = tiff[0] == (byte)'M';
        long entries = (long)ReadTiffUInt32(tiff[TiffLinkSize..], bigEndian) + TiffCountSize;
        if (entries > tiff.Length)
        {
            return ImageHeaderStatus.NeedMore;
        }

        int count = ReadTiffUInt16(tiff[(int)(entries - TiffCountSize)..], bigEndian);
        if (entries + ((long)count * TiffEntrySize) + TiffLinkSize > tiff.Length)
        {
            return ImageHeaderStatus.NeedMore;
        }

        var fields = default(TiffFields);
        for (int index = 0; index < count; index++)
        {
            if (!TryReadTiffEntry(tiff.Slice((int)entries + (index * TiffEntrySize), TiffEntrySize), bigEndian, ref fields))
            {
                return ImageHeaderStatus.Invalid;
            }
        }

        var status = ReadTiffResolution(tiff, fields.ResolutionXOffset, fields.Unit, bigEndian, out double dpiX);
        if (status == ImageHeaderStatus.Ready)
        {
            status = ReadTiffResolution(tiff, fields.ResolutionYOffset, fields.Unit, bigEndian, out double dpiY);
            if (status == ImageHeaderStatus.Ready)
            {
                return CreateTiffHeader(ref fields, dpiX, dpiY, out header);
            }
        }

        return status;
    }

    /// <summary>Creates the header from the values of the directory.</summary>
    /// <param name="fields">The values.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <param name="header">The header.</param>
    /// <returns>Ready, or Invalid when the width or height is missing or zero.</returns>
    private static ImageHeaderStatus CreateTiffHeader(ref TiffFields fields, double dpiX, double dpiY, out ImageHeader? header)
    {
        header = null;
        if (fields.Width is 0 or > int.MaxValue || fields.Height is 0 or > int.MaxValue)
        {
            return ImageHeaderStatus.Invalid;
        }

        var format = fields.Samples == TiffAlphaSamples && fields.ExtraSamples == TiffAssociatedAlpha ? PixelFormats.Pbgra32 : PixelFormats.Bgra32;
        header = new((int)fields.Width, (int)fields.Height, format, null, dpiX, dpiY, true);
        return ImageHeaderStatus.Ready;
    }

    /// <summary>Takes the value of an entry when its tag is one that the header uses.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="fields">Receives the value.</param>
    /// <returns>False when the entry has a shape that the image host rejects.</returns>
    private static bool TryReadTiffEntry(ReadOnlySpan<byte> entry, bool bigEndian, ref TiffFields fields)
    {
        ushort tag = ReadTiffUInt16(entry, bigEndian);
        if (tag is TiffResolutionXTag or TiffResolutionYTag)
        {
            StoreTiffResolution(entry, tag, bigEndian, ref fields);
            return true;
        }

        if (tag is not (TiffWidthTag or TiffHeightTag or TiffSamplesTag or TiffUnitTag or TiffExtraSamplesTag))
        {
            return true;
        }

        return TryStoreTiffScalar(entry, tag, bigEndian, ref fields);
    }

    /// <summary>Stores where the value of a resolution entry lies.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="tag">The tag of the entry: the horizontal or vertical resolution.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="fields">Receives the offset; null when the entry is not a single rational value.</param>
    private static void StoreTiffResolution(ReadOnlySpan<byte> entry, ushort tag, bool bigEndian, ref TiffFields fields)
    {
        bool rational = ReadTiffUInt16(entry[TiffTypeOffset..], bigEndian) == TiffRational && ReadTiffUInt32(entry[TiffEntryCountOffset..], bigEndian) == 1;
        uint? offset = rational ? ReadTiffUInt32(entry[TiffValueOffset..], bigEndian) : null;
        if (tag == TiffResolutionXTag)
        {
            fields.ResolutionXOffset = offset;
            return;
        }

        fields.ResolutionYOffset = offset;
    }

    /// <summary>Stores the value of a single short or long entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="tag">The tag of the entry: the width, height, samples, unit or extra samples.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="fields">Receives the value.</param>
    /// <returns>False when the entry is not a single short or long value.</returns>
    private static bool TryStoreTiffScalar(ReadOnlySpan<byte> entry, ushort tag, bool bigEndian, ref TiffFields fields)
    {
        ushort type = ReadTiffUInt16(entry[TiffTypeOffset..], bigEndian);
        if (ReadTiffUInt32(entry[TiffEntryCountOffset..], bigEndian) != 1 || type is not (TiffShort or TiffLong))
        {
            return false;
        }

        uint value = type == TiffShort ? ReadTiffUInt16(entry[TiffValueOffset..], bigEndian) : ReadTiffUInt32(entry[TiffValueOffset..], bigEndian);
        fields.Set(tag, value);
        return true;
    }

    /// <summary>Reads one resolution, in dots per inch.</summary>
    /// <param name="tiff">The encoded image, or its first bytes.</param>
    /// <param name="offset">The offset of the rational value, or null when the directory has no usable entry.</param>
    /// <param name="unit">The resolution unit; zero when the directory has none, which counts as inches.</param>
    /// <param name="bigEndian">Whether the values are big-endian.</param>
    /// <param name="dpi">The resolution; the default when there is none or the value is zero.</param>
    /// <returns>Ready, or NeedMore when the value lies beyond the bytes.</returns>
    private static ImageHeaderStatus ReadTiffResolution(ReadOnlySpan<byte> tiff, uint? offset, uint unit, bool bigEndian, out double dpi)
    {
        dpi = DefaultDpi;
        if (offset is not { } position)
        {
            return ImageHeaderStatus.Ready;
        }

        if ((ulong)position + TiffRationalSize > (ulong)tiff.Length)
        {
            return ImageHeaderStatus.NeedMore;
        }

        uint numerator = ReadTiffUInt32(tiff[(int)position..], bigEndian);
        uint denominator = ReadTiffUInt32(tiff[((int)position + TiffDenominatorOffset)..], bigEndian);
        if (numerator != 0 && denominator != 0)
        {
            double resolution = (double)numerator / denominator;
            dpi = unit == TiffCentimeterUnit ? resolution * CentimetersPerInch : resolution;
        }

        return ImageHeaderStatus.Ready;
    }

    /// <summary>Reads an unsigned 16-bit value.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The value.</returns>
    private static ushort ReadTiffUInt16(ReadOnlySpan<byte> bytes, bool bigEndian) =>
        bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(bytes) : BinaryPrimitives.ReadUInt16LittleEndian(bytes);

    /// <summary>Reads an unsigned 32-bit value.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="bigEndian">Whether the value is big-endian.</param>
    /// <returns>The value.</returns>
    private static uint ReadTiffUInt32(ReadOnlySpan<byte> bytes, bool bigEndian) =>
        bigEndian ? BinaryPrimitives.ReadUInt32BigEndian(bytes) : BinaryPrimitives.ReadUInt32LittleEndian(bytes);

    /// <summary>The values of a directory that the header uses.</summary>
    private struct TiffFields
    {
        /// <summary>Gets or sets the width, or zero.</summary>
        internal uint Width { get; set; }

        /// <summary>Gets or sets the height, or zero.</summary>
        internal uint Height { get; set; }

        /// <summary>Gets or sets the samples per pixel, or zero.</summary>
        internal uint Samples { get; set; }

        /// <summary>Gets or sets the resolution unit, or zero.</summary>
        internal uint Unit { get; set; }

        /// <summary>Gets or sets the meaning of the extra samples, or zero.</summary>
        internal uint ExtraSamples { get; set; }

        /// <summary>Gets or sets the offset of the horizontal resolution value.</summary>
        internal uint? ResolutionXOffset { get; set; }

        /// <summary>Gets or sets the offset of the vertical resolution value.</summary>
        internal uint? ResolutionYOffset { get; set; }

        /// <summary>Stores a single-value entry.</summary>
        /// <param name="tag">The tag: the width, height, samples, unit or, for any other tag, the extra samples.</param>
        /// <param name="value">The value.</param>
        internal void Set(ushort tag, uint value)
        {
            if (tag == TiffWidthTag)
            {
                Width = value;
            }
            else if (tag == TiffHeightTag)
            {
                Height = value;
            }
            else if (tag == TiffSamplesTag)
            {
                Samples = value;
            }
            else if (tag == TiffUnitTag)
            {
                Unit = value;
            }
            else
            {
                ExtraSamples = value;
            }
        }
    }
}
