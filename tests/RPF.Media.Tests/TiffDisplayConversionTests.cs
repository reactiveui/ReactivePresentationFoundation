// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks native WIC wide TIFF display quantization.</summary>
public sealed class TiffDisplayConversionTests
{
    /// <summary>Associated samples use a sixteen-bit reciprocal before reducing precision.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssociatedSamplesMatchWic()
    {
        const int Width = 3;
        const int Dpi = 96;
        const int SourceStride = 24;
        const int Stride = 12;
        ushort[] samples = [2991, 30_323, 9160, 33_898, 11_964, 39_413, 0, 39_880, 65_535, 1, 40_000, 0];
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Prgba64, null, samples, SourceStride);
        var result = TiffDisplayConversion.Convert(source);
        byte[] actual = new byte[Stride];
        result.CopyPixels(actual, Stride, 0);
        await Assert.That(result.Format).IsEqualTo(PixelFormats.Pbgra32);
        await Assert.That(result.IsFrozen).IsTrue();
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo("24770B84009A2E9B00000000");
    }

    /// <summary>Gray float uses the quantized WIC transfer function.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GrayFloatUsesWicTransfer()
    {
        const int Width = 4;
        const int Dpi = 96;
        const int Stride = 16;
        float[] samples = [0.354F, float.NaN, -1, float.PositiveInfinity];
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Gray32Float, null, samples, Stride);
        var result = TiffDisplayConversion.Convert(source);
        byte[] actual = new byte[Stride];
        result.CopyPixels(actual, Stride, 0);
        await Assert.That(result.Format).IsEqualTo(PixelFormats.Bgr32);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo("A0A0A0FF000000FF000000FFFFFFFFFF");
    }
}
