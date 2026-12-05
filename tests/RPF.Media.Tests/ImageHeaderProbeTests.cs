// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.ImageHeaderTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks the native pixel format and size that the header of an encoded image reports, as a WIC decoder does (BitmapFrameDecode).</summary>
public sealed class ImageHeaderProbeTests
{
    /// <summary>The width of the test images.</summary>
    private const int Width = 7;

    /// <summary>The height of the test images.</summary>
    private const int Height = 5;

    /// <summary>The depth of a 16-bit channel.</summary>
    private const byte SixteenBits = 16;

    /// <summary>The pixels per meter of 72 dpi, rounded.</summary>
    private const int PixelsPerMeter72 = 2835;

    /// <summary>The allowed difference of a resolution that was converted from pixels per meter.</summary>
    private const double DpiTolerance = 0.01;

    /// <summary>The resolution of 2835 pixels per meter.</summary>
    private const double Dpi72 = 72.009;

    /// <summary>The number of colors of a 4-bit palette in the test images.</summary>
    private const int FourBitColors = 16;

    /// <summary>The number of colors in a small palette.</summary>
    private const int FewColors = 3;

    /// <summary>The number of bytes of a palette chunk entry.</summary>
    private const int PaletteEntry = 3;

    /// <summary>The bit depth of one bit.</summary>
    private const byte OneBit = 1;

    /// <summary>The bit depth of two bits.</summary>
    private const byte TwoBits = 2;

    /// <summary>The bit depth of four bits.</summary>
    private const byte FourBits = 4;

    /// <summary>The bits per pixel of a 24-bit BMP.</summary>
    private const ushort TwentyFourBits = 24;

    /// <summary>The bits per pixel of a 32-bit BMP.</summary>
    private const ushort ThirtyTwoBits = 32;

    /// <summary>The bits per pixel of a 16-bit BMP.</summary>
    private const ushort SixteenBitBmp = 16;

    /// <summary>The bits per pixel of an 8-bit BMP.</summary>
    private const ushort EightBitBmp = 8;

    /// <summary>The number of components of a CMYK JPEG.</summary>
    private const byte CmykComponents = 4;

    /// <summary>The number of components of a color JPEG.</summary>
    private const byte ColorComponents = 3;

    /// <summary>The number of bytes kept of a truncated image.</summary>
    private const int TruncatedLength = 12;

    /// <summary>PNG gray images report the gray format of their depth, as the WIC PNG decoder does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngGrayDepthsGiveGrayFormats()
    {
        await Assert.That(Read(Png(OneBit, PngGray)).Format == PixelFormats.BlackWhite).IsTrue();
        await Assert.That(Read(Png(TwoBits, PngGray)).Format == PixelFormats.Gray2).IsTrue();
        await Assert.That(Read(Png(FourBits, PngGray)).Format == PixelFormats.Gray4).IsTrue();
        await Assert.That(Read(Png(EightBits, PngGray)).Format == PixelFormats.Gray8).IsTrue();
        await Assert.That(Read(Png(SixteenBits, PngGray)).Format == PixelFormats.Gray16).IsTrue();
    }

    /// <summary>PNG color images report the 24, 48 and alpha formats of their color type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngColorTypesGiveColorFormats()
    {
        await Assert.That(Read(Png(EightBits, PngTrueColor)).Format == PixelFormats.Bgr24).IsTrue();
        await Assert.That(Read(Png(SixteenBits, PngTrueColor)).Format == PixelFormats.Rgb48).IsTrue();
        await Assert.That(Read(Png(EightBits, PngTrueColorAlpha)).Format == PixelFormats.Bgra32).IsTrue();
        await Assert.That(Read(Png(SixteenBits, PngTrueColorAlpha)).Format == PixelFormats.Rgba64).IsTrue();
    }

    /// <summary>A PNG with a palette reports an indexed format whose palette has the colors of the PLTE chunk.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngPaletteGivesIndexedFormat()
    {
        var header = Read(Png(Width, Height, FourBits, PngIndexed, new byte[FewColors * PaletteEntry], null, 0));

        await Assert.That(header.Format == PixelFormats.Indexed4).IsTrue();
        await Assert.That(header.Palette?.Colors.Count).IsEqualTo(FewColors);
        await Assert.That(header.Width).IsEqualTo(Width);
        await Assert.That(header.Height).IsEqualTo(Height);
    }

    /// <summary>The pHYs chunk gives the resolution of a PNG.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngPhysicalChunkGivesResolution()
    {
        var header = Read(Png(1, 1, EightBits, PngTrueColor, null, null, PixelsPerMeter72));

        await Assert.That(header.HasDpi).IsTrue();
        await Assert.That(Math.Abs(header.DpiX - Dpi72) < DpiTolerance).IsTrue();
        await Assert.That(Math.Abs(header.DpiY - Dpi72) < DpiTolerance).IsTrue();
    }

    /// <summary>JPEG component counts give gray, color and CMYK formats.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegComponentsGiveFormats()
    {
        await Assert.That(Read(Jpeg(Width, Height, 1, EightBits)).Format == PixelFormats.Gray8).IsTrue();
        await Assert.That(Read(Jpeg(Width, Height, ColorComponents, EightBits)).Format == PixelFormats.Bgr24).IsTrue();
        await Assert.That(Read(Jpeg(Width, Height, CmykComponents, EightBits)).Format == PixelFormats.Cmyk32).IsTrue();
        await Assert.That(Read(Jpeg(Width, Height, ColorComponents, EightBits)).Width).IsEqualTo(Width);
        await Assert.That(Read(Jpeg(Width, Height, ColorComponents, EightBits)).Height).IsEqualTo(Height);
    }

    /// <summary>A JPEG whose precision is not 8 bits is not read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegOfOtherPrecisionIsUnsupported()
    {
        var status = ImageHeaderProbe.TryRead(Jpeg(Width, Height, ColorComponents, SixteenBits), true, out _);

        await Assert.That(status).IsEqualTo(ImageHeaderStatus.Unsupported);
    }

    /// <summary>BMP bit counts give indexed, 16-bit, 24-bit and 32-bit formats, and the resolution comes from the header.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BmpBitCountsGiveFormats()
    {
        await Assert.That(Read(Bmp(Width, Height, EightBitBmp, FewColors, PixelsPerMeter72)).Format == PixelFormats.Indexed8).IsTrue();
        await Assert.That(Read(Bmp(Width, Height, FourBits, FourBitColors, 0)).Format == PixelFormats.Indexed4).IsTrue();
        await Assert.That(Read(Bmp(Width, Height, SixteenBitBmp, 0, 0)).Format == PixelFormats.Bgr555).IsTrue();
        await Assert.That(Read(Bmp(Width, Height, TwentyFourBits, 0, 0)).Format == PixelFormats.Bgr24).IsTrue();
        await Assert.That(Read(Bmp(Width, Height, ThirtyTwoBits, 0, 0)).Format == PixelFormats.Bgr32).IsTrue();
        await Assert.That(Math.Abs(Read(Bmp(Width, Height, TwentyFourBits, 0, PixelsPerMeter72)).DpiX - Dpi72) < DpiTolerance).IsTrue();
    }

    /// <summary>A truncated image needs more bytes while more may follow, and is damaged when it is complete.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruncatedImageNeedsMoreOrIsInvalid()
    {
        var bytes = Png(Width, Height, EightBits, PngTrueColor, null, null, 0).AsSpan(0, TruncatedLength).ToArray();

        await Assert.That(ImageHeaderProbe.TryRead(bytes, false, out _)).IsEqualTo(ImageHeaderStatus.NeedMore);
        await Assert.That(ImageHeaderProbe.TryRead(bytes, true, out _)).IsEqualTo(ImageHeaderStatus.Invalid);
    }

    /// <summary>Data of no known container is not supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownDataIsUnsupported()
    {
        await Assert.That(ImageHeaderProbe.TryRead(new byte[FourBitColors], true, out _)).IsEqualTo(ImageHeaderStatus.Unsupported);
    }

    /// <summary>Reads a header that must be ready.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The header.</returns>
    private static ImageHeader Read(byte[] bytes)
    {
        var status = ImageHeaderProbe.TryRead(bytes, true, out var header);
        return status == ImageHeaderStatus.Ready && header is not null ? header : throw new InvalidOperationException($"Header is {status}.");
    }
}
