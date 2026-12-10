// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that the host reports the size of the first frame of an icon with several entries without decoding it, and that this is the frame it decodes first.</summary>
[NotInParallel]
public sealed class IcoFirstFrameSizeTests
{
    /// <summary>The size of the icon directory header.</summary>
    private const int HeaderSize = 6;

    /// <summary>The size of an icon directory entry.</summary>
    private const int EntrySize = 16;

    /// <summary>The offset of the type field of the header.</summary>
    private const int TypeOffset = 2;

    /// <summary>The offset of the entry count of the header.</summary>
    private const int CountOffset = 4;

    /// <summary>The offset of the payload length in an entry.</summary>
    private const int LengthOffset = 8;

    /// <summary>The offset of the payload position in an entry.</summary>
    private const int PositionOffset = 12;

    /// <summary>The bytes in a BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The resolution of the test images.</summary>
    private const double Dpi = 96;

    /// <summary>The side of the smaller image.</summary>
    private const int SmallSide = 2;

    /// <summary>The side of the larger image.</summary>
    private const int LargeSide = 4;

    /// <summary>The start of a BMP file, which is not an icon.</summary>
    private static readonly byte[] BmpBytes = [0x42, 0x4D, 0x00, 0x00];

    /// <summary>The size of the first frame is the size of the frame that the decoder returns first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstFrameSizeMatchesTheFirstDecodedFrame()
    {
        var decoder = new SkiaImageDecoder();
        var icon = BuildIcon(LargeSide, SmallSide);

        var reported = decoder.TryReadFirstFrameSize(icon, out var width, out var height);
        var first = decoder.DecodeFrames(icon, BitmapCreateOptions.None)[0];

        await Assert.That(reported).IsTrue();
        await Assert.That(width).IsEqualTo(first.PixelWidth);
        await Assert.That(height).IsEqualTo(first.PixelHeight);
    }

    /// <summary>The order of the entries in the directory does not change the reported frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectoryOrderDoesNotChangeTheFirstFrame()
    {
        var decoder = new SkiaImageDecoder();

        var ascending = decoder.TryReadFirstFrameSize(BuildIcon(SmallSide, LargeSide), out var ascendingWidth, out _);
        var descending = decoder.TryReadFirstFrameSize(BuildIcon(LargeSide, SmallSide), out var descendingWidth, out _);

        await Assert.That(ascending).IsTrue();
        await Assert.That(descending).IsTrue();
        await Assert.That(ascendingWidth).IsEqualTo(descendingWidth);
    }

    /// <summary>A container that is not an icon, or a damaged one, is declined.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OtherContainersAndDamagedIconsAreDeclined()
    {
        var decoder = new SkiaImageDecoder();
        var damaged = BuildIcon(SmallSide, LargeSide);
        BinaryPrimitives.WriteUInt32LittleEndian(damaged.AsSpan(HeaderSize + LengthOffset), uint.MaxValue);

        await Assert.That(decoder.TryReadFirstFrameSize(BmpBytes, out _, out _)).IsFalse();
        await Assert.That(decoder.TryReadFirstFrameSize(damaged, out _, out _)).IsFalse();
    }

    /// <summary>Builds an icon of PNG entries, one per side, whose directory states the side of its image.</summary>
    /// <param name="sides">The sides of the square images in directory order.</param>
    /// <returns>The icon.</returns>
    private static byte[] BuildIcon(params int[] sides)
    {
        var payloads = new byte[sides.Length][];
        var total = HeaderSize + (sides.Length * EntrySize);
        for (var i = 0; i < sides.Length; i++)
        {
            payloads[i] = EncodePng(sides[i]);
            total += payloads[i].Length;
        }

        var icon = new byte[total];
        icon[TypeOffset] = 1;
        icon[CountOffset] = (byte)sides.Length;
        var position = HeaderSize + (sides.Length * EntrySize);
        for (var i = 0; i < sides.Length; i++)
        {
            var entry = HeaderSize + (i * EntrySize);
            icon[entry] = (byte)sides[i];
            icon[entry + 1] = (byte)sides[i];
            BinaryPrimitives.WriteUInt32LittleEndian(icon.AsSpan(entry + LengthOffset), (uint)payloads[i].Length);
            BinaryPrimitives.WriteUInt32LittleEndian(icon.AsSpan(entry + PositionOffset), (uint)position);
            payloads[i].CopyTo(icon, position);
            position += payloads[i].Length;
        }

        return icon;
    }

    /// <summary>Encodes an opaque square image as an 8-bit RGBA PNG.</summary>
    /// <param name="side">The side in pixels.</param>
    /// <returns>The PNG file.</returns>
    private static byte[] EncodePng(int side)
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        var pixels = new byte[side * side * BytesPerPixel];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = byte.MaxValue;
        }

        PngBitmapEncoder encoder = new();
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(side, side, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, side * BytesPerPixel)));
        using MemoryStream stream = new();
        encoder.Save(stream);
        return stream.ToArray();
    }
}
