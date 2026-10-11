// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Tests the median cut palette of <see cref="BitmapPalette"/> and of automatic indexed conversion.</summary>
public sealed class MedianCutPaletteTests
{
    /// <summary>The gray levels of the four clusters.</summary>
    private const string ClusterValues = "0 10 250 255";

    /// <summary>The number of pixels of each colour in the cluster image.</summary>
    private const int Repeat = 10;

    /// <summary>The number of palette colours for the merged palette.</summary>
    private const int Pair = 2;

    /// <summary>The offset of red in a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of alpha in a BGRA pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The number of pixels of the pattern image.</summary>
    private const int PatternPixels = 64;

    /// <summary>An exact palette holds every colour in order of first appearance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColoursThatFitAreKeptExactly()
    {
        const int Capacity = 8;
        BitmapPalette palette = new(CreateClusters(), Capacity);
        await Assert.That(Grays(palette).SequenceEqual(PixelFormatTestData.Ints(ClusterValues))).IsTrue();
    }

    /// <summary>Too many colours are merged into the population-weighted centroids of the median cut boxes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TooManyColoursAreMergedByMedianCut()
    {
        BitmapPalette palette = new(CreateClusters(), Pair);
        await Assert.That(Grays(palette).SequenceEqual(PixelFormatTestData.Ints("5 253"))).IsTrue();
    }

    /// <summary>The weight of a colour moves its box centroid and a single colour cannot be split.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CentroidsAreWeightedByPixelCount()
    {
        const int Largest = 256;
        const int Expected = 25;
        byte[] pixels = PixelFormatTestData.Bytes("0 0 0 255 0 0 0 255 0 0 0 255 100 100 100 255");
        var source = PixelFormatTestData.Create(PixelFormats.Bgra32, (pixels.Length / sizeof(int), 1), pixels);
        BitmapPalette one = new(source, 1);
        await Assert.That(one.Colors.Count).IsEqualTo(1);
        await Assert.That(one.Colors[0]).IsEqualTo(Color.FromRgb(Expected, Expected, Expected));
        BitmapPalette many = new(source, Largest);
        await Assert.That(many.Colors.Count).IsEqualTo(Pair);
    }

    /// <summary>The palette is the same every time it is built.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MedianCutIsDeterministic()
    {
        const int Seed = 5;
        const int Colours = 4;
        byte[] pixels = PixelFormatTestData.Pattern(PatternPixels * sizeof(int), Seed);
        var source = PixelFormatTestData.Create(PixelFormats.Bgra32, (PatternPixels, 1), pixels);
        BitmapPalette first = new(source, Colours);
        BitmapPalette second = new(source, Colours);
        await Assert.That(first.Colors.Count).IsEqualTo(Colours);
        await Assert.That(first.Colors.SequenceEqual(second.Colors)).IsTrue();
    }

    /// <summary>An automatic indexed conversion of a many-coloured image builds an optimal palette instead of failing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticIndexedConversionQuantizes()
    {
        const byte Dark = 100;
        const byte Light = 200;
        var converted = new FormatConvertedBitmap(CreateClusters(), PixelFormats.Indexed1, null, 0);
        await Assert.That(converted.Palette!.Colors.Count).IsEqualTo(PixelFormatTestData.Ints("5 253").Length);
        byte[] back = PixelFormatTestData.ConvertBytes(converted, PixelFormats.Bgra32);
        await Assert.That(back[0]).IsLessThan(Dark);
        await Assert.That(back[^sizeof(int)]).IsGreaterThan(Light);
    }

    /// <summary>The palette size limits of WPF still apply.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PaletteSizeLimitsApply()
    {
        const int TooMany = 257;
        BitmapSource source = CreateClusters();
        await Assert.That(() => new BitmapPalette(source, 0)).Throws<InvalidOperationException>();
        await Assert.That(() => new BitmapPalette(source, TooMany)).Throws<InvalidOperationException>();
    }

    /// <summary>Creates an image with four gray clusters of ten pixels each.</summary>
    /// <returns>The bitmap.</returns>
    private static BitmapSource CreateClusters()
    {
        int[] values = PixelFormatTestData.Ints(ClusterValues);
        byte[] pixels = new byte[values.Length * Repeat * sizeof(int)];
        for (int i = 0; i < pixels.Length; i += sizeof(int))
        {
            byte value = (byte)values[i / sizeof(int) / Repeat];
            pixels[i] = value;
            pixels[i + 1] = value;
            pixels[i + RedOffset] = value;
            pixels[i + AlphaOffset] = byte.MaxValue;
        }

        return PixelFormatTestData.Create(PixelFormats.Bgra32, (values.Length * Repeat, 1), pixels);
    }

    /// <summary>Gets the gray level of each gray palette entry.</summary>
    /// <param name="palette">The palette.</param>
    /// <returns>The red channel of each entry.</returns>
    private static int[] Grays(BitmapPalette palette)
    {
        int[] grays = new int[palette.Colors.Count];
        for (int i = 0; i < grays.Length; i++)
        {
            grays[i] = palette.Colors[i].R;
        }

        return grays;
    }
}
