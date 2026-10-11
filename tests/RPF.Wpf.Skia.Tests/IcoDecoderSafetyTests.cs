// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that icon directory validation precedes image allocation.</summary>
public sealed class IcoDecoderSafetyTests
{
    /// <summary>A one-pixel red PNG embedded in an icon.</summary>
    private const string RedPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAANSURBVBhXY/jPwPAfAAUAAf+mXJtdAAAAAElFTkSuQmCC";

    /// <summary>Expected straight-alpha red pixels.</summary>
    private const string RedPixels = "0000FFFF";

    /// <summary>Decodes and exports the selected icon frame through the host interfaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstFrameCanBeDecodedAndExported()
    {
        const int HeaderSize = 6;
        const int EntrySize = 16;
        const int TypeOffset = 2;
        const int CountOffset = 4;
        const int LengthOffset = 8;
        const int PositionOffset = 12;
        byte[] payload = Convert.FromBase64String(RedPng);
        int payloadOffset = HeaderSize + EntrySize;
        byte[] bytes = new byte[payloadOffset + payload.Length];
        bytes[TypeOffset] = 1;
        bytes[CountOffset] = 1;
        bytes[HeaderSize] = 1;
        bytes[HeaderSize + 1] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(HeaderSize + LengthOffset), (uint)payload.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(HeaderSize + PositionOffset), (uint)payloadOffset);
        payload.CopyTo(bytes, payloadOffset);
        var decoder = new SkiaImageDecoder();
        byte[] pixels = decoder.DecodeBgra32(bytes, out int width, out int height);
        byte[] png = decoder.EncodePng(bytes);
        byte[] exportedPixels = decoder.DecodeBgra32(png, out int exportedWidth, out int exportedHeight);
        await Assert.That(width).IsEqualTo(1);
        await Assert.That(height).IsEqualTo(1);
        await Assert.That(exportedWidth).IsEqualTo(width);
        await Assert.That(exportedHeight).IsEqualTo(height);
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(RedPixels);
        await Assert.That(Convert.ToHexString(exportedPixels)).IsEqualTo(RedPixels);
    }

    /// <summary>Rejects invalid counts and encoded ranges.</summary>
    /// <param name="scenario">The malformed directory case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task InvalidDirectoryIsRejected(int scenario)
    {
        const int HeaderSize = 6;
        const int EntrySize = 16;
        const int TypeOffset = 2;
        const int CountOffset = 4;
        const int SizeOffset = 14;
        const int OffsetOffset = 18;
        const int MaximumEntriesPlusOne = 4097;
        const int InvalidLengthScenario = 2;
        const int InvalidOffsetScenario = 3;
        byte[] bytes = new byte[HeaderSize + EntrySize];
        bytes[TypeOffset] = 1;
        ushort count = scenario switch { 0 => 0, 1 => MaximumEntriesPlusOne, _ => 1 };
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(CountOffset), count);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(SizeOffset), scenario == InvalidLengthScenario ? uint.MaxValue : 1);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(OffsetOffset), scenario == InvalidOffsetScenario ? uint.MaxValue : HeaderSize + EntrySize);
        await Assert.That(() => IcoFrameDecoder.DecodeFrames(bytes)).ThrowsExactly<FormatException>();
    }

    /// <summary>Rejects excessive aggregate work even when several entries share a payload.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedPayloadsAreBoundedBeforeDecode()
    {
        const int HeaderSize = 6;
        const int EntrySize = 16;
        const int Count = 4;
        const int TypeOffset = 2;
        const int CountOffset = 4;
        const int LengthOffset = 8;
        const int PositionOffset = 12;
        const int PayloadLength = 17 * 1024 * 1024;
        const byte PngLead = 0x89;
        const int PngTypeOffset = 12;
        const int PngWidthOffset = 16;
        const int PngHeightOffset = 20;
        int payloadOffset = HeaderSize + (Count * EntrySize);
        byte[] bytes = new byte[payloadOffset + PayloadLength];
        bytes[TypeOffset] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(CountOffset), Count);
        for (int i = 0; i < Count; i++)
        {
            var entry = bytes.AsSpan(HeaderSize + (i * EntrySize), EntrySize);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[LengthOffset..], PayloadLength);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[PositionOffset..], (uint)payloadOffset);
        }

        var payload = bytes.AsSpan(payloadOffset);
        payload[0] = PngLead;
        "PNG\r\n\x1a\n"u8.CopyTo(payload[1..]);
        "IHDR"u8.CopyTo(payload[PngTypeOffset..]);
        BinaryPrimitives.WriteInt32BigEndian(payload[PngWidthOffset..], 1);
        BinaryPrimitives.WriteInt32BigEndian(payload[PngHeightOffset..], 1);
        await Assert.That(() => IcoFrameDecoder.DecodeFrames(bytes)).ThrowsExactly<FormatException>();
    }

    /// <summary>Reports unsupported multi-entry DIB ordering instead of returning a guessed order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnimplementedMultiEntryOrderingIsRejected()
    {
        const int HeaderSize = 6;
        const int EntrySize = 16;
        const int Count = 2;
        const int TypeOffset = 2;
        const int CountOffset = 4;
        const int LengthOffset = 8;
        const int PositionOffset = 12;
        const int DibHeaderSize = 40;
        const int DibWidthOffset = 4;
        const int DibHeightOffset = 8;
        const int DoubledHeight = 2;
        int payloadOffset = HeaderSize + (Count * EntrySize);
        byte[] bytes = new byte[payloadOffset + DibHeaderSize];
        bytes[TypeOffset] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(CountOffset), Count);
        for (int i = 0; i < Count; i++)
        {
            var entry = bytes.AsSpan(HeaderSize + (i * EntrySize), EntrySize);
            entry[0] = 1;
            entry[1] = 1;
            BinaryPrimitives.WriteUInt32LittleEndian(entry[LengthOffset..], DibHeaderSize);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[PositionOffset..], (uint)payloadOffset);
        }

        var payload = bytes.AsSpan(payloadOffset);
        BinaryPrimitives.WriteUInt32LittleEndian(payload, DibHeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(payload[DibWidthOffset..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(payload[DibHeightOffset..], DoubledHeight);
        await Assert.That(() => IcoFrameDecoder.DecodeFrames(bytes)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Rejects truncated or inconsistent RGB555 layouts before reading pixel rows.</summary>
    /// <param name="scenario">The malformed layout.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task InvalidRgb555LayoutIsRejected(int scenario)
    {
        const int HeaderSize = 40;
        const int WidthOffset = 4;
        const int HeightOffset = 8;
        const int PlanesOffset = 12;
        const int DepthOffset = 14;
        const int ColorsUsedOffset = 32;
        const int Depth = 16;
        const int CombinedHeight = 2;
        const int PaletteScenario = 1;
        const int PlanesScenario = 2;
        byte[] payload = new byte[HeaderSize];
        BinaryPrimitives.WriteUInt32LittleEndian(payload, HeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(WidthOffset), 1);
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(HeightOffset), CombinedHeight);
        BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(PlanesOffset), (ushort)(scenario == PlanesScenario ? 0 : 1));
        BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(DepthOffset), Depth);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(ColorsUsedOffset), scenario == PaletteScenario ? uint.MaxValue : 0);
        await Assert.That(() => IcoRgb555Decoder.Decode(payload, 1, 1, thumbnail: false)).ThrowsExactly<FormatException>();
    }

    /// <summary>Rejects larger equal-size groups with unverified directory metadata differences.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task MixedDirectoryKeysInLargeTieAreRejected()
    {
        const int HeaderSize = 6;
        const int EntrySize = 16;
        const int Count = 4;
        const int TypeOffset = 2;
        const int CountOffset = 4;
        const int DepthOffset = 6;
        const int LengthOffset = 8;
        const int PositionOffset = 12;
        const int AlternateDepth = 24;
        const int PngDepth = 32;
        byte[] payload = Convert.FromBase64String(RedPng);
        int payloadOffset = HeaderSize + (Count * EntrySize);
        byte[] bytes = new byte[payloadOffset + payload.Length];
        bytes[TypeOffset] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(CountOffset), Count);
        for (int i = 0; i < Count; i++)
        {
            var entry = bytes.AsSpan(HeaderSize + (i * EntrySize), EntrySize);
            entry[0] = 1;
            entry[1] = 1;
            BinaryPrimitives.WriteUInt16LittleEndian(entry[DepthOffset..], (ushort)(i == 0 ? AlternateDepth : PngDepth));
            BinaryPrimitives.WriteUInt32LittleEndian(entry[LengthOffset..], (uint)payload.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[PositionOffset..], (uint)payloadOffset);
        }

        payload.CopyTo(bytes, payloadOffset);
        await Assert.That(() => IcoFrameDecoder.DecodeFrames(bytes)).ThrowsExactly<NotSupportedException>();
    }
}
