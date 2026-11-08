// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks automatic palettes for encoded RGBA PNG sources.</summary>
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
        byte[] encoded = Convert.FromBase64String(Png);
        await using var stream = new MemoryStream(encoded);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        BitmapSource source;
        if (image)
        {
            var bitmapImage = new BitmapImage();
            bitmapImage.BeginInit();
            bitmapImage.StreamSource = stream;
            bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
            bitmapImage.EndInit();
            source = bitmapImage;
        }
        else
        {
#if WPF_ORACLE
            source = new PngBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
#else
            source = ImageServices.Decoder.Decode(encoded);
#endif
        }

        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed4, null!, threshold);
        Color[] expected = threshold > 0 ? [Colors.Red, Colors.Blue, Colors.Lime, Color.FromArgb(0, 0, 0, 0)] : [Colors.Red, Colors.Blue, Colors.Lime];
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        byte[] actual = new byte[Stride];
        bitmap.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedBytes);
    }
}
