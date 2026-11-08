// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BitmapSourcePixelOracle;

/// <summary>Checks how WPF converts supported raw formats to BGRA.</summary>
public sealed class RawFormatConversionOracleTests
{
    /// <summary>Raw 24-bit RGB or BGR samples.</summary>
    private static readonly byte[] ThreeChannel = [10, 20, 30, 40, 50, 60];

    /// <summary>Raw BGR32 samples with distinctive unused bytes.</summary>
    private static readonly byte[] Bgr32 = [10, 20, 30, 77, 40, 50, 60, 99];

    /// <summary>Raw grayscale samples.</summary>
    private static readonly byte[] Gray = [32, 128];

    /// <summary>Expected BGRA pixels from BGR formats.</summary>
    private static readonly byte[] ExpectedBgr = [10, 20, 30, 255, 40, 50, 60, 255];

    /// <summary>Expected BGRA pixels from RGB24.</summary>
    private static readonly byte[] ExpectedRgb = [30, 20, 10, 255, 60, 50, 40, 255];

    /// <summary>Expected BGRA pixels from Gray8.</summary>
    private static readonly byte[] ExpectedGray = [32, 32, 32, 255, 128, 128, 128, 255];

    /// <summary>WPF converts the samples into expected opaque BGRA pixels.</summary>
    /// <param name="name">The source format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr24")]
    [Arguments("Rgb24")]
    [Arguments("Bgr32")]
    [Arguments("Gray8")]
    public async Task ConvertToBgra(string name)
    {
        const int Width = 2;
        const int Dpi = 96;
        const int DestinationStride = 8;
        (PixelFormat format, byte[] source, byte[] expected) = name switch
        {
            "Bgr24" => (PixelFormats.Bgr24, ThreeChannel, ExpectedBgr),
            "Rgb24" => (PixelFormats.Rgb24, ThreeChannel, ExpectedRgb),
            "Bgr32" => (PixelFormats.Bgr32, Bgr32, ExpectedBgr),
            "Gray8" => (PixelFormats.Gray8, Gray, ExpectedGray),
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };
        var bitmap = BitmapSource.Create(Width, 1, Dpi, Dpi, format, null, source, source.Length);
        var converted = new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        byte[] pixels = new byte[DestinationStride];
        converted.CopyPixels(pixels, DestinationStride, 0);
        await Assert.That(pixels.SequenceEqual(expected)).IsTrue();
    }
}
