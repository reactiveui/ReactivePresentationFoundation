// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>
/// Tests the conversion chain of <c>ColorConvertedBitmapExtension</c>: the first frame is converted to Bgra32 by a
/// <see cref="FormatConvertedBitmap"/> and then colour converted, falling back to the intermediate bitmap on a <see cref="FileFormatException"/>.
/// </summary>
public sealed class ColorConvertedBitmapExtensionFlowTests
{
    /// <summary>The resolution of the test bitmaps.</summary>
    private const double Dpi = 96;

    /// <summary>The width and height of the test bitmaps.</summary>
    private const int One = 1;

    /// <summary>The number of corners of a four-input lookup table with two grid points.</summary>
    private const int Corners = 16;

    /// <summary>The gamma of the standard profiles.</summary>
    private const double Gamma = 2.5;

    /// <summary>The number of channels of the connection space.</summary>
    private const int Channels = 3;

    /// <summary>A lookup table source profile is converted after the format conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LookupTableProfileConvertsTheFormatConvertedFrame()
    {
        byte[] gray = [128];
        var frame = BitmapSource.Create(One, One, Dpi, Dpi, PixelFormats.Gray8, null, gray, gray.Length);
        var intermediate = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        var result = new ColorConvertedBitmap(intermediate, Context(IccSyntheticProfile.StandardLut()), Context(IccSyntheticProfile.StandardMatrix()), PixelFormats.Bgra32);
        byte[] pixel = new byte[Channels + 1];
        result.CopyPixels(pixel, pixel.Length, 0);
        float expected = (float)Math.Pow(gray[0] / (double)byte.MaxValue, 1 / Gamma) * byte.MaxValue;
        await Assert.That((int)pixel[0]).IsEqualTo((int)expected).Within(Channels);
        await Assert.That(pixel[Channels]).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Gray and CMYK source profiles do not match the Bgra32 intermediate, so the chain falls back to it.</summary>
    /// <param name="kind">The profile kind: gray or cmyk.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("gray")]
    [Arguments("cmyk")]
    public async Task MismatchedProfilesRaiseTheFallbackException(string kind)
    {
        byte[] bgra = [1, 2, Channels, byte.MaxValue];
        var frame = BitmapSource.Create(One, One, Dpi, Dpi, PixelFormats.Bgra32, null, bgra, bgra.Length);
        var intermediate = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        byte[] profile = kind == "gray" ? IccSyntheticProfile.StandardGray() : CmykProfile();
        ColorContext source = Context(profile);
        ColorContext destination = Context(IccSyntheticProfile.StandardMatrix());
        await Assert.That(() => new ColorConvertedBitmap(intermediate, source, destination, PixelFormats.Bgra32)).Throws<FileFormatException>();
    }

    /// <summary>Builds a CMYK lookup table profile.</summary>
    /// <returns>The profile bytes.</returns>
    private static byte[] CmykProfile()
    {
        const int Inputs = 4;
        const int Grid = 2;
        double[] ramp = IccSyntheticProfile.Doubles("0 1");
        byte[] lut = IccSyntheticProfile.Lut(wide: true, Inputs, Channels, Grid, ramp, new double[Corners * Channels], ramp);
        return IccSyntheticProfile.Build(IccSyntheticProfile.Cmyk, IccSyntheticProfile.Xyz, Grid, (IccSyntheticProfile.A2B0, lut));
    }

    /// <summary>Creates a colour context from profile bytes.</summary>
    /// <param name="profile">The profile bytes.</param>
    /// <returns>The colour context.</returns>
    private static ColorContext Context(byte[] profile)
    {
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
