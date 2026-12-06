// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.ImageHeaderTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks that BitmapImage reports the closest rendering format of the native format of the image (BitmapSource.GetClosestDUCEFormat, BitmapImage.FinalizeCreation, CachedBitmap).</summary>
[NotInParallel]
public sealed class BitmapImageClosestFormatTests
{
    /// <summary>The depth of a 16-bit channel.</summary>
    private const byte SixteenBits = 16;

    /// <summary>The depth of one bit.</summary>
    private const byte OneBit = 1;

    /// <summary>The depth of two bits.</summary>
    private const byte TwoBits = 2;

    /// <summary>The depth of four bits.</summary>
    private const byte FourBits = 4;

    /// <summary>The number of colors of the test palette.</summary>
    private const int PaletteColors = 3;

    /// <summary>The number of bytes of a palette chunk entry.</summary>
    private const int PaletteEntry = 3;

    /// <summary>The number of components of a color JPEG.</summary>
    private const byte ColorComponents = 3;

    /// <summary>The number of components of a CMYK JPEG.</summary>
    private const byte CmykComponents = 4;

    /// <summary>The bits per pixel of a 16-bit BMP.</summary>
    private const ushort SixteenBitBmp = 16;

    /// <summary>The bits per pixel of a 24-bit BMP.</summary>
    private const ushort TwentyFourBitBmp = 24;

    /// <summary>The number of bytes of a BGRA pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The width of the palette test image.</summary>
    private const int PaletteWidth = 2;

    /// <summary>Gray images keep the gray format of their depth up to 8 bits, as GetClosestDUCEFormat keeps the supported gray formats (CachedBitmap.FinalizeCreation).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GrayImagesKeepSupportedGrayFormats()
    {
        var formats = new List<PixelFormat>();
        WithHost(() =>
        {
            foreach (var depth in new[] { OneBit, TwoBits, FourBits, EightBits })
            {
                formats.Add(Load(Png(depth, PngGray), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Format);
            }
        });

        await Assert.That(formats[0] == PixelFormats.BlackWhite).IsTrue();
        await Assert.That(formats[1] == PixelFormats.Gray2).IsTrue();
        await Assert.That(formats[2] == PixelFormats.Gray4).IsTrue();
        await Assert.That(formats[3] == PixelFormats.Gray8).IsTrue();
    }

    /// <summary>Formats that the renderer does not support take the 32-bit format without alpha, or the premultiplied one with alpha (BitmapSource.GetClosestDUCEFormat).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedFormatsTakeRenderingFormats()
    {
        var formats = new List<PixelFormat>();
        WithHost(() =>
        {
            formats.Add(Load(Png(SixteenBits, PngGray), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Format);
            formats.Add(Load(Png(SixteenBits, PngTrueColor), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Format);
            formats.Add(Load(Png(SixteenBits, PngTrueColorAlpha), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Format);
            formats.Add(Load(Png(EightBits, PngTrueColor), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Format);
            formats.Add(Load(Jpeg(1, 1, CmykComponents, EightBits), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Format);
            formats.Add(Load(Jpeg(1, 1, ColorComponents, EightBits), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Format);
        });

        await Assert.That(formats[0] == PixelFormats.Bgr32).IsTrue();
        await Assert.That(formats[1] == PixelFormats.Bgr32).IsTrue();
        await Assert.That(formats[2] == PixelFormats.Pbgra32).IsTrue();
        await Assert.That(formats[3] == PixelFormats.Bgr32).IsTrue();
        await Assert.That(formats[4] == PixelFormats.Bgr32).IsTrue();
        await Assert.That(formats[5] == PixelFormats.Bgr32).IsTrue();
    }

    /// <summary>BMP files of 16 bits keep Bgr555, and those of 24 bits take Bgr32.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BmpFormatsFollowTheRule()
    {
        PixelFormat? sixteen = null;
        PixelFormat? twentyFour = null;
        WithHost(() =>
        {
            sixteen = Load(Bmp(1, 1, SixteenBitBmp, 0, 0), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Format;
            twentyFour = Load(Bmp(1, 1, TwentyFourBitBmp, 0, 0), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Format;
        });

        await Assert.That(sixteen == PixelFormats.Bgr555).IsTrue();
        await Assert.That(twentyFour == PixelFormats.Bgr32).IsTrue();
    }

    /// <summary>An indexed PNG keeps its indexed format and its palette.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndexedImageKeepsFormatAndPalette()
    {
        PixelFormat? format = null;
        int? colors = null;
        WithHost(() =>
        {
            var image = Load(Png(PaletteWidth, 1, FourBits, PngIndexed, new byte[PaletteColors * PaletteEntry], null, 0), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            format = image.Format;
            colors = image.Palette?.Colors.Count;
        });

        await Assert.That(format == PixelFormats.Indexed4).IsTrue();
        await Assert.That(colors).IsEqualTo(PaletteColors);
    }

    /// <summary>The format read from the header before the first pixel read equals the format after decoding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HeaderFormatEqualsDecodedFormat()
    {
        int decodesBefore = -1;
        PixelFormat? beforeDecode = null;
        PixelFormat? afterDecode = null;
        var host = new CountingHost();
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var image = Load(Png(SixteenBits, PngTrueColor), BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
            beforeDecode = image.Format;
            decodesBefore = host.Decodes;
            image.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
            afterDecode = image.Format;
        });

        await Assert.That(decodesBefore).IsEqualTo(0);
        await Assert.That(beforeDecode == PixelFormats.Bgr32).IsTrue();
        await Assert.That(afterDecode == PixelFormats.Bgr32).IsTrue();
    }

    /// <summary>With PreservePixelFormat the image keeps the native format of the encoded pixels and no rendering format is chosen (BitmapCreateOptions.PreservePixelFormat).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservePixelFormatSkipsTheConversion()
    {
        PixelFormat? format = null;
        WithHost(() => format = Load(Png(SixteenBits, PngTrueColor), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Format);

        await Assert.That(format == PixelFormats.Rgb48).IsTrue();
    }

    /// <summary>Runs an action with a counting host registered.</summary>
    /// <param name="action">The action.</param>
    private static void WithHost(Action action) => BitmapMetadataTestImages.WithHost(new CountingHost(), action);
}
