// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Native WPF 11 contracts for cache reads at common tile boundaries.</summary>
public sealed class CachedBitmapNativeContractTests
{
    /// <summary>Resolution of the test images.</summary>
    private const int Dpi = 96;

    /// <summary>Bytes per BGRA pixel.</summary>
    private const int Channels = 4;

    /// <summary>Number of scanlines.</summary>
    private const int Rows = 3;

    /// <summary>Reads the final pixel beyond adjacent power-of-two boundaries for every cache policy.</summary>
    /// <param name="width">The source width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(63)]
    [Arguments(64)]
    [Arguments(65)]
    [Arguments(127)]
    [Arguments(128)]
    [Arguments(129)]
    [Arguments(255)]
    [Arguments(256)]
    [Arguments(257)]
    public async Task FinalPixelIsPreservedAcrossCacheBoundaries(int width)
    {
        const int PatternStep = 13;
        foreach (var policy in new[] { BitmapCacheOption.None, BitmapCacheOption.OnDemand, BitmapCacheOption.OnLoad })
        {
            var source = new WriteableBitmap(width, Rows, Dpi, Dpi, PixelFormats.Bgra32, null);
            var pixels = new byte[width * Rows * Channels];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = unchecked((byte)(i * PatternStep));
            }

            source.WritePixels(new(0, 0, width, Rows), pixels, width * Channels, 0);
            var cached = new CachedBitmap(source, BitmapCreateOptions.PreservePixelFormat, policy);
            var actual = new byte[Channels];
            cached.CopyPixels(new(width - 1, Rows - 1, 1, 1), actual, Channels, 0);
            await Assert.That(actual.AsSpan().SequenceEqual(pixels.AsSpan(pixels.Length - Channels))).IsTrue();
        }
    }

    /// <summary>Frozen caches retain native access to a mutable source across dispatcher boundaries.</summary>
    /// <param name="policy">The cache policy.</param>
    /// <param name="expected">The native pixels after updating the source.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCacheOption.None, "0A141EFF")]
    [Arguments(BitmapCacheOption.OnDemand, "0A141EFF")]
    [Arguments(BitmapCacheOption.OnLoad, "010203FF")]
    public async Task FrozenDeferredCacheReadsUpdatedSourceOnAnotherThread(BitmapCacheOption policy, string expected)
    {
        var source = new WriteableBitmap(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null);
        source.WritePixels(new(0, 0, 1, 1), Convert.FromHexString("010203FF"), Channels, 0);
        var cached = new CachedBitmap(source, BitmapCreateOptions.None, policy);
        cached.Freeze();
        source.WritePixels(new(0, 0, 1, 1), Convert.FromHexString("0A141EFF"), Channels, 0);
        string? actual = null;
        Exception? failure = null;
        var reader = new Thread(() =>
        {
            try
            {
                var pixels = new byte[Channels];
                cached.CopyPixels(pixels, Channels, 0);
                actual = Convert.ToHexString(pixels);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        reader.Start();
        reader.Join();
        await Assert.That(failure).IsNull();
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Color context processing respects preservation and ignore flags.</summary>
    /// <param name="policy">The cache policy.</param>
    /// <param name="options">The creation flags.</param>
    /// <param name="expectedFormat">The native output format.</param>
    /// <param name="expectedPixels">The native output pixels.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCacheOption.OnDemand, BitmapCreateOptions.None, "Bgr32", "000000FF09131DFF")]
    [Arguments(BitmapCacheOption.OnLoad, BitmapCreateOptions.None, "Bgr32", "000000FF09131DFF")]
    [Arguments(BitmapCacheOption.OnDemand, BitmapCreateOptions.PreservePixelFormat, "Bgr24", "0102030A141E")]
    [Arguments(BitmapCacheOption.OnLoad, BitmapCreateOptions.PreservePixelFormat, "Bgr24", "0102030A141E")]
    [Arguments(BitmapCacheOption.OnDemand, BitmapCreateOptions.IgnoreColorProfile, "Bgr32", "010203FF0A141EFF")]
    [Arguments(BitmapCacheOption.OnLoad, BitmapCreateOptions.IgnoreColorProfile, "Bgr32", "010203FF0A141EFF")]
    [Arguments(BitmapCacheOption.None, BitmapCreateOptions.None, "Bgr24", "0102030A141E")]
    [Arguments(BitmapCacheOption.None, BitmapCreateOptions.PreservePixelFormat, "Bgr24", "0102030A141E")]
    [Arguments(BitmapCacheOption.None, BitmapCreateOptions.IgnoreColorProfile, "Bgr24", "0102030A141E")]
    public async Task FrameColorContextHonorsCreationFlags(BitmapCacheOption policy, BitmapCreateOptions options, string expectedFormat, string expectedPixels)
    {
        const int Width = 2;
        const int Stride = 6;
        const int BitsPerByte = 8;
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Bgr24, null, Convert.FromHexString("0102030A141E"), Stride);
        var contexts = new System.Collections.ObjectModel.ReadOnlyCollection<ColorContext>([new ColorContext(PixelFormats.Bgra32)]);
        var frame = BitmapFrame.Create(source, null, null, contexts);
        var cached = new CachedBitmap(frame, options, policy);
        var pixels = new byte[cached.PixelWidth * cached.Format.BitsPerPixel / BitsPerByte];
        cached.CopyPixels(pixels, pixels.Length, 0);
        await Assert.That(cached.Format.ToString()).IsEqualTo(expectedFormat);
        if (!OperatingSystem.IsWindows() && policy != BitmapCacheOption.None && options == BitmapCreateOptions.None)
        {
            // The managed sRGB transform preserves the original straight channels.
            expectedPixels = "010203FF0A141EFF";
        }

        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(expectedPixels);
    }
}
