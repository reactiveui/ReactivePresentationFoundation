// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks raw multi-image GIF snapshots against WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class GifMultiFrameContractTests
{
    /// <summary>A 2x1 logical screen with three independent 1x1 image rectangles.</summary>
    private const string Gif = "R0lGODlhAgABAIAAAP8AAAAA/yH5BAQAAAAALAAAAAABAAEAAAICRAEAIfkECQAAAAAsAQAAAAEAAQAAAgJMAQAh+QQBAAAAACwAAAAAAQABAAACAkQBADs=";

    /// <summary>WPF retains palette transparency until another graphics control extension replaces it.</summary>
    /// <param name="encoded">The animated GIF fixture.</param>
    /// <param name="alpha0">The expected alpha for palette index zero in later frames.</param>
    /// <param name="alpha1">The expected alpha for palette index one in later frames.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("R0lGODlhAwACAIAAAP8AAAAA/yH5BAEAAAAALAEAAAABAAEAAAICRAEALAAAAQABAAEAAAICRAEALAAAAAACAAEAgAD/AP//AAICBAoAOw==", 0, 255)]
    [Arguments("R0lGODlhAwACAIAAAP8AAAAA/yH5BAEAAAAALAEAAAABAAEAAAICRAEAIfkEAAAAAAAsAAABAAEAAQAAAgJEAQAsAAAAAAIAAQCAAP8A//8AAgIECgA7", 255, 255)]
    [Arguments("R0lGODlhAwACAIAAAP8AAAAA/yH5BAEAAAAALAEAAAABAAEAAAICRAEAIfkEAQAAAQAsAAABAAEAAQAAAgJEAQAsAAAAAAIAAQCAAP8A//8AAgIECgA7", 255, 0)]
    public async Task PaletteTransparencyPersistsUntilReplaced(string encoded, int alpha0, int alpha1)
    {
        const int Last = 2;
        byte[] bytes = Convert.FromBase64String(encoded);
        await using var stream = new MemoryStream(bytes);
#if WPF_ORACLE
        var frames = new GifBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
#else
        var frames = ((IImageFrameDecoder)new SkiaImageDecoder()).DecodeFrames(bytes, BitmapCreateOptions.None);
#endif
        byte firstAlpha = frames[0].Palette!.Colors[0].A;
        byte secondAlpha0 = frames[1].Palette!.Colors[0].A;
        byte secondAlpha1 = frames[1].Palette!.Colors[1].A;
        Color lastColor0 = frames[Last].Palette!.Colors[0];
        Color lastColor1 = frames[Last].Palette!.Colors[1];
        await Assert.That(firstAlpha).IsEqualTo((byte)0);
        await Assert.That(secondAlpha0).IsEqualTo((byte)alpha0);
        await Assert.That(secondAlpha1).IsEqualTo((byte)alpha1);
        await Assert.That(lastColor0).IsEqualTo(Color.FromArgb((byte)alpha0, 0, byte.MaxValue, 0));
        await Assert.That(lastColor1).IsEqualTo(Color.FromArgb((byte)alpha1, byte.MaxValue, byte.MaxValue, 0));
    }

    /// <summary>Each decoded image retains its raw index, palette and frozen state.</summary>
    /// <param name="preserve">Whether to preserve the native pixel format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DecodesRawFrameRectanglesAndPalettes(bool preserve)
    {
        const int ExpectedCount = 3;
        const int TransparentFrame = 2;
        byte[] bytes = Convert.FromBase64String(Gif);
        var options = preserve ? BitmapCreateOptions.PreservePixelFormat : BitmapCreateOptions.None;
        await using var stream = new MemoryStream(bytes);
#if WPF_ORACLE
        var decoder = new GifBitmapDecoder(stream, options, BitmapCacheOption.OnLoad);
        var frames = decoder.Frames;
#else
        var frames = ((IImageFrameDecoder)new SkiaImageDecoder()).DecodeFrames(bytes, options);
#endif
        var indices = new byte[ExpectedCount];
        var colors = new Color[ExpectedCount];
        bool validShape = frames.Count == ExpectedCount;
        for (int i = 0; i < frames.Count; i++)
        {
            BitmapSource frame = frames[i];
            byte[] pixel = new byte[1];
            frame.CopyPixels(pixel, 1, 0);
            indices[i] = pixel[0];
            colors[i] = frame.Palette!.Colors[0];
            validShape &= frame.PixelWidth == 1 && frame.PixelHeight == 1 && frame.Format == PixelFormats.Indexed8 && frame.IsFrozen;
        }

        await Assert.That(validShape).IsTrue();
        await Assert.That(Convert.ToHexString(indices)).IsEqualTo("000100");
        await Assert.That(colors[0]).IsEqualTo(Color.FromArgb(byte.MaxValue, byte.MaxValue, 0, 0));
        await Assert.That(colors[1]).IsEqualTo(Color.FromArgb(0, byte.MaxValue, 0, 0));
        await Assert.That(colors[TransparentFrame]).IsEqualTo(Color.FromArgb(0, byte.MaxValue, 0, 0));
    }

    /// <summary>Accepts a GIF ending after a complete image or extension without a trailer.</summary>
    /// <param name="length">The number of bytes to retain.</param>
    /// <param name="expectedCount">The number of complete frames.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(42, 1)]
    [Arguments(50, 1)]
    [Arguments(65, 2)]
    [Arguments(73, 2)]
    [Arguments(88, 3)]
    public async Task MissingTrailerAfterCompleteBlockPreservesFrames(int length, int expectedCount)
    {
        const int HexCharsPerByte = 2;
        byte[] bytes = Convert.FromBase64String(Gif)[..length];
        await using var stream = new MemoryStream(bytes);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var frames = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
        await Assert.That(frames.Count).IsEqualTo(expectedCount);
        byte[] indices = new byte[expectedCount];
        for (int i = 0; i < expectedCount; i++)
        {
            byte[] pixel = new byte[1];
            frames[i].CopyPixels(pixel, 1, 0);
            indices[i] = pixel[0];
        }

        await Assert.That(Convert.ToHexString(indices)).IsEqualTo("000100"[..(expectedCount * HexCharsPerByte)]);
    }

    /// <summary>Incomplete image data leaves unfilled pixels at palette index zero.</summary>
    /// <param name="length">The number of bytes retained from the fixture.</param>
    /// <param name="expected">The expected frame indices.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(38, "00")]
    [Arguments(39, "00")]
    [Arguments(40, "00")]
    [Arguments(41, "00")]
    [Arguments(61, "0000")]
    [Arguments(62, "0000")]
    [Arguments(63, "0000")]
    [Arguments(64, "0001")]
    public async Task TruncatedImageDataKeepsAvailableFrames(int length, string expected)
    {
        byte[] bytes = Convert.FromBase64String(Gif)[..length];
        await using var stream = new MemoryStream(bytes);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var frames = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
        byte[] indices = new byte[frames.Count];
        for (int i = 0; i < frames.Count; i++)
        {
            byte[] pixel = new byte[1];
            frames[i].CopyPixels(pixel, 1, 0);
            indices[i] = pixel[0];
        }

        await Assert.That(Convert.ToHexString(indices)).IsEqualTo(expected);
    }

    /// <summary>An early LZW end code preserves decoded pixels and initializes the remainder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EarlyEndCodeLeavesRemainingPixelsAtIndexZero()
    {
        const int WidthOffset = 32;
        const int ImageDataOffset = 37;
        const int CompleteFrameLength = 42;
        const int Width = 2;
        const int CompressedDataOffset = 2;
        byte[] bytes = Convert.FromBase64String(Gif)[..CompleteFrameLength];
        bytes[WidthOffset] = Width;
        bytes[ImageDataOffset + CompressedDataOffset] = 0x4c;
        await using var stream = new MemoryStream(bytes);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        byte[] pixels = new byte[Width];
        frame.CopyPixels(pixels, Width, 0);
        await Assert.That(frame.PixelWidth).IsEqualTo(Width);
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo("0100");
    }
}
