// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Tests gray, wide and lookup table conversion and the profile mismatch checks of <see cref="ColorConvertedBitmap"/> with synthetic profiles.</summary>
public sealed class ColorConvertedBitmapManagedTests
{
    /// <summary>The resolution of the test bitmaps.</summary>
    private const double Dpi = 96;

    /// <summary>The width and height of the test bitmaps.</summary>
    private const int One = 1;

    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>Converts one pixel and compares the samples of the result.</summary>
    /// <param name="sourceFormat">The source pixel format name.</param>
    /// <param name="pixel">The source bytes.</param>
    /// <param name="sourceKind">The source profile kind: gray, matrix or lut.</param>
    /// <param name="destinationFormat">The destination pixel format name.</param>
    /// <param name="destinationKind">The destination profile kind.</param>
    /// <param name="expected">The expected samples.</param>
    /// <param name="tolerance">The allowed difference of a sample.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Gray8", "64", "gray", "Bgra32", "matrix", "64 64 64 255", 2)]
    [Arguments("Gray8", "255", "gray", "Bgra32", "matrix", "255 255 255 255", 2)]
    [Arguments("Gray8", "128", "gray", "Gray8", "gray", "128", 1)]
    [Arguments("Gray16", "0 128", "gray", "Rgb48", "matrix", "32768 32768 32768", 400)]
    [Arguments("Gray8", "128", "gray", "Pbgra32", "matrix", "128 128 128 255", 2)]
    [Arguments("Bgra32", "0 0 255 255", "matrix", "Gray8", "gray", "140", 2)]
    [Arguments("Bgra32", "10 20 30 128", "matrix", "Pbgra32", "matrix", "5 10 15 128", 1)]
    [Arguments("Bgra32", "10 20 30 255", "matrix", "Rgb24", "matrix", "30 20 10", 1)]
    [Arguments("Bgra32", "10 20 30 255", "matrix", "Bgr24", "matrix", "10 20 30", 1)]
    [Arguments("Bgra32", "10 20 30 99", "matrix", "Rgba64", "matrix", "7710 5140 2570 25443", 400)]
    [Arguments("Rgb48", "0 128 0 64 0 32", "matrix", "Bgra32", "matrix", "32 64 128 255", 2)]
    [Arguments("Bgra32", "191 64 128 255", "lut", "Bgra32", "matrix", "227 147 194 255", 3)]
    [Arguments("Rgb24", "128 64 191", "lut", "Bgr24", "matrix", "227 147 194", 3)]
    public async Task ConvertsPixels(string sourceFormat, string pixel, string sourceKind, string destinationFormat, string destinationKind, string expected, int tolerance)
    {
        PixelFormat source = Format(sourceFormat);
        PixelFormat destination = Format(destinationFormat);
        byte[] bytes = Array.ConvertAll(IccSyntheticProfile.Floats(pixel), static value => (byte)value);
        var bitmap = BitmapSource.Create(One, One, Dpi, Dpi, source, null, bytes, bytes.Length);
        var converted = new ColorConvertedBitmap(bitmap, Context(sourceKind), Context(destinationKind), destination);
        await Assert.That(converted.Format == destination).IsTrue();
        int stride = (destination.BitsPerPixel + BitsPerByte - 1) / BitsPerByte;
        byte[] result = new byte[stride];
        converted.CopyPixels(result, stride, 0);
        float[] wanted = IccSyntheticProfile.Floats(expected);
        int channelBytes = stride / wanted.Length;
        for (int i = 0; i < wanted.Length; i++)
        {
            int sample = channelBytes == 1 ? result[i] : BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(i * channelBytes));
            await Assert.That(sample).IsEqualTo((int)wanted[i]).Within(tolerance);
        }
    }

    /// <summary>Profiles whose colour space does not match the pixels, and unsupported formats, are rejected as WPF does.</summary>
    /// <param name="sourceFormat">The source pixel format name.</param>
    /// <param name="sourceKind">The source profile kind.</param>
    /// <param name="destinationFormat">The destination pixel format name.</param>
    /// <param name="destinationKind">The destination profile kind.</param>
    /// <param name="exception">The expected exception: FileFormat or NotSupported.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgra32", "gray", "Bgra32", "matrix", "FileFormat")]
    [Arguments("Bgra32", "matrix", "Bgra32", "gray", "FileFormat")]
    [Arguments("Gray8", "gray", "Bgra32", "gray", "FileFormat")]
    [Arguments("Gray8", "matrix", "Gray8", "gray", "FileFormat")]
    [Arguments("Gray8", "gray", "Gray8", "matrix", "FileFormat")]
    [Arguments("Gray16", "lut", "Bgra32", "matrix", "FileFormat")]
    [Arguments("Gray4", "gray", "Bgra32", "matrix", "NotSupported")]
    [Arguments("Gray8", "gray", "Indexed8", "matrix", "NotSupported")]
    [Arguments("Gray8", "gray", "Default", "matrix", "NotSupported")]
    public async Task MismatchesAreRejected(string sourceFormat, string sourceKind, string destinationFormat, string destinationKind, string exception)
    {
        PixelFormat source = Format(sourceFormat);
        byte[] bytes = new byte[Pixels(source)];
        var bitmap = BitmapSource.Create(One, One, Dpi, Dpi, source, null, bytes, bytes.Length);
        ColorContext sourceContext = Context(sourceKind);
        ColorContext destinationContext = Context(destinationKind);
        PixelFormat destination = Format(destinationFormat);
        if (exception == "FileFormat")
        {
            await Assert.That(() => new ColorConvertedBitmap(bitmap, sourceContext, destinationContext, destination)).Throws<FileFormatException>();
            return;
        }

        await Assert.That(() => new ColorConvertedBitmap(bitmap, sourceContext, destinationContext, destination)).Throws<NotSupportedException>();
    }

    /// <summary>Gets the bytes one pixel of a format needs in a one by one bitmap.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>The byte count.</returns>
    private static int Pixels(PixelFormat format) => (format.BitsPerPixel + BitsPerByte - 1) / BitsPerByte;

    /// <summary>Resolves a pixel format by name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The format.</returns>
    private static PixelFormat Format(string name) => name switch
    {
        "Gray4" => PixelFormats.Gray4,
        "Gray8" => PixelFormats.Gray8,
        "Gray16" => PixelFormats.Gray16,
        "Rgb24" => PixelFormats.Rgb24,
        "Bgr24" => PixelFormats.Bgr24,
        "Rgb48" => PixelFormats.Rgb48,
        "Rgba64" => PixelFormats.Rgba64,
        "Pbgra32" => PixelFormats.Pbgra32,
        "Indexed8" => PixelFormats.Indexed8,
        "Default" => PixelFormats.Default,
        _ => PixelFormats.Bgra32,
    };

    /// <summary>Creates a colour context from a synthetic profile.</summary>
    /// <param name="kind">The profile kind: gray, matrix or lut.</param>
    /// <returns>The colour context.</returns>
    private static ColorContext Context(string kind)
    {
        byte[] profile = kind switch
        {
            "gray" => IccSyntheticProfile.StandardGray(),
            "lut" => IccSyntheticProfile.StandardLut(),
            _ => IccSyntheticProfile.StandardMatrix(),
        };
        string path = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.icc");
        File.WriteAllBytes(path, profile);
        try
        {
            return new(new Uri(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
