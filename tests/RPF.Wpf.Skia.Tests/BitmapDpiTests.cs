// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies the bitmap resolution retained by the Skia decoder.</summary>
public sealed class BitmapDpiTests
{
    /// <summary>Uses WPF-observed BMP pixel-density behavior, including its fallback.</summary>
    /// <param name="x">Horizontal pixels per meter.</param>
    /// <param name="y">Vertical pixels per meter.</param>
    /// <param name="expectedX">Expected horizontal DPI.</param>
    /// <param name="expectedY">Expected vertical DPI.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0, 96.0, 96.0)]
    [Arguments(3780, 3780, 96.01200103759766, 96.01200103759766)]
    [Arguments(1000, 2000, 25.399999618530273, 50.79999923706055)]
    [Arguments(-1000, -2000, 96.0, 96.0)]
    [Arguments(0, 2000, 96.0, 96.0)]
    [Arguments(1, 1, 0.02539999969303608, 0.02539999969303608)]
    [Arguments(15, 15, 0.38100001215934753, 0.38100001215934753)]
    [Arguments(int.MaxValue, int.MaxValue, 54_546_084.0, 54_546_084.0)]
    public async Task BmpResolutionAndClone(int x, int y, double expectedX, double expectedY)
    {
        const string Fixture = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";
        const int XOffset = 38;
        const int YOffset = 42;
        var bytes = Convert.FromBase64String(Fixture);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(XOffset), x);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(YOffset), y);
        var bitmap = new SkiaImageDecoder().Decode(bytes);
        var clone = (BitmapSource)bitmap.Clone();
        await Assert.That(bitmap.DpiX).IsEqualTo(expectedX);
        await Assert.That(bitmap.DpiY).IsEqualTo(expectedY);
        await Assert.That(clone.DpiX).IsEqualTo(expectedX);
        await Assert.That(clone.DpiY).IsEqualTo(expectedY);
    }

    /// <summary>Uses WPF's GIF pixel-aspect conversion, including the unspecified value.</summary>
    /// <param name="aspect">The GIF pixel aspect byte.</param>
    /// <param name="expectedX">Expected horizontal DPI.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 96.0)]
    [Arguments(1, 384.0)]
    [Arguments(49, 96.0)]
    [Arguments(50, 94.52307891845703)]
    [Arguments(255, 22.755556106567383)]
    public async Task GifResolution(byte aspect, double expectedX)
    {
        const int AspectOffset = 12;
        const double DefaultDpi = 96;
        const string Fixture = "R0lGODlhAgABAIEAAP8AAAAAAAAAAAAAACH/C05FVFNDQVBFMi4wAwEAAAAh+QQACgAAACwAAAAAAgABAAAIBQABAAgIACH5BAEKAAEALAAAAAACAAEAgQAA/wAAAAAAAAAAAAgFAAEACAgAOw==";
        var bytes = Convert.FromBase64String(Fixture);
        bytes[AspectOffset] = aspect;
        var bitmap = new SkiaImageDecoder().Decode(bytes);
        await Assert.That(bitmap.DpiX).IsEqualTo(expectedX);
        await Assert.That(bitmap.DpiY).IsEqualTo(DefaultDpi);
    }

    /// <summary>Uses WPF's PNG physical-density conversion, including zero and unknown units.</summary>
    /// <param name="x">Horizontal pixels per meter.</param>
    /// <param name="y">Vertical pixels per meter.</param>
    /// <param name="unit">The PNG density unit.</param>
    /// <param name="expectedX">Expected horizontal DPI.</param>
    /// <param name="expectedY">Expected vertical DPI.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(3780U, 3780U, 1, 96.01200103759766, 96.01200103759766)]
    [Arguments(15U, 1U, 1, 0.38100001215934753, 0.02539999969303608)]
    [Arguments(0U, 2000U, 1, 0.0, 50.79999923706055)]
    [Arguments(0U, 0U, 1, 0.0, 0.0)]
    [Arguments(uint.MaxValue, uint.MaxValue, 1, 109_092_168.0, 109_092_168.0)]
    [Arguments(1000U, 2000U, 0, 96.0, 96.0)]
    [Arguments(1000U, 2000U, 2, 96.0, 96.0)]
    public async Task PngResolution(uint x, uint y, byte unit, double expectedX, double expectedY)
    {
        var bitmap = new SkiaImageDecoder().Decode(PngDpiFixture.Create(x, y, unit));
        var clone = (BitmapSource)bitmap.Clone();
        await Assert.That(bitmap.DpiX).IsEqualTo(expectedX);
        await Assert.That(bitmap.DpiY).IsEqualTo(expectedY);
        await Assert.That(clone.DpiX).IsEqualTo(expectedX);
        await Assert.That(clone.DpiY).IsEqualTo(expectedY);
    }

    /// <summary>Zero PNG density retains a one-pixel device-independent width.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngZeroDensityWidth()
    {
        var bitmap = new SkiaImageDecoder().Decode(PngDpiFixture.Create(0, 0, 1));
        await Assert.That(bitmap.Width).IsEqualTo(1.0);
    }

    /// <summary>The last PNG density chunk before image data wins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngLastDensityWins()
    {
        const uint PixelsX = 3000;
        const uint PixelsY = 4000;
        const double DpiX = 76.19999694824219;
        const double DpiY = 101.5999984741211;
        var bitmap = new SkiaImageDecoder().Decode(PngDpiFixture.CreateDuplicate(PixelsX, PixelsY, 1));
        await Assert.That(bitmap.DpiX).IsEqualTo(DpiX);
        await Assert.That(bitmap.DpiY).IsEqualTo(DpiY);
    }

    /// <summary>PNG density is ignored when absent or after image data.</summary>
    /// <param name="afterData">Whether a density chunk follows the image data.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PngWithoutPreDataDensityUsesDefault(bool afterData)
    {
        const double DefaultDpi = 96;
        var bitmap = new SkiaImageDecoder().Decode(PngDpiFixture.CreateWithoutPreDataDensity(afterData));
        await Assert.That(bitmap.DpiX).IsEqualTo(DefaultDpi);
        await Assert.That(bitmap.DpiY).IsEqualTo(DefaultDpi);
    }

    /// <summary>A later unitless PNG density resets an earlier density to the WPF default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngLastUnitlessDensityUsesDefault()
    {
        const uint PixelsX = 3000;
        const uint PixelsY = 4000;
        const double DefaultDpi = 96;
        var bitmap = new SkiaImageDecoder().Decode(PngDpiFixture.CreateDuplicate(PixelsX, PixelsY, 0));
        await Assert.That(bitmap.DpiX).IsEqualTo(DefaultDpi);
        await Assert.That(bitmap.DpiY).IsEqualTo(DefaultDpi);
    }
}
