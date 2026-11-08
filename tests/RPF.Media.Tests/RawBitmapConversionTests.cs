// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Tests byte-aligned raw pixel expansion without a renderer.</summary>
public sealed class RawBitmapConversionTests
{
    /// <summary>The two 24-bit source pixels.</summary>
    private static readonly byte[] ThreeChannel = [10, 20, 30, 40, 50, 60];

    /// <summary>The two 32-bit BGR pixels with unused bytes.</summary>
    private static readonly byte[] Bgr32 = [10, 20, 30, 77, 40, 50, 60, 99];

    /// <summary>The two grayscale samples.</summary>
    private static readonly byte[] Gray = [32, 128];

    /// <summary>Expected conversion for BGR storage.</summary>
    private static readonly byte[] ExpectedBgr = [10, 20, 30, 255, 40, 50, 60, 255];

    /// <summary>Expected conversion for RGB storage.</summary>
    private static readonly byte[] ExpectedRgb = [30, 20, 10, 255, 60, 50, 40, 255];

    /// <summary>Expected conversion for grayscale storage.</summary>
    private static readonly byte[] ExpectedGray = [32, 32, 32, 255, 128, 128, 128, 255];

    /// <summary>Checks WPF-derived conversion references and source ownership.</summary>
    /// <param name="name">The source format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr24")]
    [Arguments("Rgb24")]
    [Arguments("Bgr32")]
    [Arguments("Bgra32")]
    [Arguments("Gray8")]
    public async Task ConversionPreservesSourceAndMatchesWpf(string name)
    {
        (PixelFormat format, byte[] source, byte[] expected) = name switch
        {
            "Bgr24" => (PixelFormats.Bgr24, ThreeChannel, ExpectedBgr),
            "Rgb24" => (PixelFormats.Rgb24, ThreeChannel, ExpectedRgb),
            "Bgr32" => (PixelFormats.Bgr32, Bgr32, ExpectedBgr),
            "Bgra32" => (PixelFormats.Bgra32, Bgr32, Bgr32),
            "Gray8" => (PixelFormats.Gray8, Gray, ExpectedGray),
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };
        var copy = (byte[])source.Clone();
        var converted = RawBitmapConversion.ToBgra(copy, format);
        await Assert.That(converted.SequenceEqual(expected)).IsTrue();
        await Assert.That(copy.SequenceEqual(source)).IsTrue();
    }
}
