// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;

namespace RPF.Wpf.Skia;

/// <summary>Reads EXIF TIFF density fields and validates the primary directory.</summary>
internal static class ExifResolutionReader
{
    /// <summary>The TIFF tag for horizontal resolution.</summary>
    private const ushort HorizontalResolution = 0x011A;

    /// <summary>The TIFF tag for vertical resolution.</summary>
    private const ushort VerticalResolution = 0x011B;

    /// <summary>The TIFF tag for the resolution unit.</summary>
    private const ushort ResolutionUnit = 0x0128;

    /// <summary>The TIFF short value type.</summary>
    private const ushort ShortType = 3;

    /// <summary>The TIFF rational value type.</summary>
    private const ushort RationalType = 5;

    /// <summary>The length of a TIFF directory entry.</summary>
    private const int EntryLength = 12;

    /// <summary>Reads EXIF density fields, optionally applying them to the JPEG state.</summary>
    /// <param name="tiff">The TIFF data following the EXIF signature.</param>
    /// <param name="state">The JPEG density state.</param>
    /// <param name="apply">Whether this APP1 segment supplies metadata.</param>
    internal static void Read(ReadOnlySpan<byte> tiff, JpegResolutionReader.DensityState state, bool apply)
    {
        const int HeaderSize = 8;
        const int MagicOffset = 2;
        const int IfdOffsetField = 4;
        const ushort TiffMagic = 42;
        const int CountSize = 2;
        const int NextIfdSize = 4;
        if (tiff.Length < HeaderSize)
        {
            throw new IOException("The EXIF TIFF header is incomplete.");
        }

        bool bigEndian = GetByteOrder(tiff);
        if (Read16(tiff[MagicOffset..], bigEndian) != TiffMagic)
        {
            throw new ArgumentException("The EXIF TIFF header has an invalid signature.");
        }

        uint directoryOffset = Read32(tiff[IfdOffsetField..], bigEndian);
        if (directoryOffset > int.MaxValue || directoryOffset > tiff.Length - CountSize)
        {
            throw new OverflowException("The EXIF directory offset is outside the segment.");
        }

        int offset = (int)directoryOffset;
        int count = Read16(tiff[offset..], bigEndian);
        int entries = offset + CountSize;
        if (((long)count * EntryLength) + NextIfdSize > tiff.Length - entries)
        {
            throw new FileFormatException("The EXIF directory is incomplete.");
        }

        if (!apply)
        {
            return;
        }

        for (int index = 0; index < count; index++)
        {
            ReadEntry(tiff, entries + (index * EntryLength), bigEndian, state);
        }
    }

    /// <summary>Reads the TIFF byte-order marker.</summary>
    /// <param name="tiff">The TIFF bytes.</param>
    /// <returns>Whether the byte order is big-endian.</returns>
    private static bool GetByteOrder(ReadOnlySpan<byte> tiff)
    {
        if (tiff.StartsWith("II"u8))
        {
            return false;
        }

        if (tiff.StartsWith("MM"u8))
        {
            return true;
        }

        throw new ArgumentException("The EXIF TIFF byte order is invalid.");
    }

    /// <summary>Applies a recognized valid TIFF resolution entry.</summary>
    /// <param name="tiff">The TIFF data.</param>
    /// <param name="offset">The entry offset.</param>
    /// <param name="bigEndian">Whether the TIFF data is big-endian.</param>
    /// <param name="state">The accumulated density state.</param>
    private static void ReadEntry(ReadOnlySpan<byte> tiff, int offset, bool bigEndian, JpegResolutionReader.DensityState state)
    {
        const int TypeOffset = 2;
        const int CountOffset = 4;
        const int ValueOffset = 8;
        const ushort InchUnit = 2;
        const ushort CentimeterUnit = 3;
        var entry = tiff.Slice(offset, EntryLength);
        ushort tag = Read16(entry, bigEndian);
        ushort type = Read16(entry[TypeOffset..], bigEndian);
        if (Read32(entry[CountOffset..], bigEndian) != 1)
        {
            return;
        }

        if (tag == ResolutionUnit && type == ShortType)
        {
            state.Unit = Read16(entry[ValueOffset..], bigEndian) switch
            {
                InchUnit => JpegDensityUnit.Inch,
                CentimeterUnit => JpegDensityUnit.Centimeter,
                _ => JpegDensityUnit.Unspecified,
            };
        }
        else if (tag is HorizontalResolution or VerticalResolution && type == RationalType &&
                 TryReadRational(tiff, Read32(entry[ValueOffset..], bigEndian), bigEndian, out ushort density))
        {
            if (tag == HorizontalResolution)
            {
                state.X = density;
            }
            else
            {
                state.Y = density;
            }
        }
    }

    /// <summary>Reads the signed, integer-truncated WPF interpretation of a TIFF rational.</summary>
    /// <param name="tiff">The TIFF data.</param>
    /// <param name="offset">The rational value offset.</param>
    /// <param name="bigEndian">Whether values are big-endian.</param>
    /// <param name="value">The converted density.</param>
    /// <returns>Whether a usable value was present.</returns>
    private static bool TryReadRational(ReadOnlySpan<byte> tiff, uint offset, bool bigEndian, out ushort value)
    {
        const int RationalLength = 8;
        const int DenominatorOffset = 4;
        value = 0;
        if (offset > int.MaxValue || offset > tiff.Length - RationalLength)
        {
            return false;
        }

        var rational = tiff[(int)offset..];
        int numerator = unchecked((int)Read32(rational, bigEndian));
        int denominator = unchecked((int)Read32(rational[DenominatorOffset..], bigEndian));
        if (denominator == 0)
        {
            return false;
        }

        value = unchecked((ushort)((long)numerator / denominator));
        return true;
    }

    /// <summary>Reads a TIFF unsigned short.</summary>
    /// <param name="bytes">The source bytes.</param>
    /// <param name="bigEndian">Whether values are big-endian.</param>
    /// <returns>The decoded value.</returns>
    private static ushort Read16(ReadOnlySpan<byte> bytes, bool bigEndian) => bigEndian
        ? BinaryPrimitives.ReadUInt16BigEndian(bytes)
        : BinaryPrimitives.ReadUInt16LittleEndian(bytes);

    /// <summary>Reads a TIFF unsigned integer.</summary>
    /// <param name="bytes">The source bytes.</param>
    /// <param name="bigEndian">Whether values are big-endian.</param>
    /// <returns>The decoded value.</returns>
    private static uint Read32(ReadOnlySpan<byte> bytes, bool bigEndian) => bigEndian
        ? BinaryPrimitives.ReadUInt32BigEndian(bytes)
        : BinaryPrimitives.ReadUInt32LittleEndian(bytes);
}
