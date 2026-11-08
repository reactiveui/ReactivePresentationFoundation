// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Windows.Media.Imaging;
using RPF.Wpf.Skia.Tests;

namespace BitmapDpiOracle;

/// <summary>Observes WPF bitmap decoder resolution behavior.</summary>
public sealed class BitmapDpiOracleTests
{
    /// <summary>Checks BMP resolution fields.</summary>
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
    public async Task BmpResolution(int x, int y, double expectedX, double expectedY)
    {
        const string Fixture = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";
        const int XOffset = 38;
        const int YOffset = 42;
        var bytes = Convert.FromBase64String(Fixture);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(XOffset), x);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(YOffset), y);
        await using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        await Assert.That(frame.DpiX).IsEqualTo(expectedX);
        await Assert.That(frame.DpiY).IsEqualTo(expectedY);
    }

    /// <summary>Observes GIF pixel aspect ratio behavior.</summary>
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
        await using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        await Assert.That(frame.DpiX).IsEqualTo(expectedX);
        await Assert.That(frame.DpiY).IsEqualTo(DefaultDpi);
    }

    /// <summary>Checks PNG physical-density values against WPF.</summary>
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
        await using var stream = new MemoryStream(PngDpiFixture.Create(x, y, unit));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        await Assert.That(frame.DpiX).IsEqualTo(expectedX);
        await Assert.That(frame.DpiY).IsEqualTo(expectedY);
    }

    /// <summary>Zero PNG density retains a one-pixel device-independent width.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngZeroDensityWidth()
    {
        await using var stream = new MemoryStream(PngDpiFixture.Create(0, 0, 1));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        await Assert.That(frame.Width).IsEqualTo(1.0);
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
        await using var stream = new MemoryStream(PngDpiFixture.CreateDuplicate(PixelsX, PixelsY, 1));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        await Assert.That(frame.DpiX).IsEqualTo(DpiX);
        await Assert.That(frame.DpiY).IsEqualTo(DpiY);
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
        await using var stream = new MemoryStream(PngDpiFixture.CreateWithoutPreDataDensity(afterData));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        await Assert.That(frame.DpiX).IsEqualTo(DefaultDpi);
        await Assert.That(frame.DpiY).IsEqualTo(DefaultDpi);
    }

    /// <summary>A later unitless PNG density resets an earlier density to the WPF default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngLastUnitlessDensityUsesDefault()
    {
        const uint PixelsX = 3000;
        const uint PixelsY = 4000;
        const double DefaultDpi = 96;
        await using var stream = new MemoryStream(PngDpiFixture.CreateDuplicate(PixelsX, PixelsY, 0));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        await Assert.That(frame.DpiX).IsEqualTo(DefaultDpi);
        await Assert.That(frame.DpiY).IsEqualTo(DefaultDpi);
    }
}
