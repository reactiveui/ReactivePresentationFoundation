// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Frozen Windows Desktop 11 conversion observations for a mixed alpha corpus.</summary>
public sealed class ImagingNativeContractTests
{
    /// <summary>Source width in pixels.</summary>
    private const int Width = 4;

    /// <summary>Source height in pixels.</summary>
    private const int Height = 2;

    /// <summary>Checks native WIC conversion output.</summary>
    /// <param name="name">Destination format.</param>
    /// <param name="expected">Native output bytes.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("Bgr24", "000000FFFFFF1E140AC864320000FF00FF00FF00005A5A5A")]
    [Arguments("Bgr32", "000000FFFFFFFFFF1E140AFFC86432FF0000FF8000FF00FFFF0000FF5A5A5AFF")]
    [Arguments("Pbgra32", "000000FFFFFFFFFF1E140AFFC86432FF0000808000FF00FFFF0000FF5A5A5AFF")]
    [Arguments("Gray8", "00FF13687FDC4C5A")]
    [Arguments("Gray16", "0000FFFF3A13D468997FCBDC424C5A5A")]
    [Arguments("Bgr565", "0000FFFFA308393300F8E0071F00CB5A")]
    [Arguments("Bgr555", "0000FF7F43049919007CE0031F006B2D")]
    public async Task ConversionMatchesWindowsDesktop11(string name, string expected)
    {
        var format = (PixelFormat)new PixelFormatConverter().ConvertFromInvariantString(name)!;
        var converted = new FormatConvertedBitmap(CreateSource(), format, null, 0);
        const int BitsPerByte = 8;
        var stride = ((Width * format.BitsPerPixel) + (BitsPerByte - 1)) / BitsPerByte;
        var actual = new byte[stride * Height];
        converted.CopyPixels(actual, stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expected);
    }

    /// <summary>Checks source-created frame state against native WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SourceFrameMatchesWindowsDesktop11()
    {
        var frame = BitmapFrame.Create(CreateSource());
        await Assert.That(frame.PixelWidth).IsEqualTo(Width);
        await Assert.That(frame.PixelHeight).IsEqualTo(Height);
        await Assert.That(frame.Format).IsEqualTo(PixelFormats.Bgra32);
        await Assert.That(frame.Decoder is null).IsTrue();
        await Assert.That(frame.Thumbnail is null).IsTrue();
        await Assert.That(frame.Metadata is null).IsTrue();
    }

    /// <summary>Creates the BGRA source used by the native comparison.</summary>
    /// <returns>The eight test pixels.</returns>
    private static BitmapSource CreateSource()
    {
        const int Dpi = 96;
        const int BytesPerPixel = 4;
        var pixels = Convert.FromHexString("000000FFFFFFFFFF1E140AFFC86432FF0000FF8000FF00FFFF0000FF5A5A5AFF");
        return BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Width * BytesPerPixel);
    }
}
