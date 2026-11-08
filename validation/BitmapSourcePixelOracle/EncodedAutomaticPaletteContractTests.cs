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

    /// <summary>Loads a PNG through the requested public source path.</summary>
    /// <param name="base64">The encoded PNG.</param>
    /// <param name="image">Whether to create a BitmapImage.</param>
    /// <returns>The loaded source.</returns>
    private static BitmapSource LoadPng(string base64, bool image)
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
