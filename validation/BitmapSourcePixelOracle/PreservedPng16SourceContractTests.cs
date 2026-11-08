// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks preserved sixteen-bit PNG native source samples against WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class PreservedPng16SourceContractTests
{
    /// <summary>Preserves opaque sixteen-bit grayscale samples through both loading paths.</summary>
    /// <param name="image">Whether to use BitmapImage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PreserveOpaqueGray16Samples(bool image)
    {
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAQAAAABEAAAAACMx4xSAAAAEUlEQVR4nGMQMhEyZWD4/x8ABncCjN7/cNEAAAAASUVORK5CYII=";
        BitmapSource source = LoadPreserved(Convert.FromBase64String(Png), image).Clone();
        byte[] pixels = new byte[8];
        source.CopyPixels(pixels, pixels.Length, 0);
        await Assert.That(source.Format).IsEqualTo(PixelFormats.Gray16);
        await Assert.That(source.Palette).IsNull();
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo("341235120000FFFF");
        var wide = new FormatConvertedBitmap(source, PixelFormats.Rgba64, null, 0);
        byte[] converted = new byte[32];
        wide.CopyPixels(converted, converted.Length, 0);
        await Assert.That(Convert.ToHexString(converted)).IsEqualTo("341234123412FFFF351235123512FFFF000000000000FFFFFFFFFFFFFFFFFFFF");
    }

    /// <summary>Checks all PNG row filters, split IDAT chunks and Adam7 passes.</summary>
    /// <param name="interlaced">Whether the PNG uses Adam7 interlacing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PreservedSamplesSurviveFiltersAndInterlacing(bool interlaced)
    {
        const int Width = 9;
        const int Height = 9;
        const int Channels = 4;
        const int BytesPerSample = 2;
        const int BitsPerByte = 8;
        const int XScale = 0x1131;
        const int YScale = 0x0217;
        const int ChannelScale = 0x2345;
        const int Bias = 0x1234;
        const string Filtered = "iVBORw0KGgoAAAANSUhEUgAAAAkAAAAJEAYAAACwAdpTAAAAiElEQVR4nGMQMjGtjNhXw6yc6rYq832vicm08NvVCvNSXY9n8vQErp8W9qPKdm7TgeMZmt156zZf/FEZ" +
            "NWf+/iePNbu61164KPolavae/YyP3Fi7GUW8zSdEXa2TEjQUNBQyFESCEB42MWwqmJjE0SEzhggxKph5PeSzDXudDLhU4HAJiORG8DF4yCogYeykGgAAAIlJREFUZJcKCxZ7DAm6BIsKBpnl9m+SDdv" +
            "KdG8EypYkTV9uz5nk1zp5xY0Aq+L6aUd2cSZmt2xY/vW0VdGcqQ93qt3Jbj67XOhU+Ns5U/7tcL7d8e/sMv2TJW928v9jlNvnxJzq0dFLODjxi8EDGzUAsQYn/ggQalJRMXN3z4QEIL4AxybWDWcBAJG7fwZu1+5XAAAAAElFTkSuQmCC";
        const string Interlaced = "iVBORw0KGgoAAAANSUhEUgAAAAkAAAAJEAYAAAHHBurFAAAAyUlEQVR4nGMQMjGtjNhXwzx7z37GR26s3YxKb9wMM8t6dnd1dHZ0dnR1MIX9qLKd23TgOLONie/1hJ+FMixSE2yvJkq1xLsecT3icgREQlgM" +
            "JtPCb1crzEutjJozf/+Tx5qMNp8SzJtrlh2EqWPijOGI4YjhBEMQi1ksyXJ5zJsGQ93JDtsCbyRV2x8JSE/qLF4TUJo4o2RX693EZcUnW7Kn9bFAdIFIjiSOJA4QiSICJmM4YxiUU91WZb7vNXE9nsnTE7h+WoZmd966zRfsRFBlAAAAyklEQVR/" +
            "dHWvvXBR9EsUo/pkrxt5shOTlJKUk5SwkEwseqx6LHowEgKRRZil+nUMbUP8y0ROCHsIe4h4gMkTIBZEhAWuMwlJZxJChEHE23xC1NU6KdUaj4M5bP3eZmsjP9WaL6hxv5et3JexcW0kf03I/" +
            "JmH7mU59LZuOHWFv7pw3raDv5869Cxa//yyzrfCuZcPSjyJZV/EKFFpvS+euclD0BAGhZBIVDFsKmAyTNi9iiqGTwUMMgs1qS4xc3fP5DHgRoLYePhVAAC5wbr6HnAK9gAAAABJRU5ErkJggg==";
        byte[] encoded = Convert.FromBase64String(interlaced ? Interlaced : Filtered);
        await using var stream = new MemoryStream(encoded);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.StreamSource = stream;
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
        bitmap.EndInit();
        await Assert.That(bitmap.Format).IsEqualTo(PixelFormats.Rgba64);
        byte[] expected = new byte[Width * Height * Channels * BytesPerSample];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                for (int channel = 0; channel < Channels; channel++)
                {
                    int value = ((x * XScale) + (y * YScale) + (channel * ChannelScale) + Bias) & ushort.MaxValue;
                    int offset = (((y * Width) + x) * Channels * BytesPerSample) + (channel * BytesPerSample);
                    expected[offset] = (byte)value;
                    expected[offset + 1] = (byte)(value >> BitsPerByte);
                }
            }
        }

        byte[] actual = new byte[expected.Length];
        bitmap.CopyPixels(actual, Width * Channels * BytesPerSample, 0);
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Preserves native channel values and transparent hidden colors.</summary>
    /// <param name="png">The encoded PNG.</param>
    /// <param name="rgb">Whether the native format has three channels.</param>
    /// <param name="expected">The expected WPF native pixel bytes.</param>
    /// <param name="image">Whether to use BitmapImage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAQAAAABEAAAAACMx4xSAAAAAnRSTlMSNC/TSV4AAAARSURBVHicYxAyETJlYPj/HwAGdwKM3v9w0QAAAABJRU5ErkJggg==",
        false,
        "3412341234120000351235123512FFFF000000000000FFFFFFFFFFFFFFFFFFFF",
        true)]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAMAAAABEAIAAADEEl+gAAAAGElEQVR4nGMQMgmrmLUHTO5lYPj/v4ERAD/IB1Wu46f6AAAAAElFTkSuQmCC",
        true,
        "34127856BC9A34127856BD9A0000FFFF0180",
        false)]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAMAAAABEAIAAADEEl+gAAAABnRSTlMSNFZ4mryJ5E7mAAAAGElEQVR4nGMQMgmrmLUHTO5lYPj/v4ERAD/IB1Wu46f6AAAAAElFTkSuQmCC",
        false,
        "34127856BC9A000034127856BD9AFFFF0000FFFF0180FFFF",
        true)]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAQAAAABEAQAAAADpRsFAAAAGUlEQVR4nGMQMmFgCKtoYJy15/////+FTAAusAcuMyw9pgAAAABJRU5ErkJggg==",
        false,
        "34123412341200007856785678560180BC9ABC9ABC9AFFFFFFFFFFFFFFFF3412",
        false)]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAMAAAABEAYAAABLcMj3AAAAHklEQVR4nGMQMgmrmLWHgQFM721gZGD4/7+B8f9/AGT6CdRAECl6AAAAAElFTkSuQmCC",
        false,
        "34127856BC9A000034127856BD9A01800000FFFF0180FFFF",
        true)]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAQAAAABEAQAAAADpRsFAAAAAnRSTlMSNC/TSV4AAAAZSURBVHicYxAyYWAIq2hgnLXn/////4VMAC6wBy4zLD2mAAAAAElFTkSuQmCC",
        false,
        "34123412341200007856785678560180BC9ABC9ABC9AFFFFFFFFFFFFFFFF3412",
        true)]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAMAAAABEAYAAABLcMj3AAAABnRSTlMSNFZ4mryJ5E7mAAAAHklEQVR4nGMQMgmrmLWHgQFM721gZGD4/7+B8f9/AGT6CdRAECl6AAAAAElFTkSuQmCC",
        false,
        "34127856BC9A000034127856BD9A01800000FFFF0180FFFF",
        false)]
    public async Task PreservePixelFormatRetainsNativeSamples(string png, bool rgb, string expected, bool image)
    {
        const int HexCharactersPerByte = 2;
        byte[] encoded = Convert.FromBase64String(png);
        BitmapSource source = LoadPreserved(encoded, image);
        var clone = source.Clone();
        await Assert.That(clone.Format).IsEqualTo(rgb ? PixelFormats.Rgb48 : PixelFormats.Rgba64);
        await Assert.That(clone.Palette).IsNull();
        byte[] actual = new byte[expected.Length / HexCharactersPerByte];
        clone.CopyPixels(actual, actual.Length, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expected);
#if !WPF_ORACLE
        await Assert.That(source.GetEncodedBytes().SequenceEqual(encoded)).IsTrue();
#endif
    }

    /// <summary>Loads a PNG with its native pixel format preserved.</summary>
    /// <param name="encoded">The encoded image.</param>
    /// <param name="image">Whether to use BitmapImage.</param>
    /// <returns>The initialized source.</returns>
    private static BitmapSource LoadPreserved(byte[] encoded, bool image)
    {
        using var stream = new MemoryStream(encoded);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        if (image)
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.StreamSource = stream;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            bitmap.EndInit();
            return bitmap;
        }

#if WPF_ORACLE
        return new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
#else
        return ((IImageDecoderWithOptions)ImageServices.Decoder).Decode(encoded, BitmapCreateOptions.PreservePixelFormat);
#endif
    }
}
