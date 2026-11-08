// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks WPF's automatic palette for images whose distinct colors fit.</summary>
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class AutomaticIndexedPaletteContractTests
{
    /// <summary>Preserves the first-seen order across rows, ignoring alpha when collecting colors.</summary>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="reserve">Whether transparency occupies a palette entry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0, false)]
    [Arguments(double.NaN, false)]
    [Arguments(double.Epsilon, true)]
    [Arguments(50.0, true)]
    public async Task ColorsAreCollectedInPixelOrder(double threshold, bool reserve)
    {
        const int Dpi = 96;
        const int Stride = 12;
        const int Width = 3;
        const int Height = 2;
        byte[] pixels = [0, 0, 255, 0, 255, 0, 0, 255, 0, 0, 255, 255,
            0, 255, 0, 128, 255, 0, 0, 32, 0, 255, 0, 255];
        var source = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Stride);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed8, null!, threshold);
        Color[] expected = reserve ? [Colors.Red, Colors.Blue, Colors.Lime, Color.FromArgb(0, 0, 0, 0)] : [Colors.Red, Colors.Blue, Colors.Lime];
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        await Assert.That(bitmap.DestinationPalette).IsNull();
    }

    /// <summary>Checks generated indexed data and threshold masking.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedPaletteDrivesIndexedPixels()
    {
        const int Dpi = 96;
        const int Threshold = 50;
        const int Width = 3;
        byte[] pixels = [0, 0, 255, 255, 255, 0, 0, 0, 0, 0, 255, 255];
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, pixels.Length);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed2, null!, Threshold);
        byte[] output = new byte[1];
        bitmap.CopyPixels(output, 1, 0);
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual([Colors.Red, Colors.Blue, Color.FromArgb(0, 0, 0, 0)])).IsTrue();
        await Assert.That(output[0]).IsEqualTo((byte)0x20);
    }

    /// <summary>Opaque source formats do not reserve a transparent entry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpaqueSourceUsesFullCapacityWithThreshold()
    {
        const int Dpi = 96;
        const int Threshold = 50;
        const int Width = 2;
        byte[] pixels = [0, 255];
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Gray8, null, pixels, pixels.Length);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed1, null!, Threshold);
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual([Colors.Black, Colors.White])).IsTrue();
        byte[] output = new byte[1];
        bitmap.CopyPixels(output, 1, 0);
        await Assert.That(output[0]).IsEqualTo((byte)0x40);
    }

    /// <summary>Indexed input reserves transparency even when its palette is opaque.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndexedSourceReservesTransparency()
    {
        const int Dpi = 96;
        const int Width = 2;
        byte[] pixels = [0x80];
        BitmapPalette palette = new([Colors.Blue, Colors.Red]);
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Indexed1, palette, pixels, 1);
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Indexed2, null!, double.Epsilon);
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual([Colors.Red, Colors.Blue, Color.FromArgb(0, 0, 0, 0)])).IsTrue();
    }

#if !WPF_ORACLE
    /// <summary>Rejects unimplemented adaptive palette generation instead of guessing.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task TooManyColorsAreNotSilentlyQuantized()
    {
        const int Dpi = 96;
        const int Width = 2;
        byte[] pixels = [0, 0, 255, 255, 255, 0, 0, 255];
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, pixels.Length);
        await Assert.That(() => new FormatConvertedBitmap(source, PixelFormats.Indexed1, null!, double.Epsilon)).Throws<NotSupportedException>();
    }
#endif
}
