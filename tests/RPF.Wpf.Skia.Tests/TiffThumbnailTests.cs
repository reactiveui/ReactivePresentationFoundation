// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that a decoded TIFF frame exposes the thumbnail directory (the sub-directory of tag 330) as its <see cref="BitmapFrame.Thumbnail"/>.</summary>
[NotInParallel]
public sealed class TiffThumbnailTests
{
    /// <summary>The width of the main image.</summary>
    private const int Width = 6;

    /// <summary>The height of the main image.</summary>
    private const int Height = 4;

    /// <summary>The width of the thumbnail.</summary>
    private const int ThumbnailWidth = 3;

    /// <summary>The height of the thumbnail.</summary>
    private const int ThumbnailHeight = 2;

    /// <summary>The bytes in a BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The resolution of the test images.</summary>
    private const double Dpi = 96;

    /// <summary>The tag of the sub-directory offsets.</summary>
    private const ushort SubDirectoriesTag = 330;

    /// <summary>The size of a directory entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The offset of the value field of a directory entry.</summary>
    private const int ValueOffset = 8;

    /// <summary>The offset of the first directory in the header.</summary>
    private const int FirstDirectoryField = 4;

    /// <summary>The size of the entry count of a directory.</summary>
    private const int CountSize = 2;

    /// <summary>An offset that is far outside every test file.</summary>
    private const uint FarOffset = 0x7FFF_0000;

    /// <summary>The first color byte of the thumbnail pixels.</summary>
    private const int ThumbnailSeed = 40;

    /// <summary>The first color byte of the main image pixels.</summary>
    private const int MainSeed = 7;

    /// <summary>The number of frames of the two-frame file.</summary>
    private const int TwoFrames = 2;

    /// <summary>The thumbnail pixels: opaque, one value per byte.</summary>
    private static readonly byte[] ThumbnailPixels = CreatePixels(ThumbnailWidth, ThumbnailHeight, ThumbnailSeed);

    /// <summary>A thumbnail written by the encoder is read back with its size and pixels, and is frozen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedThumbnailIsReadBack()
    {
        var bytes = Encode(withThumbnailOnFirst: true, withThumbnailOnSecond: false);

        await using MemoryStream stream = new(bytes);
        var frames = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
        var thumbnail = frames[0].Thumbnail;

        await Assert.That(thumbnail).IsNotNull();
        await Assert.That(thumbnail!.IsFrozen).IsTrue();
        await Assert.That(thumbnail.PixelWidth).IsEqualTo(ThumbnailWidth);
        await Assert.That(thumbnail.PixelHeight).IsEqualTo(ThumbnailHeight);
        await Assert.That(Copy(thumbnail)).IsEquivalentTo(ThumbnailPixels);
    }

    /// <summary>A frame without a thumbnail directory has no thumbnail, and each frame answers for its own directory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbnailBelongsToItsOwnFrame()
    {
        var onSecond = Encode(withThumbnailOnFirst: false, withThumbnailOnSecond: true);
        var onNeither = Encode(withThumbnailOnFirst: false, withThumbnailOnSecond: false);

        await using MemoryStream secondStream = new(onSecond);
        var second = BitmapDecoder.Create(secondStream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
        await using MemoryStream noneStream = new(onNeither);
        var none = BitmapDecoder.Create(noneStream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;

        await Assert.That(second.Count).IsEqualTo(TwoFrames);
        await Assert.That(second[0].Thumbnail).IsNull();
        await Assert.That(second[1].Thumbnail).IsNotNull();
        await Assert.That(none[0].Thumbnail).IsNull();
        await Assert.That(none[1].Thumbnail).IsNull();
    }

    /// <summary>A thumbnail pointer outside the file leaves the frame without a thumbnail and does not fail the decoder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerOutsideTheFileGivesNoThumbnail()
    {
        var bytes = Encode(withThumbnailOnFirst: true, withThumbnailOnSecond: false);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(FindSubDirectoryPointer(bytes)), FarOffset);

        await using MemoryStream stream = new(bytes);
        var frames = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;

        await Assert.That(frames[0].Thumbnail).IsNull();
        await Assert.That(frames[0].PixelWidth).IsEqualTo(Width);
    }

    /// <summary>The thumbnail is created once for the frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbnailIsCachedPerFrame()
    {
        var bytes = Encode(withThumbnailOnFirst: true, withThumbnailOnSecond: false);

        await using MemoryStream stream = new(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];

        await Assert.That(frame.Thumbnail).IsSameReferenceAs(frame.Thumbnail);
    }

    /// <summary>Encodes two frames, optionally with thumbnails, with the built-in TIFF encoder.</summary>
    /// <param name="withThumbnailOnFirst">Whether the first frame has a thumbnail.</param>
    /// <param name="withThumbnailOnSecond">Whether the second frame has a thumbnail.</param>
    /// <returns>The TIFF file.</returns>
    private static byte[] Encode(bool withThumbnailOnFirst, bool withThumbnailOnSecond)
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        TiffBitmapEncoder encoder = new();
        encoder.Frames.Add(CreateFrame(withThumbnailOnFirst));
        encoder.Frames.Add(CreateFrame(withThumbnailOnSecond));
        using MemoryStream stream = new();
        encoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>Creates a frame of the main image with an optional thumbnail.</summary>
    /// <param name="withThumbnail">Whether the frame has a thumbnail.</param>
    /// <returns>The frame.</returns>
    private static BitmapFrame CreateFrame(bool withThumbnail)
    {
        var main = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, CreatePixels(Width, Height, MainSeed), Width * BytesPerPixel);
        if (!withThumbnail)
        {
            return BitmapFrame.Create(main);
        }

        var thumbnail = BitmapSource.Create(ThumbnailWidth, ThumbnailHeight, Dpi, Dpi, PixelFormats.Bgra32, null, ThumbnailPixels, ThumbnailWidth * BytesPerPixel);
        return BitmapFrame.Create(main, thumbnail);
    }

    /// <summary>Creates opaque BGRA pixels.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="seed">The value of the first color byte.</param>
    /// <returns>The pixels.</returns>
    private static byte[] CreatePixels(int width, int height, int seed)
    {
        const int Step = 13;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        var pixels = new byte[width * height * BytesPerPixel];
        for (var i = 0; i < pixels.Length; i += BytesPerPixel)
        {
            pixels[i] = (byte)(seed + (i * Step));
            pixels[i + 1] = (byte)(seed + 1 + (i * Step));
            pixels[i + RedOffset] = (byte)(seed + RedOffset + (i * Step));
            pixels[i + AlphaOffset] = byte.MaxValue;
        }

        return pixels;
    }

    /// <summary>Copies the pixels of a bitmap.</summary>
    /// <param name="source">The bitmap.</param>
    /// <returns>The pixels in the format of the bitmap.</returns>
    private static byte[] Copy(BitmapSource source)
    {
        var pixels = new byte[source.PixelHeight * source.PixelWidth * BytesPerPixel];
        source.CopyPixels(pixels, source.PixelWidth * BytesPerPixel, 0);
        return pixels;
    }

    /// <summary>Finds the position of the value of the sub-directory entry of the first directory of a little-endian file.</summary>
    /// <param name="bytes">The TIFF file.</param>
    /// <returns>The offset of the four value bytes.</returns>
    private static int FindSubDirectoryPointer(byte[] bytes)
    {
        var directory = (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(FirstDirectoryField));
        int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(directory));
        for (var index = 0; index < count; index++)
        {
            var entry = directory + CountSize + (index * EntrySize);
            if (BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(entry)) == SubDirectoriesTag)
            {
                return entry + ValueOffset;
            }
        }

        throw new InvalidOperationException("The first directory has no sub-directory entry.");
    }
}
