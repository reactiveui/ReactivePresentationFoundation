// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Collections.Generic;

namespace System.Windows.Media;

/// <summary>Builds the standard sRGB color profile as an ICC version 2 profile, for platforms that do not provide the system profile.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Readability", "SST1471", Justification = "The constants are the fixed byte layout and colorimetry values of the ICC profile format.")]
internal static class StandardColorProfile
{
    /// <summary>The size of the profile header.</summary>
    private const int HeaderSize = 128;

    /// <summary>The size of one entry in the tag table.</summary>
    private const int TagEntrySize = 12;

    /// <summary>The ICC version 2.1 number written in the header.</summary>
    private const uint Version = 0x02100000;

    /// <summary>The profile class of a display.</summary>
    private const uint DisplayClass = 0x6D6E7472;

    /// <summary>The RGB colour space signature.</summary>
    private const uint RgbSpace = 0x52474220;

    /// <summary>The XYZ profile connection space signature.</summary>
    private const uint XyzSpace = 0x58595A20;

    /// <summary>The profile file signature that marks a valid profile header.</summary>
    private const uint ProfileSignature = 0x61637370;

    /// <summary>The signature of an XYZ tag type.</summary>
    private const uint XyzType = 0x58595A20;

    /// <summary>The signature of a description tag type.</summary>
    private const uint DescriptionType = 0x64657363;

    /// <summary>The signature of a sampled curve tag type.</summary>
    private const uint CurveType = 0x63757276;

    /// <summary>The signature of an ASCII text tag type.</summary>
    private const uint TextType = 0x74657874;

    /// <summary>The number of samples in each tone-reproduction curve.</summary>
    private const int CurveSamples = 4096;

    /// <summary>The number of bytes in the description record that follow the text: language, count, script code, and script data.</summary>
    private const int DescriptionTrailerSize = 78;

    /// <summary>The byte alignment of tag data.</summary>
    private const int Alignment = 4;

    /// <summary>The fixed-point scale of an s15Fixed16 number.</summary>
    private const double FixedScale = 65_536;

    /// <summary>Builds the bytes of the standard sRGB profile.</summary>
    /// <returns>The profile bytes.</returns>
    internal static byte[] Build()
    {
        var tags = new List<(uint Signature, byte[] Data)>
        {
            (0x64657363, DescriptionTag()),
            (0x63707274, CopyrightTag()),
            (0x77747074, Xyz(0.9642, 1.0, 0.8249)),
            (0x7258595A, Xyz(0.4360747, 0.2225045, 0.0139322)),
            (0x6758595A, Xyz(0.3850649, 0.7168786, 0.0971045)),
            (0x6258595A, Xyz(0.1430804, 0.0606169, 0.7141733)),
            (0x72545243, SrgbCurve()),
            (0x67545243, SrgbCurve()),
            (0x62545243, SrgbCurve()),
        };

        var size = HeaderSize + 4 + (tags.Count * TagEntrySize);
        foreach (var tag in tags)
        {
            size += Padded(tag.Data.Length);
        }

        var buffer = new byte[size];
        WriteHeader(buffer, size);
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(HeaderSize), (uint)tags.Count);
        var offset = HeaderSize + 4 + (tags.Count * TagEntrySize);
        for (var index = 0; index < tags.Count; index++)
        {
            var entry = HeaderSize + 4 + (index * TagEntrySize);
            BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(entry), tags[index].Signature);
            BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(entry + 4), (uint)offset);
            BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(entry + 8), (uint)tags[index].Data.Length);
            tags[index].Data.CopyTo(buffer, offset);
            offset += Padded(tags[index].Data.Length);
        }

        return buffer;
    }

    /// <summary>Writes the fixed profile header.</summary>
    /// <param name="buffer">The buffer to write into.</param>
    /// <param name="size">The size of the whole profile.</param>
    private static void WriteHeader(byte[] buffer, int size)
    {
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(0), (uint)size);
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(8), Version);
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(12), DisplayClass);
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(16), RgbSpace);
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(20), XyzSpace);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(24), 2026);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(26), 1);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(28), 1);
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(36), ProfileSignature);
        WriteFixed(buffer, 68, 0.9642);
        WriteFixed(buffer, 72, 1.0);
        WriteFixed(buffer, 76, 0.8249);
    }

    /// <summary>Gets the description tag, which holds the profile's name as text.</summary>
    /// <returns>The tag bytes.</returns>
    private static byte[] DescriptionTag()
    {
        ReadOnlySpan<byte> text = "sRGB IEC61966-2.1"u8;
        var data = new byte[12 + text.Length + 1 + DescriptionTrailerSize];
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(0), DescriptionType);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8), (uint)(text.Length + 1));
        text.CopyTo(data.AsSpan(12));
        return data;
    }

    /// <summary>Gets an XYZ tag with the three values provided.</summary>
    /// <param name="x">The X value.</param>
    /// <param name="y">The Y value.</param>
    /// <param name="z">The Z value.</param>
    /// <returns>The tag bytes.</returns>
    private static byte[] Xyz(double x, double y, double z)
    {
        var data = new byte[20];
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(0), XyzType);
        WriteFixed(data, 8, x);
        WriteFixed(data, 12, y);
        WriteFixed(data, 16, z);
        return data;
    }

    /// <summary>Gets the required copyright tag for the generated profile.</summary>
    /// <returns>The tag bytes.</returns>
    private static byte[] CopyrightTag()
    {
        ReadOnlySpan<byte> text = "Copyright (c) 2019-2026 Chris Pulman and contributors"u8;
        var data = new byte[8 + text.Length + 1];
        BinaryPrimitives.WriteUInt32BigEndian(data, TextType);
        text.CopyTo(data.AsSpan(8));
        return data;
    }

    /// <summary>Samples the sRGB transfer function as an ICC v2 curveType tag.</summary>
    /// <returns>The tag bytes.</returns>
    private static byte[] SrgbCurve()
    {
        var data = new byte[12 + (CurveSamples * sizeof(ushort))];
        BinaryPrimitives.WriteUInt32BigEndian(data, CurveType);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8), CurveSamples);
        for (int index = 0; index < CurveSamples; index++)
        {
            double encoded = (double)index / (CurveSamples - 1);
            double linear = encoded <= 0.04045 ? encoded / 12.92 : Math.Pow((encoded + 0.055) / 1.055, 2.4);
            BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(12 + (index * sizeof(ushort))), (ushort)Math.Round(linear * ushort.MaxValue));
        }

        return data;
    }

    /// <summary>Writes a number as a signed 15.16 fixed-point value.</summary>
    /// <param name="buffer">The buffer to write into.</param>
    /// <param name="offset">The offset to write at.</param>
    /// <param name="value">The number to write.</param>
    private static void WriteFixed(byte[] buffer, int offset, double value) =>
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(offset), (int)Math.Round(value * FixedScale));

    /// <summary>Gets a length rounded up to the tag alignment.</summary>
    /// <param name="length">The length to round.</param>
    /// <returns>The padded length.</returns>
    private static int Padded(int length) => (length + Alignment - 1) / Alignment * Alignment;
}
