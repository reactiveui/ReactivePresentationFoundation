// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks that decoded pixels are converted through the embedded color profile, and that IgnoreColorProfile and the cache option None skip it.</summary>
[NotInParallel]
public sealed class ImageLoadColorProfileTests
{
    /// <summary>The gamma of the linear test profile.</summary>
    private const double LinearGamma = 1.0;

    /// <summary>The value of the gray test pixel.</summary>
    private const byte Gray = 128;

    /// <summary>The number of bytes in a BGRA pixel.</summary>
    private const int PixelStride = 4;

    /// <summary>The test image resolution.</summary>
    private const int Dpi = 96;

    /// <summary>The size of the degenerate profile.</summary>
    private const int DegenerateSize = 300;

    /// <summary>The offset of the signature in a profile header.</summary>
    private const int SignatureOffset = 36;

    /// <summary>The XYZ of the red colorant of sRGB under D50.</summary>
    private static readonly float[] Red = [0.4360F, 0.2225F, 0.0139F];

    /// <summary>The XYZ of the green colorant of sRGB under D50.</summary>
    private static readonly float[] Green = [0.3851F, 0.7169F, 0.0971F];

    /// <summary>The XYZ of the blue colorant of sRGB under D50.</summary>
    private static readonly float[] Blue = [0.1431F, 0.0606F, 0.7141F];

    /// <summary>The pixel data of the gray test bitmap.</summary>
    private static readonly byte[] GrayPixel = [Gray, Gray, Gray, byte.MaxValue];

    /// <summary>A gray pixel in a linear profile is brighter in sRGB.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertAppliesTheProfile()
    {
        var context = ColorContext.TryCreateEmbedded(LinearProfile())!;
        var source = Pixel();
        var converted = ColorProfileConversion.Convert(source, context);

        await Assert.That(ReferenceEquals(converted, source)).IsFalse();
        await Assert.That(PixelFormatTestData.Copy(converted)[0]).IsNotEqualTo(Gray);
    }

    /// <summary>Without a profile the source is returned as it is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertWithoutContextReturnsTheSource()
    {
        var source = Pixel();
        await Assert.That(ReferenceEquals(ColorProfileConversion.Convert(source, null), source)).IsTrue();
    }

    /// <summary>A profile that cannot convert leaves the pixels as they are, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertWithUnusableProfileKeepsThePixels()
    {
        var bytes = new byte[DegenerateSize];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes, DegenerateSize);
        "acsp"u8.CopyTo(bytes.AsSpan(SignatureOffset));
        var source = Pixel();
        var converted = ColorProfileConversion.Convert(source, ColorContext.TryCreateEmbedded(bytes)!);

        await Assert.That(PixelFormatTestData.Copy(converted)[0]).IsEqualTo(Gray);
    }

    /// <summary>The first profile of a JPEG is read and a JPEG without one gives null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadFirstContextFindsTheJpegProfile()
    {
        var with = ColorProfileConversion.ReadFirstContext(JpegWithProfile());
        var without = ColorProfileConversion.ReadFirstContext(BitmapMetadataTestImages.Jpeg(BitmapMetadataTestImages.JfifSegment()));

        await Assert.That(with is not null).IsTrue();
        await Assert.That(without is null).IsTrue();
    }

    /// <summary>The profile of a JPEG belongs to its frame; the decoder has no color contexts of its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegProfileBelongsToTheFrameNotTheDecoder()
    {
        var frameCount = -1;
        var decoderHasContexts = true;
        BitmapMetadataTestImages.WithDecoder(JpegWithProfile(), 1, decoder =>
        {
            frameCount = decoder.Frames[0].ColorContexts?.Count ?? 0;
            decoderHasContexts = decoder.ColorContexts is not null;
        });
        await Assert.That(frameCount).IsEqualTo(1);
        await Assert.That(decoderHasContexts).IsFalse();
    }

    /// <summary>A decoded frame is converted through its profile by default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameIsConvertedByDefault()
    {
        await Assert.That(FirstPixelOfFrame(BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).IsNotEqualTo(Gray);
    }

    /// <summary>IgnoreColorProfile and the cache option None leave the pixels of the frame alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameIsNotConvertedWhenSkipped()
    {
        await Assert.That(FirstPixelOfFrame(BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad)).IsEqualTo(Gray);
        await Assert.That(FirstPixelOfFrame(BitmapCreateOptions.None, BitmapCacheOption.None)).IsEqualTo(Gray);
    }

    /// <summary>A CachedBitmap of a decoded frame is converted once: the frame is already color corrected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachedBitmapDoesNotConvertACorrectedFrameAgain()
    {
        byte frame = 0;
        byte cached = 0;
        WithGrayHost(() =>
        {
            using var stream = new MemoryStream(JpegWithProfile(), false);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            frame = PixelFormatTestData.Copy(decoder.Frames[0])[0];
            cached = PixelFormatTestData.Copy(new CachedBitmap(decoder.Frames[0], BitmapCreateOptions.None, BitmapCacheOption.OnLoad))[0];
        });

        await Assert.That(cached).IsEqualTo(frame);
    }

    /// <summary>A CachedBitmap of a frame whose conversion was skipped converts it unless it ignores the profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachedBitmapConvertsAFrameThatWasNotCorrected()
    {
        byte converted = 0;
        byte ignored = 0;
        WithGrayHost(() =>
        {
            using var stream = new MemoryStream(JpegWithProfile(), false);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
            converted = PixelFormatTestData.Copy(new CachedBitmap(decoder.Frames[0], BitmapCreateOptions.None, BitmapCacheOption.OnLoad))[0];
            ignored = PixelFormatTestData.Copy(new CachedBitmap(decoder.Frames[0], BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad))[0];
        });

        await Assert.That(converted).IsNotEqualTo(Gray);
        await Assert.That(ignored).IsEqualTo(Gray);
    }

    /// <summary>Creates a linear matrix profile whose gray axis differs from sRGB.</summary>
    /// <returns>The profile bytes.</returns>
    private static byte[] LinearProfile() => IccSyntheticProfile.RgbMatrix(Red, Green, Blue, LinearGamma);

    /// <summary>Creates a JPEG that embeds the linear profile.</summary>
    /// <returns>The image.</returns>
    private static byte[] JpegWithProfile() =>
        BitmapMetadataTestImages.Jpeg(
            BitmapMetadataTestImages.JfifSegment(),
            BitmapMetadataTestImages.Segment(0xE2, [.. "ICC_PROFILE\0"u8, 1, 1, .. LinearProfile()]));

    /// <summary>Creates a gray one-pixel Bgr32 bitmap.</summary>
    /// <returns>The frozen bitmap.</returns>
    private static BitmapSource Pixel()
    {
        var bitmap = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgr32, null, GrayPixel, PixelStride);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>Decodes the profiled JPEG with a host that returns the gray pixel and reads the first byte of the first frame.</summary>
    /// <param name="options">The creation options.</param>
    /// <param name="cache">The cache option.</param>
    /// <returns>The blue byte of the pixel.</returns>
    private static byte FirstPixelOfFrame(BitmapCreateOptions options, BitmapCacheOption cache)
    {
        byte result = 0;
        WithGrayHost(() =>
        {
            using var stream = new MemoryStream(JpegWithProfile(), false);
            result = PixelFormatTestData.Copy(BitmapDecoder.Create(stream, options, cache).Frames[0])[0];
        });
        return result;
    }

    /// <summary>Runs an action while a host that decodes every image to the gray pixel is registered.</summary>
    /// <param name="action">The action.</param>
    private static void WithGrayHost(Action action) => BitmapMetadataTestImages.WithHost(new GrayHost(), action);

    /// <summary>A host that decodes every container to one gray Bgr32 frame.</summary>
    private sealed class GrayHost : IImageFrameDecoder
    {
        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => Pixel();

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => Pixel();

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => [Pixel()];
    }
}
