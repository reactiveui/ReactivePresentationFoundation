// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks nested EXIF directory validation against WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class JpegNestedIfdContractTests
{
    /// <summary>Checks the cache-dependent handling of nested type-13 entries.</summary>
    /// <param name="tag">The tag containing the nested directory.</param>
    /// <param name="entryCount">The TIFF type-13 count.</param>
    /// <param name="childCount">The number of entries declared by the child directory.</param>
    /// <param name="bigEndian">Whether TIFF fields are big endian.</param>
    /// <param name="onDemand">Whether the image uses on-demand caching.</param>
    /// <param name="expected">Zero for a thumbnail, one for null, two for argument failure, three for format failure, four for overflow.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0xc001, 1, 0, false, false, 0)]
    [Arguments(0xc001, 1, 65_535, false, false, 2)]
    [Arguments(0xc001, 1, 65_535, true, false, 2)]
    [Arguments(0x0103, 1, 65_535, false, false, 2)]
    [Arguments(0x0201, 1, 65_535, true, false, 2)]
    [Arguments(0x0202, 1, 0, false, false, 3)]
    [Arguments(0xc001, 2, 0, true, false, 3)]
    [Arguments(0xc001, 0, 65_535, false, false, 0)]
    [Arguments(0x0103, 0, 0, false, false, 3)]
    [Arguments(0x0103, 0, 0, true, true, 0)]
    [Arguments(0xc001, 1, 65_535, false, true, 0)]
    [Arguments(0x0201, 1, 65_535, true, true, 1)]
    [Arguments(0xc001, 1_073_741_824, 0, true, false, 4)]
    [Arguments(0xc001, 1_073_741_824, 0, false, false, 0)]
    public async Task NestedDirectoryHandling(ushort tag, uint entryCount, ushort childCount, bool bigEndian, bool onDemand, int expected)
    {
        const int NullResult = 1;
        const int ArgumentFailure = 2;
        const int FormatFailure = 3;
        const int OverflowFailure = 4;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(BuildJpeg(tag, entryCount, childCount, bigEndian));
        var cache = onDemand ? BitmapCacheOption.OnDemand : BitmapCacheOption.OnLoad;
        if (expected == ArgumentFailure)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, cache)).ThrowsExactly<ArgumentException>();
            return;
        }

        if (expected == FormatFailure)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, cache)).ThrowsExactly<FileFormatException>();
            return;
        }

        if (expected == OverflowFailure)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, cache)).ThrowsExactly<OverflowException>();
            return;
        }

        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, cache);
        await Assert.That(decoder.Frames[0].Thumbnail is null).IsEqualTo(expected == NullResult);
    }

    /// <summary>Nested directories need complete entries but no trailing next-directory pointer.</summary>
    /// <param name="remaining">Bytes remaining at the child pointer.</param>
    /// <param name="count">The child entry count.</param>
    /// <param name="bigEndian">Whether TIFF values are big endian.</param>
    /// <param name="throws">Whether creation fails.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(2, 1, false, false)]
    [Arguments(3, 1, true, false)]
    [Arguments(4, 1, false, true)]
    [Arguments(13, 1, true, true)]
    [Arguments(14, 1, false, false)]
    [Arguments(25, 2, true, true)]
    [Arguments(26, 2, false, false)]
    public async Task NestedDirectoryTruncation(int remaining, ushort count, bool bigEndian, bool throws)
    {
        const int SegmentLengthOffset = 4;
        const int ExifLengthOverhead = 8;
        const int TiffStart = 12;
        const int UnknownEntryValue = 72;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildJpeg(0xc001, 1, 0, bigEndian);
        int tiffLength = BinaryPrimitives.ReadUInt16BigEndian(jpeg.AsSpan(SegmentLengthOffset)) - ExifLengthOverhead;
        int offset = tiffLength - remaining;
        Write32(jpeg.AsSpan(UnknownEntryValue), (uint)offset, bigEndian);
        Write16(jpeg.AsSpan(TiffStart + offset), count, bigEndian);
        await using var stream = new MemoryStream(jpeg);
        if (throws)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<ArgumentException>();
            return;
        }

        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder).IsNotNull();
    }

    /// <summary>WPF validates a malformed nested grandchild directory.</summary>
    /// <param name="bigEndian">Whether TIFF values are big endian.</param>
    /// <param name="malformed">Whether the grandchild has an oversized entry count.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task NestedGrandchildIsValidated(bool bigEndian, bool malformed)
    {
        const int TiffStart = 12;
        const int ChildEntry = 162;
        const int Grandchild = 220;
        const ushort IfdType = 13;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildJpeg(0xc001, 1, 1, bigEndian);
        WriteEntry(jpeg.AsSpan(TiffStart + ChildEntry), 0xc002, IfdType, 1, Grandchild, bigEndian);
        Write16(jpeg.AsSpan(TiffStart + Grandchild), malformed ? ushort.MaxValue : (ushort)0, bigEndian);
        await using var stream = new MemoryStream(jpeg);
        if (malformed)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<ArgumentException>();
            return;
        }

        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail).IsNotNull();
    }

    /// <summary>Unreadable or null nested pointers are ignored.</summary>
    /// <param name="offset">The nested directory offset.</param>
    /// <param name="bigEndian">Whether TIFF values are big endian.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(1, false)]
    [Arguments(1, true)]
    [Arguments(2, false)]
    [Arguments(3, false)]
    [Arguments(4, false)]
    [Arguments(5, false)]
    [Arguments(6, false)]
    [Arguments(7, false)]
    [Arguments(2, true)]
    [Arguments(3, true)]
    [Arguments(4, true)]
    [Arguments(5, true)]
    [Arguments(6, true)]
    [Arguments(7, true)]
    [Arguments(uint.MaxValue, true)]
    public async Task UnreadableNestedPointerIsIgnored(uint offset, bool bigEndian)
    {
        const int UnknownEntryValue = 72;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildJpeg(0xc001, 1, ushort.MaxValue, bigEndian);
        Write32(jpeg.AsSpan(UnknownEntryValue), offset, bigEndian);
        await using var stream = new MemoryStream(jpeg);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail).IsNotNull();
    }

    /// <summary>An earlier valid duplicate suppresses a later malformed nested field.</summary>
    /// <param name="malformedFirst">Whether the malformed field is first.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DuplicateCompressionSelectsFirstField(bool malformedFirst)
    {
        const int FirstEntry = 28;
        const int LastEntry = 64;
        const int EntrySize = 12;
        const ushort CompressionTag = 0x0103;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildJpeg(0xc001, 1, ushort.MaxValue, false);
        Write16(jpeg.AsSpan(LastEntry), CompressionTag, false);
        if (malformedFirst)
        {
            byte[] first = jpeg.AsSpan(FirstEntry, EntrySize).ToArray();
            jpeg.AsSpan(LastEntry, EntrySize).CopyTo(jpeg.AsSpan(FirstEntry));
            first.CopyTo(jpeg, LastEntry);
        }

        await using var stream = new MemoryStream(jpeg);
        if (malformedFirst)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<ArgumentException>();
            return;
        }

        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail).IsNotNull();
    }

    /// <summary>Malformed unrelated nested metadata is checked before a bad compression field.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task UnrelatedNestedFailurePrecedesScalarFailure()
    {
        const int CompressionType = 30;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildJpeg(0xc001, 1, ushort.MaxValue, false);
        Write16(jpeg.AsSpan(CompressionType), 1, false);
        await using var stream = new MemoryStream(jpeg);
        await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<ArgumentException>();
    }

    /// <summary>Malformed selected nested fields are validated even when other thumbnail fields are absent.</summary>
    /// <param name="tag">The nested field tag.</param>
    /// <param name="missing">The field to remove.</param>
    /// <param name="bigEndian">Whether TIFF values are big endian.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0x0103, 0x0201, false)]
    [Arguments(0x0103, 0x0202, true)]
    [Arguments(0x0201, 0x0103, false)]
    [Arguments(0x0201, 0x0202, true)]
    [Arguments(0x0202, 0x0103, true)]
    [Arguments(0x0202, 0x0201, false)]
    public async Task MalformedNestedFieldIsCheckedWhenAnotherFieldIsMissing(ushort tag, ushort missing, bool bigEndian)
    {
        const int IfdCount = 26;
        const int FirstEntry = 28;
        const int EntrySize = 12;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildJpeg(tag, 1, ushort.MaxValue, bigEndian);
        int count = bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(jpeg.AsSpan(IfdCount)) : BinaryPrimitives.ReadUInt16LittleEndian(jpeg.AsSpan(IfdCount));
        for (int i = 0; i < count; i++)
        {
            int entry = FirstEntry + (i * EntrySize);
            ushort current = bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(jpeg.AsSpan(entry)) : BinaryPrimitives.ReadUInt16LittleEndian(jpeg.AsSpan(entry));
            if (current == missing)
            {
                Write16(jpeg.AsSpan(entry), 0, bigEndian);
            }
        }

        await using var stream = new MemoryStream(jpeg);
        await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<ArgumentException>();
    }

    /// <summary>Checks the order in which nested sibling failures are reported.</summary>
    /// <param name="malformedFirst">Whether the malformed directory comes first.</param>
    /// <param name="bigEndian">Whether TIFF values are big endian.</param>
    /// <param name="reversedTags">Whether the directory entries are in descending tag order.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(true, false, false)]
    [Arguments(false, false, false)]
    [Arguments(true, true, false)]
    [Arguments(false, true, false)]
    [Arguments(true, false, true)]
    [Arguments(false, false, true)]
    [Arguments(true, true, true)]
    [Arguments(false, true, true)]
    public async Task NestedSiblingFailuresFollowTagOrder(bool malformedFirst, bool bigEndian, bool reversedTags)
    {
        const int TiffStart = 12;
        const int ChildEntry = 162;
        const int EntrySize = 12;
        const uint MalformedOffset = 220;
        const uint OtherOffset = 260;
        const ushort IfdType = 13;
        const ushort DirectoryEntries = 2;
        const int First = TiffStart + ChildEntry;
        const int Second = First + EntrySize;
        const ushort FirstTag = 0xc002;
        const ushort SecondTag = 0xc003;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildJpeg(0xc001, 1, DirectoryEntries, bigEndian);
        ushort firstTag = reversedTags ? SecondTag : FirstTag;
        ushort secondTag = reversedTags ? FirstTag : SecondTag;
        WriteEntry(jpeg.AsSpan(First), firstTag, IfdType, malformedFirst ? 1U : DirectoryEntries, malformedFirst ? MalformedOffset : OtherOffset, bigEndian);
        WriteEntry(jpeg.AsSpan(Second), secondTag, IfdType, malformedFirst ? DirectoryEntries : 1U, malformedFirst ? OtherOffset : MalformedOffset, bigEndian);
        Write16(jpeg.AsSpan(TiffStart + (int)MalformedOffset), ushort.MaxValue, bigEndian);
        await using var stream = new MemoryStream(jpeg);
        if (malformedFirst != reversedTags)
        {
            await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<ArgumentException>();
            return;
        }

        await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Distinct sibling fields may refer to the same child directory.</summary>
    /// <param name="bigEndian">Whether TIFF values are big endian.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SharedNestedDirectoryIsAllowed(bool bigEndian)
    {
        const int TiffStart = 12;
        const int ChildEntry = 162;
        const int EntrySize = 12;
        const int Grandchild = 220;
        const ushort IfdType = 13;
        const ushort DirectoryEntries = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildJpeg(0xc001, 1, DirectoryEntries, bigEndian);
        WriteEntry(jpeg.AsSpan(TiffStart + ChildEntry), 0xc002, IfdType, 1, Grandchild, bigEndian);
        WriteEntry(jpeg.AsSpan(TiffStart + ChildEntry + EntrySize), 0xc003, IfdType, 1, Grandchild, bigEndian);
        await using var stream = new MemoryStream(jpeg);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames[0].Thumbnail).IsNotNull();
    }

    /// <summary>Malformed selected nested metadata is checked before invalid other scalar fields.</summary>
    /// <param name="tag">The nested field tag.</param>
    /// <param name="badTypePosition">The invalid scalar type position.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0x0201, 30)]
    [Arguments(0x0202, 30)]
    [Arguments(0x0202, 42)]
    public async Task SelectedNestedFailurePrecedesOtherScalarFailure(ushort tag, int badTypePosition)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] jpeg = BuildJpeg(tag, 1, ushort.MaxValue, false);
        Write16(jpeg.AsSpan(badTypePosition), 1, false);
        await using var stream = new MemoryStream(jpeg);
        await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<ArgumentException>();
    }

#if !WPF_ORACLE
    /// <summary>A cyclic nested IFD fails without recursing indefinitely.</summary>
    /// <param name="mutual">Whether two directories refer to each other.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CyclicNestedDirectoryTerminates(bool mutual)
    {
        const int TiffStart = 12;
        const int ChildOffset = 160;
        const int ChildEntry = 162;
        const int Grandchild = 220;
        const int GrandchildEntry = 222;
        const ushort IfdType = 13;
        ImageServices.Decoder = new SkiaImageDecoder();
        byte[] jpeg = BuildJpeg(0xc001, 1, 1, false);
        WriteEntry(jpeg.AsSpan(TiffStart + ChildEntry), 0xc002, IfdType, 1, mutual ? (uint)Grandchild : ChildOffset, false);
        if (mutual)
        {
            Write16(jpeg.AsSpan(TiffStart + Grandchild), 1, false);
            WriteEntry(jpeg.AsSpan(TiffStart + GrandchildEntry), 0xc003, IfdType, 1, ChildOffset, false);
        }

        await using var stream = new MemoryStream(jpeg);
        await Assert.That(() => BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<FileFormatException>();
    }
#endif

    /// <summary>Creates a JPEG containing a type-13 IFD1 entry.</summary>
    /// <param name="tag">The type-13 entry's tag.</param>
    /// <param name="entryCount">The type-13 value count.</param>
    /// <param name="childCount">The nested directory's declared entry count.</param>
    /// <param name="bigEndian">Whether TIFF values are big endian.</param>
    /// <returns>The constructed JPEG.</returns>
    private static byte[] BuildJpeg(ushort tag, uint entryCount, ushort childCount, bool bigEndian)
    {
        const int HeaderSize = 512;
        const int TrailingPadding = 32;
        const int Ifd1Offset = 14;
        const int FirstEntry = 16;
        const int EntrySize = 12;
        const int ChildOffset = 160;
        const ushort CompressionTag = 0x0103;
        const ushort OffsetTag = 0x0201;
        const ushort LengthTag = 0x0202;
        const ushort ShortType = 3;
        const ushort LongType = 4;
        const ushort IfdType = 13;
        const int MagicOffset = 2;
        const int Ifd0PointerOffset = 4;
        const int Ifd1PointerOffset = 10;
        const ushort TiffMagic = 42;
        const uint Ifd0Offset = 8;
        const uint JpegCompression = 6;
        byte[] jpeg = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "exif-primary.jpg"));
        byte[] thumbnail = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "exif-thumb.jpg"));
        byte[] tiff = new byte[HeaderSize + thumbnail.Length + TrailingPadding];
        tiff[0] = (byte)(bigEndian ? 'M' : 'I');
        tiff[1] = tiff[0];
        Write16(tiff.AsSpan(MagicOffset), TiffMagic, bigEndian);
        Write32(tiff.AsSpan(Ifd0PointerOffset), Ifd0Offset, bigEndian);
        Write32(tiff.AsSpan(Ifd1PointerOffset), Ifd1Offset, bigEndian);
        int entry = FirstEntry;
        AddIfOther(tiff, ref entry, tag, CompressionTag, ShortType, JpegCompression, bigEndian);
        AddIfOther(tiff, ref entry, tag, OffsetTag, LongType, HeaderSize, bigEndian);
        AddIfOther(tiff, ref entry, tag, LengthTag, LongType, (uint)thumbnail.Length, bigEndian);
        WriteEntry(tiff.AsSpan(entry), tag, IfdType, entryCount, ChildOffset, bigEndian);
        entry += EntrySize;
        Write16(tiff.AsSpan(Ifd1Offset), (ushort)((entry - FirstEntry) / EntrySize), bigEndian);
        Write16(tiff.AsSpan(ChildOffset), childCount, bigEndian);
        thumbnail.CopyTo(tiff, HeaderSize);
        return InsertExif(jpeg, tiff);
    }

    /// <summary>Adds a normal thumbnail field when it is not the field under test.</summary>
    /// <param name="tiff">The TIFF bytes.</param>
    /// <param name="position">The next entry position.</param>
    /// <param name="testedTag">The field under test.</param>
    /// <param name="tag">The field to add.</param>
    /// <param name="type">The field type.</param>
    /// <param name="value">The field value.</param>
    /// <param name="bigEndian">Whether values are big endian.</param>
    private static void AddIfOther(byte[] tiff, ref int position, ushort testedTag, ushort tag, ushort type, uint value, bool bigEndian)
    {
        const int EntrySize = 12;
        if (testedTag == tag)
        {
            return;
        }

        WriteEntry(tiff.AsSpan(position), tag, type, 1, value, bigEndian);
        position += EntrySize;
    }

    /// <summary>Writes a TIFF entry.</summary>
    /// <param name="entry">The destination entry.</param>
    /// <param name="tag">The tag identifier.</param>
    /// <param name="type">The field type.</param>
    /// <param name="count">The value count.</param>
    /// <param name="value">The field value.</param>
    /// <param name="bigEndian">Whether values are big endian.</param>
    private static void WriteEntry(Span<byte> entry, ushort tag, ushort type, uint count, uint value, bool bigEndian)
    {
        const int TypeOffset = 2;
        const int CountOffset = 4;
        const int ValueOffset = 8;
        const ushort ShortType = 3;
        Write16(entry, tag, bigEndian);
        Write16(entry[TypeOffset..], type, bigEndian);
        Write32(entry[CountOffset..], count, bigEndian);
        if (type == ShortType)
        {
            Write16(entry[ValueOffset..], (ushort)value, bigEndian);
        }
        else
        {
            Write32(entry[ValueOffset..], value, bigEndian);
        }
    }

    /// <summary>Inserts a TIFF payload as a JPEG EXIF segment.</summary>
    /// <param name="jpeg">The original JPEG.</param>
    /// <param name="tiff">The TIFF payload.</param>
    /// <returns>The JPEG with an EXIF segment.</returns>
    private static byte[] InsertExif(byte[] jpeg, byte[] tiff)
    {
        const int MarkerSize = 2;
        const int LengthOffset = 4;
        const int SignatureOffset = 6;
        const int TiffOffset = 12;
        const int SegmentOverhead = 8;
        const int ExtraBytes = 10;
        byte[] result = new byte[jpeg.Length + ExtraBytes + tiff.Length];
        jpeg.AsSpan(0, MarkerSize).CopyTo(result);
        result[MarkerSize] = 0xff;
        result[MarkerSize + 1] = 0xe1;
        BinaryPrimitives.WriteUInt16BigEndian(result.AsSpan(LengthOffset), checked((ushort)(tiff.Length + SegmentOverhead)));
        "Exif\0\0"u8.CopyTo(result.AsSpan(SignatureOffset));
        tiff.CopyTo(result, TiffOffset);
        jpeg.AsSpan(MarkerSize).CopyTo(result.AsSpan(TiffOffset + tiff.Length));
        return result;
    }

    /// <summary>Writes a TIFF unsigned short.</summary>
    /// <param name="bytes">The destination.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="bigEndian">Whether the value is big endian.</param>
    private static void Write16(Span<byte> bytes, ushort value, bool bigEndian)
    {
        if (bigEndian)
        {
            BinaryPrimitives.WriteUInt16BigEndian(bytes, value);
        }
        else
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes, value);
        }
    }

    /// <summary>Writes a TIFF unsigned integer.</summary>
    /// <param name="bytes">The destination.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="bigEndian">Whether the value is big endian.</param>
    private static void Write32(Span<byte> bytes, uint value, bool bigEndian)
    {
        if (bigEndian)
        {
            BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        }
        else
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        }
    }
}
