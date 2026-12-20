// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks that the TIFF header gives the pixel format the TIFF frame decoder reports, before the pixels are decoded.</summary>
public sealed class TiffHeaderProbeFormatTests
{
    /// <summary>The size of a directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The SHORT field type.</summary>
    private const ushort ShortType = 3;

    /// <summary>The LONG field type.</summary>
    private const ushort LongType = 4;

    /// <summary>The size of the header and the offset of the first directory.</summary>
    private const int HeaderSize = 8;

    /// <summary>The size of a SHORT value.</summary>
    private const int ShortSize = 2;

    /// <summary>The image width tag.</summary>
    private const ushort WidthTag = 256;

    /// <summary>The image height tag.</summary>
    private const ushort HeightTag = 257;

    /// <summary>The bits-per-sample tag.</summary>
    private const ushort BitsTag = 258;

    /// <summary>The photometric interpretation tag.</summary>
    private const ushort PhotometricTag = 262;

    /// <summary>The samples-per-pixel tag.</summary>
    private const ushort SamplesTag = 277;

    /// <summary>The extra samples tag.</summary>
    private const ushort ExtraSamplesTag = 338;

    /// <summary>The sample format tag.</summary>
    private const ushort SampleFormatTag = 339;

    /// <summary>The header gives the WIC format for the layouts the decoder reports natively, and BGRA for the 8-bit layouts it expands.</summary>
    /// <param name="samples">The samples per pixel.</param>
    /// <param name="bits">The bits per sample.</param>
    /// <param name="photometric">The photometric interpretation.</param>
    /// <param name="extra">The extra-sample meaning, or zero for none.</param>
    /// <param name="sampleFormat">The sample format.</param>
    /// <param name="expected">The expected format name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, 1, 0, 0, 1, "BlackWhite")]
    [Arguments(1, 1, 1, 0, 1, "BlackWhite")]
    [Arguments(1, 2, 1, 0, 1, "Gray4")]
    [Arguments(1, 4, 0, 0, 1, "Gray4")]
    [Arguments(1, 8, 1, 0, 1, "Bgra32")]
    [Arguments(1, 16, 1, 0, 1, "Gray16")]
    [Arguments(1, 32, 1, 0, 3, "Gray32Float")]
    [Arguments(2, 16, 1, 2, 1, "Rgba64")]
    [Arguments(1, 4, 3, 0, 1, "Bgra32")]
    [Arguments(3, 8, 2, 0, 1, "Bgra32")]
    [Arguments(3, 16, 2, 0, 1, "Rgb48")]
    [Arguments(4, 16, 2, 2, 1, "Rgba64")]
    [Arguments(4, 16, 2, 1, 1, "Prgba64")]
    [Arguments(3, 32, 2, 0, 3, "Rgb128Float")]
    [Arguments(4, 32, 2, 2, 3, "Rgba128Float")]
    [Arguments(4, 32, 2, 1, 3, "Prgba128Float")]
    [Arguments(4, 8, 5, 0, 1, "Cmyk32")]
    [Arguments(4, 8, 2, 1, 1, "Pbgra32")]
    public async Task HeaderGivesTheDecodedFormat(int samples, int bits, int photometric, int extra, int sampleFormat, string expected)
    {
        byte[] tiff = Build(samples, bits, photometric, extra, sampleFormat);
        var status = ImageHeaderProbe.TryRead(tiff, true, out var header);
        await Assert.That(status).IsEqualTo(ImageHeaderStatus.Ready);
        await Assert.That(header!.Format.ToString()).IsEqualTo(expected);
    }

    /// <summary>Builds a little-endian directory with the fields the header reads; per-sample values that do not fit in an entry follow the directory.</summary>
    /// <param name="samples">The samples per pixel.</param>
    /// <param name="bits">The bits per sample.</param>
    /// <param name="photometric">The photometric interpretation.</param>
    /// <param name="extra">The extra-sample meaning, or zero for none.</param>
    /// <param name="sampleFormat">The sample format.</param>
    /// <returns>The file.</returns>
    private static byte[] Build(int samples, int bits, int photometric, int extra, int sampleFormat)
    {
        const int Side = 4;
        const int LinkSize = 4;
        const int EntryCount = 7;
        const int Magic = 42;
        const int BitsAt = HeaderSize + ShortSize + (EntryCount * EntrySize) + LinkSize;
        int formatAt = BitsAt + (samples * ShortSize);
        var file = new byte[formatAt + (samples * ShortSize)];
        "II"u8.CopyTo(file);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(ShortSize), Magic);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(LinkSize), HeaderSize);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(HeaderSize), EntryCount);
        int entry = HeaderSize + ShortSize;
        entry = Write(file, entry, WidthTag, LongType, 1, Side);
        entry = Write(file, entry, HeightTag, LongType, 1, Side);
        entry = WritePerSample(file, entry, BitsTag, samples, bits, BitsAt);
        entry = Write(file, entry, PhotometricTag, ShortType, 1, (uint)photometric);
        entry = Write(file, entry, SamplesTag, ShortType, 1, (uint)samples);
        entry = Write(file, entry, ExtraSamplesTag, ShortType, 1, (uint)extra);
        _ = WritePerSample(file, entry, SampleFormatTag, samples, sampleFormat, formatAt);
        return file;
    }

    /// <summary>Writes an entry with one value per sample, inline when two or fewer.</summary>
    /// <param name="file">The file.</param>
    /// <param name="entry">The entry offset.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="samples">The samples per pixel.</param>
    /// <param name="value">The value of every sample.</param>
    /// <param name="spill">Where the values go when they do not fit.</param>
    /// <returns>The next entry offset.</returns>
    private static int WritePerSample(byte[] file, int entry, ushort tag, int samples, int value, int spill)
    {
        int next = Write(file, entry, tag, ShortType, (uint)samples, (uint)value);
        if (samples <= ShortSize)
        {
            for (int index = 0; index < samples; index++)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(entry + HeaderSize + (index * ShortSize)), (ushort)value);
            }

            return next;
        }

        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(entry + HeaderSize), (uint)spill);
        for (int index = 0; index < samples; index++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(spill + (index * ShortSize)), (ushort)value);
        }

        return next;
    }

    /// <summary>Writes one directory entry with an inline value.</summary>
    /// <param name="file">The file.</param>
    /// <param name="entry">The entry offset.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="type">The field type.</param>
    /// <param name="count">The value count.</param>
    /// <param name="value">The inline value.</param>
    /// <returns>The next entry offset.</returns>
    private static int Write(byte[] file, int entry, ushort tag, ushort type, uint count, uint value)
    {
        const int CountOffset = 4;
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(entry), tag);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(entry + ShortSize), type);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(entry + CountOffset), count);
        if (type == ShortType)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(entry + HeaderSize), (ushort)value);
        }
        else
        {
            BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(entry + HeaderSize), value);
        }

        return entry + EntrySize;
    }
}
