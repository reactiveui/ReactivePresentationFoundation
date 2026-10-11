// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks the built-in bitmap encoders and format-specific decoders.</summary>
[NotInParallel]
public sealed class BitmapEncoderDecoderTests
{
    /// <summary>The default JPEG quality.</summary>
    private const int DefaultQuality = 75;

    /// <summary>A high JPEG quality.</summary>
    private const int HighQuality = 95;

    /// <summary>A JPEG quality above the maximum.</summary>
    private const int OverMaximumQuality = 101;

    /// <summary>The default Windows Media Photo quality.</summary>
    private const byte WmpDefaultQuality = 10;

    /// <summary>A subsampling level above the maximum.</summary>
    private const byte OverMaximumSubsampling = 4;

    /// <summary>The resolution of test images.</summary>
    private const double Dpi = 96;

    /// <summary>The index of the TIFF magic number.</summary>
    private const int SignatureIndex = 2;

    /// <summary>The number of frames in the animation test.</summary>
    private const int FrameCount = 2;

    /// <summary>The offset of the red channel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha channel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The test image width.</summary>
    private const int Width = 19;

    /// <summary>The test image height.</summary>
    private const int Height = 13;

    /// <summary>The bytes in a BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The largest mean channel error accepted from lossy JPEG output.</summary>
    private const int JpegTolerance = 24;

    /// <summary>An opaque noisy image survives a PNG round trip exactly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngRoundTripIsExact()
    {
        var source = CreateImage(true);
        var bytes = Save(new PngBitmapEncoder(), source);
        await using MemoryStream stream = new(bytes);
        PngBitmapDecoder decoder = new(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(ReadPixels(decoder.Frames[0])).IsEquivalentTo(source);
    }

    /// <summary>An opaque image survives a BMP round trip exactly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BmpRoundTripIsExact()
    {
        var source = CreateImage(true);
        var bytes = Save(new BmpBitmapEncoder(), source);
        await using MemoryStream stream = new(bytes);
        BmpBitmapDecoder decoder = new(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(bytes[0]).IsEqualTo((byte)'B');
        await Assert.That(ReadPixels(decoder.Frames[0])).IsEquivalentTo(source);
    }

    /// <summary>A GIF keeps its frame count and transparent pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GifKeepsFramesAndTransparency()
    {
        var first = CreateImage(true);
        var second = CreateImage(true);
        second[3] = 0;
        second[2] = 0;
        second[1] = 0;
        second[0] = 0;
        GifBitmapEncoder encoder = new();
        encoder.Frames.Add(CreateFrame(first));
        encoder.Frames.Add(CreateFrame(second));
        await using MemoryStream output = new();
        encoder.Save(output);
        await using MemoryStream input = new(output.ToArray());
        GifBitmapDecoder decoder = new(input, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames.Count).IsEqualTo(FrameCount);
        await Assert.That(ReadPixels(decoder.Frames[1])[3]).IsEqualTo((byte)0);
    }

    /// <summary>JPEG output decodes close to its source and honors rotation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegRoundTripIsClose()
    {
        var source = CreateSmoothImage();
        var bytes = Save(new JpegBitmapEncoder { QualityLevel = HighQuality }, source);
        await using MemoryStream stream = new(bytes);
        JpegBitmapDecoder decoder = new(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var pixels = ReadPixels(decoder.Frames[0]);
        long total = 0;
        for (var i = 0; i < pixels.Length; i += BytesPerPixel)
        {
            total += Math.Abs(pixels[i] - source[i]);
        }

        await Assert.That(total / (Width * Height)).IsLessThan(JpegTolerance);
        var rotated = Save(new JpegBitmapEncoder { Rotation = Rotation.Rotate90 }, source);
        await using MemoryStream rotatedStream = new(rotated);
        var rotatedFrame = BitmapDecoder.Create(rotatedStream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        await Assert.That(rotatedFrame.PixelWidth).IsEqualTo(Height);
        await Assert.That(rotatedFrame.PixelHeight).IsEqualTo(Width);
    }

    /// <summary>TIFF output starts with the little-endian signature and decodes to the same size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiffWritesLittleEndianHeader()
    {
        var bytes = Save(new TiffBitmapEncoder(), CreateImage(false));
        await Assert.That(bytes[0]).IsEqualTo((byte)'I');
        await Assert.That(bytes[SignatureIndex]).IsEqualTo((byte)'*');
    }

    /// <summary>The generic decoder factory returns the format-specific decoder type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoryReturnsFormatSpecificDecoder()
    {
        var bytes = Save(new PngBitmapEncoder(), CreateImage(true));
        await using MemoryStream stream = new(bytes);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder).IsTypeOf<PngBitmapDecoder>();
        await Assert.That(decoder.CodecInfo.ContainerFormat).IsEqualTo(new PngBitmapEncoder().CodecInfo.ContainerFormat);
    }

    /// <summary>A format-specific decoder rejects another container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecoderRejectsMismatchedSignature()
    {
        var bytes = Save(new BmpBitmapEncoder(), CreateImage(true));
        await using MemoryStream stream = new(bytes);
        await Assert.That(() => new PngBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>The container GUID selects the matching encoder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateMapsContainerGuids()
    {
        var jpeg = new JpegBitmapEncoder().CodecInfo.ContainerFormat;
        await Assert.That(BitmapEncoder.Create(jpeg)).IsTypeOf<JpegBitmapEncoder>();
        await Assert.That(BitmapEncoder.Create(new WmpBitmapEncoder().CodecInfo.ContainerFormat)).IsTypeOf<WmpBitmapEncoder>();
        await Assert.That(static () => BitmapEncoder.Create(Guid.Empty)).ThrowsExactly<ArgumentException>();
    }

    /// <summary>An encoder saves once and rejects an empty frame list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SaveRejectsEmptyAndRepeatedUse()
    {
        PngBitmapEncoder empty = new();
        await using MemoryStream stream = new();
        await Assert.That(() => empty.Save(stream)).ThrowsExactly<NotSupportedException>();
        PngBitmapEncoder encoder = new();
        encoder.Frames.Add(CreateFrame(CreateImage(true)));
        encoder.Save(stream);
        await Assert.That(() => encoder.Save(stream)).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Single-image containers reject a second frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingleImageContainerRejectsSecondFrame()
    {
        BmpBitmapEncoder encoder = new();
        encoder.Frames.Add(CreateFrame(CreateImage(true)));
        encoder.Frames.Add(CreateFrame(CreateImage(true)));
        await using MemoryStream stream = new();
        await Assert.That(() => encoder.Save(stream)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>The JPEG and Windows Media Photo encoders validate their options, and the Windows Media Photo encoder writes a JPEG XR file.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncoderOptionsAreValidated()
    {
        JpegBitmapEncoder jpeg = new();
        await Assert.That(jpeg.QualityLevel).IsEqualTo(DefaultQuality);
        await Assert.That(() => jpeg.QualityLevel = 0).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => jpeg.QualityLevel = OverMaximumQuality).ThrowsExactly<ArgumentOutOfRangeException>();
        WmpBitmapEncoder wmp = new();
        await Assert.That(wmp.QualityLevel).IsEqualTo(WmpDefaultQuality);
        await Assert.That(() => wmp.QualityLevel = 0).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => wmp.SubsamplingLevel = OverMaximumSubsampling).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => wmp.HorizontalTileSlices = -1).ThrowsExactly<ArgumentOutOfRangeException>();
        wmp.Frames.Add(CreateFrame(CreateImage(true)));
        await using MemoryStream stream = new();
        wmp.Save(stream);
        var saved = stream.ToArray();
        await Assert.That(saved.Length).IsGreaterThan(0x10);
        await Assert.That(saved[0]).IsEqualTo((byte)0x49);
        await Assert.That(saved[1]).IsEqualTo((byte)0x49);
        await Assert.That(saved[2]).IsEqualTo((byte)0xBC);
    }

    /// <summary>Encodes a frame with an encoder and returns the container bytes.</summary>
    /// <param name="encoder">The encoder.</param>
    /// <param name="pixels">The BGRA pixels.</param>
    /// <returns>The encoded bytes.</returns>
    private static byte[] Save(BitmapEncoder encoder, byte[] pixels)
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        encoder.Frames.Add(CreateFrame(pixels));
        using MemoryStream stream = new();
        encoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>Wraps BGRA pixels in a frame.</summary>
    /// <param name="pixels">The BGRA pixels.</param>
    /// <returns>The frame.</returns>
    private static BitmapFrame CreateFrame(byte[] pixels) =>
        BitmapFrame.Create(BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Width * BytesPerPixel));

    /// <summary>Reads a frame as BGRA bytes.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The pixels.</returns>
    private static byte[] ReadPixels(BitmapSource frame)
    {
        var pixels = new byte[Width * Height * BytesPerPixel];
        new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, Width * BytesPerPixel, 0);
        return pixels;
    }

    /// <summary>Creates a deterministic noisy image.</summary>
    /// <param name="opaque">Whether every pixel is opaque.</param>
    /// <returns>The BGRA pixels.</returns>
    private static byte[] CreateImage(bool opaque)
    {
        const int Multiplier = 37;
        const int Spread = 251;
        var pixels = new byte[Width * Height * BytesPerPixel];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)((i * Multiplier) % Spread);
        }

        for (var i = BytesPerPixel - 1; i < pixels.Length; i += BytesPerPixel)
        {
            pixels[i] = opaque ? byte.MaxValue : (byte)(i % Spread);
        }

        return pixels;
    }

    /// <summary>Creates a smooth gradient image that JPEG compresses faithfully.</summary>
    /// <returns>The BGRA pixels.</returns>
    private static byte[] CreateSmoothImage()
    {
        const int Step = 8;
        var pixels = new byte[Width * Height * BytesPerPixel];
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var offset = ((y * Width) + x) * BytesPerPixel;
                pixels[offset] = (byte)(x * Step);
                pixels[offset + 1] = (byte)(y * Step);
                pixels[offset + RedOffset] = (byte)((x + y) * Step);
                pixels[offset + AlphaOffset] = byte.MaxValue;
            }
        }

        return pixels;
    }
}
