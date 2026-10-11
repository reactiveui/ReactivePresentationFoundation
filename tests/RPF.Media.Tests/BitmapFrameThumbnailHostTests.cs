// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks the optional host capability for decoded frame thumbnails.</summary>
[NotInParallel]
public sealed class BitmapFrameThumbnailHostTests
{
    /// <summary>The test image resolution.</summary>
    private const int Dpi = 96;

    /// <summary>The number of bytes in a BGRA pixel.</summary>
    private const int PixelStride = 4;

    /// <summary>The test pixel.</summary>
    private static readonly byte[] Pixel = new byte[PixelStride];

    /// <summary>The host receives the original container, frame index, options and frozen frame once across clones.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbnailIsLazyAndSharedAcrossClones()
    {
        byte[] encoded = [0x42, 0x4D, 0x01, 0x02];
        const BitmapCreateOptions Options = BitmapCreateOptions.PreservePixelFormat;
        var host = new ThumbnailHost(CreatePixel(true));
        int callsBefore;
        BitmapSource? first;
        BitmapSource? second;
        BitmapSource? cloneResult;
        using (new DecoderRegistration(host))
        await using (var stream = new MemoryStream(encoded, false))
        {
            var frame = BitmapDecoder.Create(stream, Options, BitmapCacheOption.OnLoad).Frames[1];
            var clone = (BitmapFrame)frame.Clone();
            callsBefore = host.Calls;
            first = clone.Thumbnail;
            second = frame.Thumbnail;
            cloneResult = clone.Thumbnail;
        }

        await Assert.That(callsBefore).IsEqualTo(0);
        await Assert.That(host.Calls).IsEqualTo(1);
        await Assert.That(host.FrameIndex).IsEqualTo(1);
        await Assert.That(host.Options).IsEqualTo(Options);
        await Assert.That(host.EncodedHex).IsEqualTo(Convert.ToHexString(encoded));
        await Assert.That(host.FrameWasFrozen).IsTrue();
        await Assert.That(first).IsSameReferenceAs(host.Thumbnail);
        await Assert.That(second).IsSameReferenceAs(first);
        await Assert.That(cloneResult).IsSameReferenceAs(first);
    }

    /// <summary>An absent thumbnail is also cached across clones.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullThumbnailIsCachedAcrossClones()
    {
        var host = new ThumbnailHost(null);
        BitmapSource? first;
        BitmapSource? second;
        using (new DecoderRegistration(host))
        await using (var stream = new MemoryStream([0x42, 0x4D], false))
        {
            var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
            var clone = (BitmapFrame)frame.Clone();
            first = frame.Thumbnail;
            second = clone.Thumbnail;
        }

        await Assert.That(first).IsNull();
        await Assert.That(second).IsNull();
        await Assert.That(host.Calls).IsEqualTo(1);
    }

    /// <summary>Existing frame decoders without thumbnail support continue to return null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyHostReturnsNullThumbnail()
    {
        BitmapSource? thumbnail;
        using (new DecoderRegistration(new LegacyHost()))
        await using (var stream = new MemoryStream([0x42, 0x4D], false))
        {
            thumbnail = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0].Thumbnail;
        }

        await Assert.That(thumbnail).IsNull();
    }

    /// <summary>The host must publish a frozen thumbnail snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableThumbnailIsRejected()
    {
        var host = new ThumbnailHost(CreatePixel(false));
        Exception? failure = null;
        using (new DecoderRegistration(host))
        await using (var stream = new MemoryStream([0x42, 0x4D], false))
        {
            var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
            try
            {
                _ = frame.Thumbnail;
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }
        }

        await Assert.That(failure).IsNotNull();
        await Assert.That(host.Calls).IsEqualTo(1);
    }

    /// <summary>Creates a one-pixel source, optionally frozen.</summary>
    /// <param name="freeze">Whether to freeze the source.</param>
    /// <returns>A one-pixel bitmap.</returns>
    private static BitmapSource CreatePixel(bool freeze)
    {
        var result = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, Pixel, PixelStride);
        if (freeze)
        {
            result.Freeze();
        }

        return result;
    }

    /// <summary>Restores the singleton even when no decoder had previously been registered.</summary>
    private sealed class DecoderRegistration : IDisposable
    {
        /// <summary>The field backing the public registration, which can initially be null.</summary>
        private static readonly FieldInfo DecoderField = typeof(ImageServices).GetField("_decoder", BindingFlags.Static | BindingFlags.NonPublic)!;

        /// <summary>The previous registration.</summary>
        private readonly object? _previous;

        /// <summary>Initializes a new instance of the <see cref="DecoderRegistration"/> class.</summary>
        /// <param name="decoder">The temporary host decoder.</param>
        internal DecoderRegistration(IImageDecoder decoder)
        {
            _previous = DecoderField.GetValue(null);
            ImageServices.Decoder = decoder;
        }

        /// <inheritdoc/>
        public void Dispose() => DecoderField.SetValue(null, _previous);
    }

    /// <summary>An existing frame-only host.</summary>
    private sealed class LegacyHost : IImageFrameDecoder
    {
        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => CreatePixel(true);

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => CreatePixel(true);

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => [CreatePixel(true), CreatePixel(true)];
    }

    /// <summary>A host that records calls to its optional thumbnail capability.</summary>
    /// <param name="thumbnail">The thumbnail to return.</param>
    private sealed class ThumbnailHost(BitmapSource? thumbnail) : IImageFrameThumbnailDecoder
    {
        /// <summary>Gets the configured thumbnail.</summary>
        internal BitmapSource? Thumbnail { get; } = thumbnail;

        /// <summary>Gets the number of thumbnail requests.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the requested frame index.</summary>
        internal int FrameIndex { get; private set; }

        /// <summary>Gets the requested creation options.</summary>
        internal BitmapCreateOptions Options { get; private set; }

        /// <summary>Gets the encoded container received by the host.</summary>
        internal string? EncodedHex { get; private set; }

        /// <summary>Gets whether the supplied frame was frozen.</summary>
        internal bool FrameWasFrozen { get; private set; }

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => CreatePixel(true);

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => CreatePixel(true);

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => [CreatePixel(true), CreatePixel(true)];

        /// <inheritdoc/>
        public BitmapSource? DecodeFrameThumbnail(ReadOnlySpan<byte> encodedBytes, int frameIndex, BitmapSource frame, BitmapCreateOptions options)
        {
            Calls++;
            EncodedHex = Convert.ToHexString(encodedBytes);
            FrameIndex = frameIndex;
            FrameWasFrozen = frame.IsFrozen;
            Options = options;
            return Thumbnail;
        }
    }
}
