// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks the optional creation-options decoder contract.</summary>
[NotInParallel]
public sealed class ImageDecoderOptionsTests
{
    /// <summary>Passes effective creation options to an options-aware host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapImagePassesOptionsToAwareDecoder()
    {
        var decoder = new OptionsDecoder();
        ImageServices.Decoder = decoder;
        try
        {
            await using var stream = new MemoryStream([1]);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.StreamSource = stream;
            bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            bitmap.EndInit();
            await Assert.That(decoder.Options).IsEqualTo(BitmapCreateOptions.PreservePixelFormat);
            await Assert.That(decoder.OptionlessCalls).IsEqualTo(0);
            await Assert.That(bitmap.Format).IsEqualTo(PixelFormats.Bgra32);
        }
        finally
        {
            ImageServices.Decoder = new SkiaImageDecoder();
        }
    }

    /// <summary>Continues to use optionless decoding for legacy hosts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapImageSupportsLegacyDecoder()
    {
        var decoder = new LegacyDecoder();
        ImageServices.Decoder = decoder;
        try
        {
            await using var stream = new MemoryStream([1]);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.StreamSource = stream;
            bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            bitmap.EndInit();
            await Assert.That(decoder.Calls).IsEqualTo(1);
            await Assert.That(bitmap.Format).IsEqualTo(PixelFormats.Bgra32);
        }
        finally
        {
            ImageServices.Decoder = new SkiaImageDecoder();
        }
    }

    /// <summary>Does not repeat an encoded-only decode, but lets a replacement host provide pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedSnapshotOnlyRetriesWithADifferentDecoder()
    {
        var original = new EncodedOnlyDecoder();
        var replacement = new LegacyDecoder();
        ImageServices.Decoder = original;
        try
        {
            var bitmap = original.Decode([1]);
            var pixels = (RPF.Presentation.IBgraBitmapPixels)bitmap.Clone();
            await Assert.That(pixels.HasBgra32Pixels).IsFalse();
            await Assert.That(original.Calls).IsEqualTo(1);

            ImageServices.Decoder = replacement;
            await Assert.That(pixels.HasBgra32Pixels).IsTrue();
            await Assert.That(replacement.Calls).IsEqualTo(1);
        }
        finally
        {
            ImageServices.Decoder = new SkiaImageDecoder();
        }
    }

    /// <summary>Creates a small initialized bitmap for decoder probes.</summary>
    /// <returns>The decoded snapshot.</returns>
    private static BitmapSource Snapshot()
    {
        const int Dpi = 96;
        const int Stride = 4;
        byte[] pixels = [0, 0, 0, 255];
        return BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Stride);
    }

    /// <summary>A legacy optionless decoder.</summary>
    private sealed class LegacyDecoder : IImageDecoder
    {
        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes)
        {
            Calls++;
            return Snapshot();
        }
    }

    /// <summary>A decoder that only validates its input and retains encoded data.</summary>
    private sealed class EncodedOnlyDecoder : IImageDecoder
    {
        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes)
        {
            const int Dpi = 96;
            Calls++;
            return RPF.Presentation.BitmapSourceHost.CreateEncodedOnly(encodedBytes, 1, 1, Dpi, Dpi, this);
        }
    }

    /// <summary>A decoder that records requested options.</summary>
    private sealed class OptionsDecoder : IImageDecoderWithOptions
    {
        /// <summary>Gets the options passed by BitmapImage.</summary>
        public BitmapCreateOptions Options { get; private set; }

        /// <summary>Gets the number of optionless calls.</summary>
        public int OptionlessCalls { get; private set; }

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes)
        {
            OptionlessCalls++;
            return Snapshot();
        }

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options)
        {
            Options = options;
            return Snapshot();
        }
    }
}
