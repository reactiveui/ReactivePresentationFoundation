// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Tests the decoding of cursor files and the rules that the macOS backend builds on them.</summary>
public sealed class CursorFileDecoderTests
{
    /// <summary>The size of the directory that starts a cursor file.</summary>
    private const int DirectorySize = 6;

    /// <summary>The blue value that a half transparent pixel of 50 premultiplied gets back.</summary>
    private const byte HalfBlue = 99;

    /// <summary>The green value that a half transparent pixel of 100 premultiplied gets back.</summary>
    private const byte HalfGreen = 199;

    /// <summary>The size of one directory entry.</summary>
    private const int EntrySize = 16;

    /// <summary>The size of the bitmap header.</summary>
    private const int HeaderSize = 40;

    /// <summary>The offset of the image in a file of one image.</summary>
    private const int ImageOffset = DirectorySize + EntrySize;

    /// <summary>The offset of the first byte after the bitmap header.</summary>
    private const int BodyOffset = ImageOffset + HeaderSize;

    /// <summary>The directory type of a cursor file.</summary>
    private const int CursorType = 2;

    /// <summary>The offset of the directory type.</summary>
    private const int TypeOffset = 2;

    /// <summary>The offset of the image count.</summary>
    private const int CountOffset = 4;

    /// <summary>The offset of the width in the directory entry.</summary>
    private const int EntryWidthOffset = 6;

    /// <summary>The offset of the height in the directory entry.</summary>
    private const int EntryHeightOffset = 7;

    /// <summary>The offset of the horizontal hot spot.</summary>
    private const int HotspotXOffset = 10;

    /// <summary>The offset of the vertical hot spot.</summary>
    private const int HotspotYOffset = 12;

    /// <summary>The offset of the image size in the directory entry.</summary>
    private const int EntrySizeOffset = 14;

    /// <summary>The offset of the image position in the directory entry.</summary>
    private const int EntryPositionOffset = 18;

    /// <summary>The offset of the width in the bitmap header.</summary>
    private const int HeaderWidthOffset = ImageOffset + 4;

    /// <summary>The offset of the height in the bitmap header.</summary>
    private const int HeaderHeightOffset = ImageOffset + 8;

    /// <summary>The offset of the plane count in the bitmap header.</summary>
    private const int HeaderPlanesOffset = ImageOffset + 12;

    /// <summary>The offset of the bit count in the bitmap header.</summary>
    private const int HeaderBitCountOffset = ImageOffset + 14;

    /// <summary>The offset of the colour count in the bitmap header.</summary>
    private const int HeaderColorsOffset = ImageOffset + 32;

    /// <summary>The bytes in one palette entry.</summary>
    private const int PaletteEntrySize = 4;

    /// <summary>The size of the header chunk of an animated cursor.</summary>
    private const int AnimationHeaderSize = 36;

    /// <summary>The bytes of a chunk header: the identifier and the size.</summary>
    private const int ChunkHeaderSize = 8;

    /// <summary>The flags of an animated cursor that holds icons and a sequence.</summary>
    private const int AnimationFlags = 3;

    /// <summary>The default rate of the animated cursor, in jiffies.</summary>
    private const int DefaultRate = 6;

    /// <summary>The longer rate of the animated cursor, in jiffies.</summary>
    private const int LongRate = 12;

    /// <summary>The time of the default rate in milliseconds.</summary>
    private const int DefaultDelay = 100;

    /// <summary>The time of the longer rate in milliseconds.</summary>
    private const int LongDelay = 200;

    /// <summary>The width of the wide images.</summary>
    private const int Wide = 2;

    /// <summary>The bit count of a true colour image without alpha.</summary>
    private const int TrueColor = 24;

    /// <summary>The bit count of an image with alpha.</summary>
    private const int Alpha32 = 32;

    /// <summary>The bit count of an image with a palette of 256 entries.</summary>
    private const int Indexed8 = 8;

    /// <summary>A 32 bit cursor keeps its straight alpha, flips to top-down order and reports its hot spot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecodesA32BitCursor()
    {
        byte[] bottomUp = [1, 2, 3, 255, 4, 5, 6, 128];
        byte[] topDown = [4, 5, 6, 128, 1, 2, 3, 255];
        byte[] mask = [0, 0, 0, 0, 0, 0, 0, 0];
        var file = BuildCursor(new(1, Wide, Alpha32, 1, 1), [], bottomUp, mask);

        var decoded = CursorFileDecoder.TryDecode(file, out var cursor);
        var frame = cursor.Frames[0];

        await Assert.That(decoded).IsTrue();
        await Assert.That(frame.Width).IsEqualTo(1);
        await Assert.That(frame.Height).IsEqualTo(Wide);
        await Assert.That(frame.HotspotX).IsEqualTo(1);
        await Assert.That(frame.HotspotY).IsEqualTo(1);
        await Assert.That(frame.Bgra.SequenceEqual(topDown)).IsTrue();
        await Assert.That(cursor.IsAnimated).IsFalse();
    }

    /// <summary>A 24 bit cursor takes its transparency from the AND mask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecodesA24BitCursorWithMask()
    {
        // One row of two pixels, three bytes each, padded to four bytes; the mask hides the second pixel.
        byte[] pixels = [10, 20, 30, 40, 50, 60, 0, 0];
        byte[] mask = [0x40, 0, 0, 0];
        byte[] expected = [10, 20, 30, 255, 40, 50, 60, 0];
        var file = BuildCursor(new(Wide, 1, TrueColor, 0, 0), [], pixels, mask);

        var decoded = CursorFileDecoder.TryDecode(file, out var cursor);

        await Assert.That(decoded).IsTrue();
        await Assert.That(cursor.Frames[0].Bgra.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>An 8 bit cursor reads its colour from the palette.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecodesAnEightBitPalette()
    {
        byte[] palette = [0, 0, 0, 0, 9, 8, 7, 0];
        byte[] pixels = [1, 0, 0, 0];
        byte[] mask = [0, 0, 0, 0];
        byte[] expected = [9, 8, 7, 255];
        var file = BuildCursor(new(1, 1, Indexed8, 0, 0), palette, pixels, mask);

        var decoded = CursorFileDecoder.TryDecode(file, out var cursor);

        await Assert.That(decoded).IsTrue();
        await Assert.That(cursor.Frames[0].Bgra.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>A one bit cursor uses a two entry palette.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecodesAOneBitCursor()
    {
        byte[] palette = [0, 0, 0, 0, 255, 255, 255, 0];
        byte[] pixels = [0x40, 0, 0, 0];
        byte[] mask = [0, 0, 0, 0];
        byte[] expected = [0, 0, 0, 255, 255, 255, 255, 255];
        var file = BuildCursor(new(Wide, 1, 1, 0, 0), palette, pixels, mask);

        var decoded = CursorFileDecoder.TryDecode(file, out var cursor);

        await Assert.That(decoded).IsTrue();
        await Assert.That(cursor.Frames[0].Bgra.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Data that is no cursor file is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsInvalidData()
    {
        byte[] pixels = [1, 2, 3, 4];
        byte[] mask = [0, 0, 0, 0];
        byte[] garbage = [1, 2, 3];
        var file = BuildCursor(new(1, 1, Alpha32, 0, 0), [], pixels, mask);
        var truncated = file.AsSpan(0, file.Length - TrueColor).ToArray();

        await Assert.That(CursorFileDecoder.TryDecode([], out _)).IsFalse();
        await Assert.That(CursorFileDecoder.TryDecode(new byte[HeaderSize], out _)).IsFalse();
        await Assert.That(CursorFileDecoder.TryDecode(truncated, out _)).IsFalse();
        await Assert.That(MacCursorRules.TryDecodeCustom([], out _)).IsFalse();
        await Assert.That(MacCursorRules.TryDecodeCustom(garbage, out _)).IsFalse();
    }

    /// <summary>A file with several sizes gives the one closest to the preferred side.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChoosesTheClosestSize()
    {
        byte[] smallPixels = [1, 1, 1, 255];
        byte[] widePixels = new byte[Wide * Wide * PaletteEntrySize];
        byte[] smallMask = [0, 0, 0, 0];
        byte[] wideMask = [0, 0, 0, 0, 0, 0, 0, 0];
        var small = BuildCursor(new(1, 1, Alpha32, 0, 0), [], smallPixels, smallMask);
        var wide = BuildCursor(new(Wide, Wide, Alpha32, 0, 0), [], widePixels, wideMask);

        var decoded = CursorFileDecoder.TryDecode(Combine(small, wide), out var cursor, Wide);

        await Assert.That(decoded).IsTrue();
        await Assert.That(cursor.Frames[0].Width).IsEqualTo(Wide);
    }

    /// <summary>An animated cursor reads its frames, its sequence and its rates, and converts jiffies to milliseconds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecodesAnAnimatedCursor()
    {
        byte[] firstPixels = [1, 1, 1, 255];
        byte[] secondPixels = [2, 2, 2, 255];
        byte[] mask = [0, 0, 0, 0];
        byte[][] frames =
        [
            BuildCursor(new(1, 1, Alpha32, 0, 0), [], firstPixels, mask),
            BuildCursor(new(1, 1, Alpha32, 0, 0), [], secondPixels, mask),
        ];
        int[] sequence = [1, 0];
        int[] rates = [DefaultRate, LongRate];
        var file = BuildAnimated(frames, sequence, rates);

        var decoded = CursorFileDecoder.TryDecode(file, out var cursor);

        await Assert.That(decoded).IsTrue();
        await Assert.That(cursor.IsAnimated).IsTrue();
        await Assert.That(cursor.Frames.Length).IsEqualTo(Wide);
        await Assert.That(cursor.Sequence.SequenceEqual(sequence)).IsTrue();
        await Assert.That(cursor.DelaysMilliseconds[0]).IsEqualTo(DefaultDelay);
        await Assert.That(cursor.DelaysMilliseconds[1]).IsEqualTo(LongDelay);
    }

    /// <summary>The hot spot is clamped into the image, and the step wraps around.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MacRulesClampTheHotspotAndWrapTheStep()
    {
        const int Width = 4;
        const int Height = 3;
        const int Outside = 9;
        const int Above = -2;
        const int Steps = 3;
        var frame = new CursorFrame(Width, Height, Outside, Above, new byte[Width * Height * PaletteEntrySize]);

        await Assert.That(MacCursorRules.Hotspot(frame)).IsEqualTo((Width - 1, 0));
        await Assert.That(MacCursorRules.NextStep(0, Steps)).IsEqualTo(1);
        await Assert.That(MacCursorRules.NextStep(Steps - 1, Steps)).IsEqualTo(0);
        await Assert.That(MacCursorRules.NextStep(Steps, 1)).IsEqualTo(0);
    }

    /// <summary>Unpremultiply undoes Premultiply for opaque pixels and keeps zero alpha at zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnpremultiplyUndoesPremultiply()
    {
        byte[] opaquePixel = [10, 20, 30, 255];
        byte[] halfPixel = [50, 100, 0, 128];
        byte[] clearPixel = [5, 5, 5, 0];
        byte[] clearExpected = [0, 0, 0, 0];

        var opaque = MacPixels.Unpremultiply(MacPixels.Premultiply(opaquePixel));
        var half = MacPixels.Unpremultiply(halfPixel);
        var clear = MacPixels.Unpremultiply(clearPixel);

        await Assert.That(opaque.SequenceEqual(opaquePixel)).IsTrue();
        await Assert.That(half[0]).IsEqualTo(HalfBlue);
        await Assert.That(half[1]).IsEqualTo(HalfGreen);
        await Assert.That(clear.SequenceEqual(clearExpected)).IsTrue();
    }

    /// <summary>Builds a cursor file of one image.</summary>
    /// <param name="shape">The size, depth and hot spot of the image.</param>
    /// <param name="palette">The colour table.</param>
    /// <param name="pixels">The pixel rows, bottom row first.</param>
    /// <param name="mask">The AND mask rows, bottom row first.</param>
    /// <returns>The file.</returns>
    private static byte[] BuildCursor(ImageShape shape, byte[] palette, byte[] pixels, byte[] mask)
    {
        var size = HeaderSize + palette.Length + pixels.Length + mask.Length;
        var file = new byte[ImageOffset + size];
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(TypeOffset), CursorType);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(CountOffset), 1);
        file[EntryWidthOffset] = (byte)shape.Width;
        file[EntryHeightOffset] = (byte)shape.Height;
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(HotspotXOffset), (ushort)shape.HotspotX);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(HotspotYOffset), (ushort)shape.HotspotY);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(EntrySizeOffset), size);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(EntryPositionOffset), ImageOffset);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(ImageOffset), HeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(HeaderWidthOffset), shape.Width);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(HeaderHeightOffset), shape.Height * Wide);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(HeaderPlanesOffset), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(HeaderBitCountOffset), (ushort)shape.Bits);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(HeaderColorsOffset), shape.Bits <= Indexed8 ? palette.Length / PaletteEntrySize : 0);
        palette.CopyTo(file, BodyOffset);
        pixels.CopyTo(file, BodyOffset + palette.Length);
        mask.CopyTo(file, BodyOffset + palette.Length + pixels.Length);
        return file;
    }

    /// <summary>Joins two single image files into one directory with two entries.</summary>
    /// <param name="first">The first file.</param>
    /// <param name="second">The second file.</param>
    /// <returns>The joined file.</returns>
    private static byte[] Combine(byte[] first, byte[] second)
    {
        var firstImage = first.AsSpan(ImageOffset);
        var secondImage = second.AsSpan(ImageOffset);
        const int imagesOffset = DirectorySize + (Wide * EntrySize);
        var file = new byte[imagesOffset + firstImage.Length + secondImage.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(TypeOffset), CursorType);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(CountOffset), Wide);
        first.AsSpan(DirectorySize, EntrySize).CopyTo(file.AsSpan(DirectorySize));
        second.AsSpan(DirectorySize, EntrySize).CopyTo(file.AsSpan(DirectorySize + EntrySize));
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(EntryPositionOffset), imagesOffset);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(EntryPositionOffset + EntrySize), imagesOffset + firstImage.Length);
        firstImage.CopyTo(file.AsSpan(imagesOffset));
        secondImage.CopyTo(file.AsSpan(imagesOffset + firstImage.Length));
        return file;
    }

    /// <summary>Builds an animated cursor file.</summary>
    /// <param name="frames">The frame files.</param>
    /// <param name="sequence">The sequence of frame numbers.</param>
    /// <param name="rates">The rate of each step in jiffies.</param>
    /// <returns>The file.</returns>
    private static byte[] BuildAnimated(byte[][] frames, int[] sequence, int[] rates)
    {
        using MemoryStream stream = new();
        using BinaryWriter writer = new(stream);
        writer.Write("RIFF"u8);
        writer.Write(0);
        writer.Write("ACON"u8);
        writer.Write("anih"u8);
        writer.Write(AnimationHeaderSize);
        writer.Write(AnimationHeaderSize);
        writer.Write(frames.Length);
        writer.Write(sequence.Length);

        // The size of the images, the colour depth and the planes are not used.
        for (var unused = 0; unused < PaletteEntrySize; unused++)
        {
            writer.Write(0);
        }

        writer.Write(DefaultRate);
        writer.Write(AnimationFlags);
        WriteList(writer, "rate"u8, rates);
        WriteList(writer, "seq "u8, sequence);
        var listSize = PaletteEntrySize;
        foreach (var frame in frames)
        {
            listSize += ChunkHeaderSize + frame.Length;
        }

        writer.Write("LIST"u8);
        writer.Write(listSize);
        writer.Write("fram"u8);
        foreach (var frame in frames)
        {
            writer.Write("icon"u8);
            writer.Write(frame.Length);
            writer.Write(frame);
        }

        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>Writes a chunk of integers.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="id">The four letters of the chunk.</param>
    /// <param name="values">The integers.</param>
    private static void WriteList(BinaryWriter writer, ReadOnlySpan<byte> id, int[] values)
    {
        writer.Write(id);
        writer.Write(values.Length * PaletteEntrySize);
        foreach (var value in values)
        {
            writer.Write(value);
        }
    }

    /// <summary>Describes the image of a test cursor.</summary>
    /// <param name="Width">The width in pixels.</param>
    /// <param name="Height">The height in pixels.</param>
    /// <param name="Bits">The bits per pixel.</param>
    /// <param name="HotspotX">The horizontal hot spot.</param>
    /// <param name="HotspotY">The vertical hot spot.</param>
    private readonly record struct ImageShape(int Width, int Height, int Bits, int HotspotX, int HotspotY);
}
