// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks automatic palettes for supported encoded PNG sources.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class EncodedAutomaticPaletteContractTests
{
    /// <summary>Uses the original RGB channels, including those behind transparent pixels.</summary>
    /// <param name="threshold">The threshold percentage.</param>
    /// <param name="expectedBytes">The WPF indexed output.</param>
    /// <param name="image">Whether to load through <see cref="BitmapImage"/>.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0, "0120", false)]
    [Arguments(50.0, "3120", false)]
    [Arguments(0.0, "0120", true)]
    [Arguments(50.0, "3120", true)]
    public async Task RgbaPngPreservesPaletteAndPixels(double threshold, string expectedBytes, bool image)
    {
        const int Stride = 2;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAMAAAABCAYAAAAb4BS0AAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAAV" +
            "SURBVBhXY/jPwMDAwPC/geE/w38AGHcEfaa0DbYAAAAASUVORK5CYII=";
        BitmapSource source = LoadPng(Png, image);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed4, null!, threshold);
        Color[] expected = threshold > 0 ? [Colors.Red, Colors.Blue, Colors.Lime, Color.FromArgb(0, 0, 0, 0)] : [Colors.Red, Colors.Blue, Colors.Lime];
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedBytes);
    }

    /// <summary>Checks RGB transparency keys, including a key absent from the image.</summary>
    /// <param name="key">Zero means no key, one matches red, and two matches no pixels.</param>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expectedBytes">The WPF output.</param>
    /// <param name="image">Whether to load through BitmapImage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0.0, "012303", false)]
    [Arguments(0, 50.0, "012303", true)]
    [Arguments(1, 0.0, "012303", false)]
    [Arguments(1, 50.0, "412343", true)]
    [Arguments(2, 0.0, "012303", true)]
    [Arguments(2, 50.0, "012303", false)]
    public async Task RgbPngUsesItsTransparencyFormat(int key, double threshold, string expectedBytes, bool image)
    {
        const int Stride = 3;
        const string Opaque = "iVBORw0KGgoAAAANSUhEUgAAAAYAAAABCAIAAAByq0inAAAAFklEQVR42mP4z8DAAMY8ShZAmkfJAgAzhwTJdZGnjwAAAABJRU5ErkJggg==";
        const string RedKey = "iVBORw0KGgoAAAANSUhEUgAAAAYAAAABCAIAAAByq0inAAAABnRSTlMA/wAAAACkwsAdAAAAFklEQVR42mP4z8DAAMY8ShZAmkfJAgAzhwTJdZGnjwAAAABJRU5ErkJggg==";
        const string UnusedKey = "iVBORw0KGgoAAAANSUhEUgAAAAYAAAABCAIAAAByq0inAAAABnRSTlMABwAIAAmrSTKdAAAAFklEQVR42mP4z8DAAMY8ShZAmkfJAgAzhwTJdZGnjwAAAABJRU5ErkJggg==";
        const int UnusedKeyNumber = 2;
        const byte Red = 12;
        const byte Green = 34;
        const byte Blue = 56;
        string png = key switch { 0 => Opaque, 1 => RedKey, UnusedKeyNumber => UnusedKey, _ => throw new ArgumentOutOfRangeException(nameof(key)) };
        var bitmap = new FormatConvertedBitmap(LoadPng(png, image), PixelFormats.Indexed4, null!, threshold);
        Color other = Color.FromRgb(Red, Green, Blue);
        Color[] expected = key != 0 && threshold > 0 ? [Colors.Red, Colors.Lime, Colors.Blue, other, Color.FromArgb(0, 0, 0, 0)] : [Colors.Red, Colors.Lime, Colors.Blue, other];
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedBytes);
    }

    /// <summary>Checks opaque grayscale PNGs do not reserve transparency.</summary>
    /// <param name="threshold">The alpha threshold.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0)]
    [Arguments(50.0)]
    public async Task GrayPngUsesOpaquePalette(double threshold)
    {
        const int Stride = 4;
        const byte DarkGray = 64;
        const byte MidGray = 128;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAQAAAABCAAAAADcV1ARAAAADUlEQVR4nGNgcGj4DwACxAHAOL5hkQAAAABJRU5ErkJggg==";
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, true), PixelFormats.Indexed8, null!, threshold);
        Color[] expected = [Colors.Black, Color.FromRgb(DarkGray, DarkGray, DarkGray), Color.FromRgb(MidGray, MidGray, MidGray), Colors.White];
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo("00010203");
    }

    /// <summary>Checks that 16-bit RGB colors are projected before palette deduplication.</summary>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expectedBytes">The expected WPF output.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0, "20")]
    [Arguments(50.0, "20")]
    public async Task Rgb16PngProjectsAndDeduplicatesColors(double threshold, string expectedBytes)
    {
        const byte Red = 0x12;
        const byte Green = 0x56;
        const byte Blue = 0x9A;
        const byte Blue2 = 0x80;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAMAAAABEAIAAADEEl+gAAAAGUlEQVR4nGMQMgmrmLVHyBRE/v/PwNDAAABDxwdUo4tzRAAAAABJRU5ErkJggg==";
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, false), PixelFormats.Indexed1, null!, threshold);
        Color rgb = Color.FromRgb(Red, Green, Blue);
        Color[] expected = [rgb, Color.FromRgb(byte.MaxValue, 0, Blue2)];
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        byte[] actual = new byte[1];
        bitmap.CopyPixels(actual, 1, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedBytes);
    }

    /// <summary>Checks 16-bit transparency-key decoding with and without format preservation.</summary>
    /// <param name="preserve">Whether WPF retains the original pixel format.</param>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expectedBytes">The WPF indexed pixels.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0.0, "10")]
    [Arguments(false, 50.0, "90")]
    [Arguments(true, 0.0, "00")]
    [Arguments(true, 50.0, "40")]
    public async Task Rgb16TransparencyKeyRespectsSourceFormat(bool preserve, double threshold, string expectedBytes)
    {
        const byte Red = 0x12;
        const byte Green = 0x56;
        const byte Blue = 0x9A;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABEAIAAAAr0DSeAAAABnRSTlMSNFZ4mryJ5E7mAAAAE0lEQVR4nGMQMgmrmLVHyBREAgAazgTWDkmTfwAAAABJRU5ErkJggg==";
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, true, preserve), PixelFormats.Indexed2, null!, threshold);
        Color rgb = Color.FromRgb(Red, Green, Blue);
        Color transparent = Color.FromArgb(0, 0, 0, 0);
        Color[] expected = (preserve, threshold > 0) switch
        {
            (true, false) => [rgb],
            (true, true) => [rgb, transparent],
            (false, false) => [Colors.Black, rgb],
            _ => [Colors.Black, rgb, transparent],
        };
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        byte[] actual = new byte[1];
        bitmap.CopyPixels(actual, 1, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedBytes);
    }

    /// <summary>Checks the default 16-bit alpha conversion through premultiplied pixels.</summary>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expectedBytes">The WPF indexed pixels.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0, "000102020405")]
    [Arguments(50.0, "060602020606")]
    public async Task Rgba16PngUsesWpfPremultipliedSource(double threshold, string expectedBytes)
    {
        const int Stride = 6;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAYAAAABEAYAAACtWQOzAAAAK0lEQVR4nGMQYghjmMXAwAChGaF0A5T+/39GmbPi6rNGAv//NzAwMggwAADwLQxDs4YjYAAAAABJRU5ErkJggg==";
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, false), PixelFormats.Indexed8, null!, threshold);
        const int Components = 4;
        const int Green = 2;
        const int Blue = 3;
        byte[] expected = Convert.FromHexString(threshold > 0
            ? "FF000000FF0000FFFF115599FF12569AFF9842ADFFFF7F0000000000"
            : "FF000000FF0000FFFF115599FF12569AFF9842ADFFFF7F00");
        var colors = bitmap.Palette!.Colors;
        await Assert.That(colors.Count).IsEqualTo(expected.Length / Components);
        for (int index = 0; index < colors.Count; index++)
        {
            int offset = index * Components;
            Color color = colors[index];
            await Assert.That(color).IsEqualTo(Color.FromArgb(expected[offset], expected[offset + 1], expected[offset + Green], expected[offset + Blue]));
        }

        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedBytes);
    }

    /// <summary>Checks premultiplied source conversion with a supplied palette.</summary>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expectedBytes">The WPF indexed pixels.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0, "000101000302")]
    [Arguments(50.0, "040401000404")]
    public async Task Rgba16PngWithSuppliedPaletteUsesPremultipliedSource(double threshold, string expectedBytes)
    {
        const int Stride = 6;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAYAAAABEAYAAACtWQOzAAAAK0lEQVR4nGMQYghjmMXAwAChGaF0A5T+/39GmbPi6rNGAv//NzAwMggwAADwLQxDs4YjYAAAAABJRU5ErkJggg==";
        var palette = new BitmapPalette([Colors.Black, Colors.Blue, Colors.Red, Colors.White, Color.FromArgb(0, 0, 0, 0)]);
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, false), PixelFormats.Indexed8, palette, threshold);
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedBytes);
    }

    /// <summary>Checks straight-alpha conversion of the default premultiplied PNG source.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Rgba16PngConvertsToBgra32()
    {
        const int Stride = 24;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAYAAAABEAYAAACtWQOzAAAAK0lEQVR4nGMQYghjmMXAwAChGaF0A5T+/39GmbPi6rNGAv//NzAwMggwAADwLQxDs4YjYAAAAABJRU5ErkJggg==";
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, false), PixelFormats.Bgra32, null!, 0);
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo("00000000FF000001995511809A5612FFAD429832007FFF10");
    }

    /// <summary>Checks preserving sixteen-bit straight-alpha source colors.</summary>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expectedBytes">The WPF indexed pixels.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0, "000000000102")]
    [Arguments(50.0, "030300000303")]
    public async Task Rgba16PngPreservesOriginalSourceFormat(double threshold, string expectedBytes)
    {
        const int Stride = 6;
        const int Green = 4;
        const int Blue = 5;
        const int ThirdRed = 6;
        const int ThirdGreen = 7;
        const int ThirdBlue = 8;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAYAAAABEAYAAACtWQOzAAAAK0lEQVR4nGMQYghjmMXAwAChGaF0A5T+/39GmbPi6rNGAv//NzAwMggwAADwLQxDs4YjYAAAAABJRU5ErkJggg==";
        byte[] values = Convert.FromHexString("12569A9843ABFF8001");
        Color first = Color.FromRgb(values[0], values[1], values[2]);
        Color second = Color.FromRgb(values[3], values[Green], values[Blue]);
        Color third = Color.FromRgb(values[ThirdRed], values[ThirdGreen], values[ThirdBlue]);
        Color[] expected = threshold > 0 ? [first, second, third, Color.FromArgb(0, 0, 0, 0)] : [first, second, third];
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, true, true), PixelFormats.Indexed8, null!, threshold);
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedBytes);
    }

    /// <summary>Checks grayscale-alpha PNG palette generation for both source formats.</summary>
    /// <param name="depth">The PNG sample depth.</param>
    /// <param name="preserve">Whether to retain the PNG pixel format.</param>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expectedColors">The WPF opaque gray palette bytes.</param>
    /// <param name="expectedPixels">The WPF indexed pixels.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(8, false, 0.0, "00285078A0C8F0", "00010203040506")]
    [Arguments(8, true, 50.0, "00285078A0C8F0", "07070703040506")]
    [Arguments(16, false, 0.0, "007899BCDE", "00000001020304")]
    [Arguments(16, false, 50.0, "007899BCDE", "05050505020304")]
    [Arguments(16, true, 0.0, "123456789ABCDE", "00010203040506")]
    [Arguments(16, true, 50.0, "123456789ABCDE", "07070707040506")]
    public async Task GrayAlphaPngMatchesWpfPalette(int depth, bool preserve, double threshold, string expectedColors, string expectedPixels)
    {
        const int Stride = 7;
        const int EightBits = 8;
        const string Gray8 = "iVBORw0KGgoAAAANSUhEUgAAAAcAAAABCAQAAAC4AnxFAAAAF0lEQVR42mNgYNBgDKivaFjQeOLfh/8AIA8Gx9Sij+wAAAAASUVORK5CYII=";
        const string Gray16 = "iVBORw0KGgoAAAANSUhEUgAAAAcAAAABEAQAAADokqAGAAAAJklEQVR42mMQMmFgMAlj+B9WwchQMav+/6w9DQx77v1nuPfh/38AjLANaliEPREAAAAASUVORK5CYII=";
        var bitmap = new FormatConvertedBitmap(LoadPng(depth == EightBits ? Gray8 : Gray16, true, preserve), PixelFormats.Indexed8, null!, threshold);
        byte[] grays = Convert.FromHexString(expectedColors);
        var expected = new List<Color>();
        foreach (byte gray in grays)
        {
            expected.Add(Color.FromRgb(gray, gray, gray));
        }

        if (threshold > 0)
        {
            expected.Add(Color.FromArgb(0, 0, 0, 0));
        }

        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedPixels);
    }

    /// <summary>Checks default and preserved sixteen-bit grayscale-alpha projection.</summary>
    /// <param name="preserve">Whether to retain the PNG pixel format.</param>
    /// <param name="expected">The WPF BGRA bytes.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false, "0000000000000000000000017878787F99999980BCBCBCFFDEDEDEFF")]
    [Arguments(true, "1212120034343400565656017878787F9A9A9A80BCBCBCFFDEDEDEFF")]
    public async Task GrayAlpha16PngConvertsToBgra32(bool preserve, string expected)
    {
        const int Stride = 28;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAcAAAABEAQAAADokqAGAAAAJklEQVR42mMQMmFgMAlj+B9WwchQMav+/6w9DQx77v1nuPfh/38AjLANaliEPREAAAAASUVORK5CYII=";
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, true, preserve), PixelFormats.Bgra32, null!, 0);
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expected);
    }

    /// <summary>Checks packed conversion and cropped copying from grayscale-alpha decoder frames.</summary>
    /// <param name="wide">Whether the input uses sixteen-bit samples.</param>
    /// <param name="expectedFull">The WPF full-image bytes.</param>
    /// <param name="expectedCrop">The WPF cropped bytes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, "FC54", "C5")]
    [Arguments(true, "FF14", "F1")]
    public async Task GrayAlphaPngUsesSuppliedPackedPalette(bool wide, string expectedFull, string expectedCrop)
    {
        const int FullStride = 2;
        const int CropX = 2;
        const int CropWidth = 4;
        const int Threshold = 50;
        const string Gray8 = "iVBORw0KGgoAAAANSUhEUgAAAAcAAAABCAQAAAC4AnxFAAAAF0lEQVR42mNgYNBgDKivaFjQeOLfh/8AIA8Gx9Sij+wAAAAASUVORK5CYII=";
        const string Gray16 = "iVBORw0KGgoAAAANSUhEUgAAAAcAAAABEAQAAADokqAGAAAAJklEQVR42mMQMmFgMAlj+B9WwchQMav+/6w9DQx77v1nuPfh/38AjLANaliEPREAAAAASUVORK5CYII=";
        var palette = new BitmapPalette([Colors.Black, Colors.White, Colors.Red, Color.FromArgb(0, 0, 0, 0)]);
        var bitmap = new FormatConvertedBitmap(LoadPng(wide ? Gray16 : Gray8, false), PixelFormats.Indexed2, palette, Threshold);
        byte[] full = new byte[FullStride];
        bitmap.CopyPixels(full, FullStride, 0);
        await Assert.That(Convert.ToHexString(full)).IsEqualTo(expectedFull);
        byte[] crop = new byte[1];
        bitmap.CopyPixels(new(CropX, 0, CropWidth, 1), crop, 1, 0);
        await Assert.That(Convert.ToHexString(crop)).IsEqualTo(expectedCrop);
    }

    /// <summary>Checks eight-bit grayscale-alpha decoder output.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task GrayAlpha8PngConvertsToBgra32()
    {
        const int Stride = 28;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAcAAAABCAQAAAC4AnxFAAAAF0lEQVR42mNgYNBgDKivaFjQeOLfh/8AIA8Gx9Sij+wAAAAASUVORK5CYII=";
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, false), PixelFormats.Bgra32, null!, 0);
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo("00000000282828015050507F78787880A0A0A081C8C8C8FEF0F0F0FF");
    }

    /// <summary>Checks full-precision grayscale transparency keys and palette generation.</summary>
    /// <param name="unused">Whether the transparency key is absent from the source samples.</param>
    /// <param name="preserve">Whether to preserve the source pixel format.</param>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expectedPixels">The expected WPF indexed pixels.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, 0.0, "00000000000000000200030205050505")]
    [Arguments(false, true, 0.0, "00000000000000000203030205050505")]
    [Arguments(false, false, 50.0, "00000000000000000206030205050505")]
    [Arguments(false, true, 50.0, "00000000000000000206030205050505")]
    [Arguments(true, false, 50.0, "00000000000000000203030205050505")]
    [Arguments(true, true, 50.0, "00000000000000000203030205050505")]
    public async Task Gray16TransparencyKeyProducesWpfPalette(bool unused, bool preserve, double threshold, string expectedPixels)
    {
        const int Width = 16;
        const string UsedKey = "iVBORw0KGgoAAAANSUhEUgAAABAAAAABEAAAAACigq3AAAAAAnRSTlOAAE0QVXMAAAAgSURBVHicBcGBAQAwDIIwvFz3eFkCEMp4GJI61u0UTz+MiA14f6b94wAAAABJRU5ErkJggg==";
        const string UnusedKey = "iVBORw0KGgoAAAANSUhEUgAAABAAAAABEAAAAACigq3AAAAAAnRSTlOAAToXZeUAAAAgSURBVHicBcGBAQAwDIIwvFz3eFkCEMp4GJI61u0UTz+MiA14f6b94wAAAABJRU5ErkJggg==";
        var bitmap = new FormatConvertedBitmap(LoadPng(unused ? UnusedKey : UsedKey, true, preserve), PixelFormats.Indexed8, null!, threshold);
        byte[] grays = Convert.FromHexString("00017F80FEFF");
        var expected = new List<Color>();
        foreach (byte gray in grays)
        {
            expected.Add(Color.FromRgb(gray, gray, gray));
        }

        if (threshold > 0)
        {
            expected.Add(Color.FromArgb(0, 0, 0, 0));
        }

        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        byte[] actual = new byte[Width];
        bitmap.CopyPixels(actual, Width, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedPixels);
    }

    /// <summary>Checks the key's hidden gray channel when converting to BGRA.</summary>
    /// <param name="preserve">Whether to preserve the source pixel format.</param>
    /// <param name="expectedGray">The expected gray channel for the keyed pixel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(true, 128)]
    public async Task Gray16TransparencyKeyRespectsPixelFormat(bool preserve, byte expectedGray)
    {
        const int Width = 16;
        const int Channels = 4;
        const int KeyPixel = 9;
        const int AlphaOffset = 3;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAABAAAAABEAAAAACigq3AAAAAAnRSTlOAAE0QVXMAAAAgSURBVHicBcGBAQAwDIIwvFz3eFkCEMp4GJI61u0UTz+MiA14f6b94wAAAABJRU5ErkJggg==";
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, true, preserve), PixelFormats.Bgra32, null!, 0);
        byte[] pixels = new byte[Width * Channels];
        bitmap.CopyPixels(pixels, pixels.Length, 0);
        const int Offset = KeyPixel * Channels;
        await Assert.That(pixels[Offset]).IsEqualTo(expectedGray);
        await Assert.That(pixels[Offset + AlphaOffset]).IsEqualTo((byte)0);
        await Assert.That(pixels[Offset + Channels + AlphaOffset]).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Checks supplied-palette conversion of a grayscale transparency key.</summary>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expected">The WPF output indices.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0.0, "01010101010101010201020203030303")]
    [Arguments(50.0, "01010101010101010200020203030303")]
    public async Task Gray16TransparencyKeyUsesSuppliedPalette(double threshold, string expected)
    {
        const int Width = 16;
        const byte Gray = 128;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAABAAAAABEAAAAACigq3AAAAAAnRSTlOAAE0QVXMAAAAgSURBVHicBcGBAQAwDIIwvFz3eFkCEMp4GJI61u0UTz+MiA14f6b94wAAAABJRU5ErkJggg==";
        var palette = new BitmapPalette([Color.FromArgb(0, Gray, Gray, Gray), Colors.Black, Color.FromRgb(Gray, Gray, Gray), Colors.White]);
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, false), PixelFormats.Indexed8, palette, threshold);
        byte[] pixels = new byte[Width];
        bitmap.CopyPixels(pixels, Width, 0);
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(expected);
    }

    /// <summary>Loads a PNG through the requested public source path.</summary>
    /// <param name="base64">The encoded PNG.</param>
    /// <param name="image">Whether to create a BitmapImage.</param>
    /// <param name="preserve">Whether to retain the original pixel format.</param>
    /// <returns>The loaded source.</returns>
    private static BitmapSource LoadPng(string base64, bool image, bool preserve = false)
    {
        byte[] encoded = Convert.FromBase64String(base64);
        using var stream = new MemoryStream(encoded);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        if (image)
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.StreamSource = stream;
            bitmap.CreateOptions = preserve ? BitmapCreateOptions.PreservePixelFormat : BitmapCreateOptions.None;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            return bitmap;
        }

#if WPF_ORACLE
        return new PngBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
#else
        return ImageServices.Decoder.Decode(encoded);
#endif
    }
}
