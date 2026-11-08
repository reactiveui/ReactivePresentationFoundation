// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks default decoding of uncompressed 24-bit BMP files against WPF.</summary>
[NotInParallel]
public sealed class BmpNativePixelsContractTests
{
    /// <summary>WPF's logical top-down Bgr32 output for the fixture.</summary>
    private static readonly byte[] Expected = [1, 2, 3, 255, 4, 5, 6, 255, 7, 8, 9, 255, 11, 12, 13, 255, 14, 15, 16, 255, 17, 18, 19, 255];

    /// <summary>Checks native format, copying, cropping, cloning and encoded ownership.</summary>
    /// <param name="topDown">Whether the BMP stores rows from top to bottom.</param>
    /// <param name="image">Whether to load through BitmapImage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task DefaultBmpPixelsMatchWpf(bool topDown, bool image)
    {
        const int Width = 3;
        const int Height = 2;
        const int Stride = 12;
        const byte Marker = 77;
        const int CropWidth = 2;
        const int CropStride = 8;
        byte[] encoded = Fixture(topDown);
        BitmapSource bitmap;
        await using var stream = new MemoryStream(encoded);
        if (image)
        {
#if !WPF_ORACLE
            ImageServices.Decoder = new SkiaImageDecoder();
#endif
            var value = new BitmapImage();
            value.BeginInit();
            value.StreamSource = stream;
            value.CacheOption = BitmapCacheOption.OnLoad;
            value.EndInit();
            bitmap = value;
        }
        else
        {
#if WPF_ORACLE
            bitmap = new BmpBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
#else
            bitmap = new SkiaImageDecoder().Decode(encoded);
#endif
        }

        await Assert.That(bitmap.Format).IsEqualTo(PixelFormats.Bgr32);
        await Assert.That(bitmap.Palette).IsNull();
        await Assert.That(bitmap.PixelWidth).IsEqualTo(Width);
        await Assert.That(bitmap.PixelHeight).IsEqualTo(Height);
        byte[] actual = new byte[Stride * Height];
        bitmap.Clone().CopyPixels(actual, Stride, 0);
        await Assert.That(actual.SequenceEqual(Expected)).IsTrue();
        byte[] crop = new byte[16];
        Array.Fill(crop, Marker);
        bitmap.CopyPixels(new(1, 0, CropWidth, Height), crop, CropStride, 0);
        byte[] expectedCrop = [4, 5, 6, 255, 7, 8, 9, 255, 14, 15, 16, 255, 17, 18, 19, 255];
        await Assert.That(crop.SequenceEqual(expectedCrop)).IsTrue();
#if !WPF_ORACLE
        byte[] saved = bitmap.GetEncodedBytes();
        await Assert.That(saved.SequenceEqual(encoded)).IsTrue();
        saved[0] = 0;
        await Assert.That(bitmap.GetEncodedBytes().SequenceEqual(encoded)).IsTrue();
        byte[] display = new byte[Expected.Length];
        ((RPF.Presentation.IBgraBitmapPixels)bitmap).CopyBgra32Pixels(display);
        await Assert.That(display.SequenceEqual(Expected)).IsTrue();
#endif
    }

#if !WPF_ORACLE
    /// <summary>Both Skia drawing paths consume the decoded pixel snapshot.</summary>
    /// <param name="brush">Whether to render with an image brush.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BmpRendersThroughImageAndBrush(bool brush)
    {
        const int Width = 3;
        const int Height = 2;
        var source = new SkiaImageDecoder().Decode(Fixture(false));
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            if (brush)
            {
                context.DrawRectangle(new ImageBrush(source), null, new(0, 0, Width, Height));
            }
            else
            {
                context.DrawImage(source, new(0, 0, Width, Height));
            }
        }

        using var target = new SKBitmap(new SKImageInfo(Width, Height, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(target);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(target.GetPixelSpan().SequenceEqual(Expected)).IsTrue();
    }

    /// <summary>Unsupported or incomplete headers retain the encoded-only snapshot behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedHeadersDoNotExposePartialPixels()
    {
        const int Width = 3;
        const int Height = 2;
        const int Dpi = 96;
        const int DibField = 14;
        const int OffsetField = 10;
        const int CompressionField = 30;
        const int UnsupportedDibSize = 108;
        byte[] original = Fixture(false);
        var invalidOffset = (byte[])original.Clone();
        BinaryPrimitives.WriteUInt32LittleEndian(invalidOffset.AsSpan(OffsetField), uint.MaxValue);
        var unsupportedHeader = (byte[])original.Clone();
        BinaryPrimitives.WriteInt32LittleEndian(unsupportedHeader.AsSpan(DibField), UnsupportedDibSize);
        var compressed = (byte[])original.Clone();
        BinaryPrimitives.WriteInt32LittleEndian(compressed.AsSpan(CompressionField), 1);
        foreach (var variant in (byte[][])[original[..^1], invalidOffset, unsupportedHeader, compressed])
        {
            var bitmap = new BitmapSource(variant, Width, Height, Dpi, Dpi);
            await Assert.That(((RPF.Presentation.IBgraBitmapPixels)bitmap).HasBgra32Pixels).IsFalse();
            await Assert.That(bitmap.GetEncodedBytes().SequenceEqual(variant)).IsTrue();
        }
    }
#endif

    /// <summary>Creates a padded two-row bitmap with a gap before the pixel array.</summary>
    /// <param name="topDown">Whether to store rows top first.</param>
    /// <returns>The BMP bytes.</returns>
    private static byte[] Fixture(bool topDown)
    {
        const int Width = 3;
        const int Height = 2;
        const int Offset = 58;
        const int RowStride = 12;
        const int DibSize = 40;
        const int Bits = 24;
        const int SizeField = 2;
        const int OffsetField = 10;
        const int DibField = 14;
        const int WidthField = 18;
        const int HeightField = 22;
        const int PlanesField = 26;
        const int BitsField = 28;
        byte[] result = new byte[Offset + (Height * RowStride)];
        result[0] = (byte)'B';
        result[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(SizeField), result.Length);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(OffsetField), Offset);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(DibField), DibSize);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(WidthField), Width);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(HeightField), topDown ? -Height : Height);
        BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(PlanesField), 1);
        BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(BitsField), Bits);
        byte[] upper = [1, 2, 3, 4, 5, 6, 7, 8, 9, 55, 55, 55];
        byte[] lower = [11, 12, 13, 14, 15, 16, 17, 18, 19, 66, 66, 66];
        (topDown ? upper : lower).CopyTo(result, Offset);
        (topDown ? lower : upper).CopyTo(result, Offset + RowStride);
        return result;
    }
}
