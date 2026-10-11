// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;

namespace System.Windows.Media.Imaging;

/// <summary>Validates bitmap channels against identifiable ICC transforms.</summary>
public sealed partial class ColorConvertedBitmap
{
    /// <summary>Rejects a four-channel CMYK LUT paired with supported non-CMYK pixels.</summary>
    /// <param name="sourceFormat">The original source pixel format.</param>
    /// <param name="sourceProfile">The source profile.</param>
    /// <param name="destinationProfile">The destination profile.</param>
    private static void ValidateCmykLutProfiles(PixelFormat sourceFormat, byte[] sourceProfile, byte[] destinationProfile)
    {
        bool cmykSource = HasCmykLut(sourceProfile);
        bool cmykDestination = HasCmykLut(destinationProfile);
        if (!cmykSource && !cmykDestination)
        {
            return;
        }

        if (IsUnsupportedPackedGray(sourceFormat))
        {
            throw new NotSupportedException("Pixel format not supported.");
        }

        bool knownNonCmyk = IsKnownNonCmyk(sourceFormat);
        bool knownSource = knownNonCmyk || sourceFormat == PixelFormats.Cmyk32;
        if ((!knownNonCmyk || !cmykSource) && (!knownSource || !cmykDestination))
        {
            return;
        }

        throw new FileFormatException("Bitmap color context is not valid.");
    }

    /// <summary>Identifies source formats WIC rejects before this profile conversion.</summary>
    /// <param name="format">The source pixel format.</param>
    /// <returns>Whether the format is unsupported.</returns>
    private static bool IsUnsupportedPackedGray(PixelFormat format) =>
        format == PixelFormats.BlackWhite || format == PixelFormats.Gray2 || format == PixelFormats.Gray4;

    /// <summary>Identifies supported source formats without CMYK channels.</summary>
    /// <param name="format">The source pixel format.</param>
    /// <returns>Whether the channel model is known.</returns>
    private static bool IsKnownNonCmyk(PixelFormat format) => format == PixelFormats.Gray8 || format == PixelFormats.Gray16 || format == PixelFormats.Bgra32 ||
        format == PixelFormats.Pbgra32 || format == PixelFormats.Bgr32 || format == PixelFormats.Bgr24 || format == PixelFormats.Rgb24;

    /// <summary>Checks for a complete four-channel ICC v2 lut16 A2B0 transform.</summary>
    /// <param name="profile">The ICC profile bytes.</param>
    /// <returns>Whether a structurally valid CMYK LUT is present.</returns>
    private static bool HasCmykLut(ReadOnlySpan<byte> profile)
    {
        const int HeaderSize = 128;
        const int TableOffset = 132;
        const int EntrySize = 12;
        const int OffsetField = 4;
        const int SizeField = 8;
        const int ColorSpaceOffset = 16;
        const uint Cmyk = 0x434D594B;
        const uint A2B0 = 0x41324230;
        if (profile.Length < TableOffset || ReadUInt(profile, ColorSpaceOffset) != Cmyk)
        {
            return false;
        }

        uint declaredSize = ReadUInt(profile, 0);
        uint count = ReadUInt(profile, HeaderSize);
        if (declaredSize > profile.Length || declaredSize < TableOffset || count > (declaredSize - TableOffset) / EntrySize)
        {
            return false;
        }

        for (int index = 0; index < count; index++)
        {
            int entry = TableOffset + (index * EntrySize);
            if (ReadUInt(profile, entry) != A2B0)
            {
                continue;
            }

            uint offset = ReadUInt(profile, entry + OffsetField);
            uint size = ReadUInt(profile, entry + SizeField);
            uint tableEnd = TableOffset + (count * EntrySize);
            return IsTagWithinProfile(offset, size, tableEnd, declaredSize) && IsCmykLut16(profile.Slice((int)offset, (int)size));
        }

        return false;
    }

    /// <summary>Checks that a tag payload is outside the table and inside the declared profile.</summary>
    /// <param name="offset">The payload offset.</param>
    /// <param name="size">The payload length.</param>
    /// <param name="tableEnd">The end of the tag table.</param>
    /// <param name="profileEnd">The declared profile length.</param>
    /// <returns>Whether the complete payload is contained.</returns>
    private static bool IsTagWithinProfile(uint offset, uint size, uint tableEnd, uint profileEnd) =>
        offset >= tableEnd && offset <= profileEnd && size <= profileEnd - offset;

    /// <summary>Checks the channel counts and complete tables of an ICC lut16Type.</summary>
    /// <param name="lut">The tag payload.</param>
    /// <returns>Whether the LUT represents four CMYK input channels.</returns>
    private static bool IsCmykLut16(ReadOnlySpan<byte> lut)
    {
        const int FixedSize = 52;
        const uint Lut16 = 0x6D667432;
        const int Inputs = 4;
        const int Outputs = 3;
        const int GridOffset = 10;
        const int InputEntriesOffset = 48;
        const int OutputEntriesOffset = 50;
        const int MinimumEntries = 2;
        if (lut.Length < FixedSize || ReadUInt(lut, 0) != Lut16 || lut[8] != Inputs || lut[9] != Outputs || lut[GridOffset] < MinimumEntries)
        {
            return false;
        }

        uint inputEntries = BinaryPrimitives.ReadUInt16BigEndian(lut.Slice(InputEntriesOffset, sizeof(ushort)));
        uint outputEntries = BinaryPrimitives.ReadUInt16BigEndian(lut.Slice(OutputEntriesOffset, sizeof(ushort)));
        if (inputEntries < MinimumEntries || outputEntries < MinimumEntries)
        {
            return false;
        }

        ulong grid = lut[GridOffset];
        ulong samples = (Inputs * inputEntries) + (grid * grid * grid * grid * Outputs) + (Outputs * outputEntries);
        return FixedSize + (samples * sizeof(ushort)) <= (ulong)lut.Length;
    }

    /// <summary>Reads a big-endian ICC unsigned integer.</summary>
    /// <param name="data">The containing bytes.</param>
    /// <param name="offset">The integer offset.</param>
    /// <returns>The integer.</returns>
    private static uint ReadUInt(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, sizeof(uint)));
}
