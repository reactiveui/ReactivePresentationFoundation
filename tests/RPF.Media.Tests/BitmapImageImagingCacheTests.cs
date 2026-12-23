// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Net.Cache;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks the image cache of BitmapImage, decoding of encoded snapshots on demand and the cache policy of downloads.</summary>
[NotInParallel]
public sealed class BitmapImageImagingCacheTests
{
    /// <summary>The loopback image address used for policy requests.</summary>
    private const string ImageUri = "http://localhost/image.png";

    /// <summary>The bytes per row of the fixture bitmaps.</summary>
    private const int PixelStride = 4;

    /// <summary>The number of decodes after a second decode.</summary>
    private const int Twice = 2;

    /// <summary>The seconds of freshness the policy requests.</summary>
    private const int FreshSeconds = 30;

    /// <summary>The encoded fixture bytes; the fixture decoder accepts any data.</summary>
    private static readonly byte[] Encoded = new byte[PixelStride];

    /// <summary>Two images of the same URI are decoded once and share the data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SameUriIsDecodedOnce()
    {
        using var scope = new Scope();
        var first = new BitmapImage(scope.Uri);
        var second = new BitmapImage(scope.Uri);

        await Assert.That(scope.Decoder.Calls).IsEqualTo(1);
        await Assert.That(second.PixelWidth).IsEqualTo(first.PixelWidth);
        GC.KeepAlive(first);
    }

    /// <summary>IgnoreImageCache decodes the file again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IgnoreImageCacheDecodesAgain()
    {
        using var scope = new Scope();
        var first = new BitmapImage(scope.Uri);
        var second = new BitmapImage();
        second.BeginInit();
        second.UriSource = scope.Uri;
        second.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
        second.EndInit();

        await Assert.That(scope.Decoder.Calls).IsEqualTo(Twice);
        GC.KeepAlive(first);
    }

    /// <summary>An image with other decode settings does not take the data of a cached image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DifferentDecodeSettingsAreNotShared()
    {
        using var scope = new Scope();
        var first = new BitmapImage(scope.Uri);
        var second = new BitmapImage();
        second.BeginInit();
        second.UriSource = scope.Uri;
        second.Rotation = Rotation.Rotate90;
        second.EndInit();

        await Assert.That(scope.Decoder.Calls).IsEqualTo(Twice);
        GC.KeepAlive(first);
    }

    /// <summary>Images that are created from a stream are not cached.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamSourcesAreNotCached()
    {
        using var scope = new Scope();
        for (var index = 0; index < Twice; index++)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = new MemoryStream(Encoded);
            image.EndInit();
        }

        await Assert.That(scope.Decoder.Calls).IsEqualTo(Twice);
    }

    /// <summary>Format, palette and pixels of a snapshot that holds only encoded bytes are decoded when they are first read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedSnapshotDecodesOnDemand()
    {
        using var scope = new Scope();
        var source = new EncodedOnly();
        var pixels = new byte[PixelStride];

        await Assert.That(source.Format).IsEqualTo(PixelFormats.Bgra32);
        await Assert.That(source.Palette).IsNull();
        source.CopyPixels(new(0, 0, 1, 1), pixels, PixelStride, 0);
        await Assert.That(pixels[0]).IsEqualTo((byte)0);
        await Assert.That(scope.Decoder.Calls).IsEqualTo(1);
    }

    /// <summary>The cache levels of a policy become the cache directives of the request.</summary>
    /// <param name="level">The cache level.</param>
    /// <param name="noCache">Whether no-cache is expected.</param>
    /// <param name="noStore">Whether no-store is expected.</param>
    /// <param name="maxAgeZero">Whether max-age=0 is expected.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(RequestCacheLevel.Default, false, false, false)]
    [Arguments(RequestCacheLevel.CacheIfAvailable, false, false, false)]
    [Arguments(RequestCacheLevel.BypassCache, true, false, false)]
    [Arguments(RequestCacheLevel.Reload, true, false, false)]
    [Arguments(RequestCacheLevel.NoCacheNoStore, true, true, false)]
    [Arguments(RequestCacheLevel.Revalidate, false, false, true)]
    public async Task PolicyLevelBecomesCacheDirectives(RequestCacheLevel level, bool noCache, bool noStore, bool maxAgeZero)
    {
        using var request = BitmapRequestPolicy.CreateRequest(new(ImageUri), new(level));
        var control = request.Headers.CacheControl;

        await Assert.That(control?.NoCache ?? false).IsEqualTo(noCache);
        await Assert.That(control?.NoStore ?? false).IsEqualTo(noStore);
        await Assert.That(control?.MaxAge == TimeSpan.Zero).IsEqualTo(maxAgeZero);
    }

    /// <summary>The freshness limits of an HTTP policy are sent, and a policy that allows only cached data fails the request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HttpPolicySendsFreshnessAndCacheOnlyFails()
    {
        var uri = new Uri(ImageUri);
        var policy = new HttpRequestCachePolicy(HttpCacheAgeControl.MaxAge, TimeSpan.FromSeconds(FreshSeconds));
        using var request = BitmapRequestPolicy.CreateRequest(uri, policy);

        await Assert.That(request.Headers.CacheControl?.MaxAge).IsEqualTo(TimeSpan.FromSeconds(FreshSeconds));
        await Assert.That(() => BitmapRequestPolicy.CreateRequest(uri, new(RequestCacheLevel.CacheOnly))).Throws<WebException>();
    }

    /// <summary>Cache-only failures preserve the native transport error category.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CacheOnlyReportsMissingEntryWithoutSendingRequest()
    {
        var uri = new Uri(ImageUri);
        WebException? failure = null;
        try
        {
            using var request = BitmapRequestPolicy.CreateRequest(uri, new(RequestCacheLevel.CacheOnly));
        }
        catch (WebException exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.Status).IsEqualTo(WebExceptionStatus.CacheEntryNotFound);
    }

    /// <summary>CacheOrNextCacheOnly permits the next HTTP cache to answer, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NextCachePolicyPermitsRequest()
    {
        using var request = BitmapRequestPolicy.CreateRequest(
            new(ImageUri),
            new HttpRequestCachePolicy(HttpRequestCacheLevel.CacheOrNextCacheOnly));
        await Assert.That(request.Method).IsEqualTo(System.Net.Http.HttpMethod.Get);
    }

    /// <summary>A snapshot that holds encoded bytes and no pixels.</summary>
    private sealed class EncodedOnly : BitmapSource
    {
        /// <summary>Initializes a new instance of the <see cref="EncodedOnly"/> class.</summary>
        internal EncodedOnly()
            : base(Encoded, 1, 1)
        {
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new EncodedOnly();
    }

    /// <summary>A decoder that counts its calls and returns a one-pixel bitmap.</summary>
    private sealed class CountingDecoder : IImageDecoder
    {
        /// <summary>The resolution of the fixture bitmaps.</summary>
        private const double Dpi = 96;

        /// <summary>The pixels of the fixture bitmaps.</summary>
        private static readonly byte[] Pixel = new byte[PixelStride];

        /// <summary>Gets the number of decodes.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes)
        {
            Calls++;
            return BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, Pixel, PixelStride);
        }
    }

    /// <summary>A temporary image file and a counting decoder that replaces the host decoder.</summary>
    private sealed class Scope : IDisposable
    {
        /// <summary>The decoder that was registered before.</summary>
        private readonly IImageDecoder? _previous = TryGetDecoder();

        /// <summary>The file.</summary>
        private readonly string _path = Path.Combine(Path.GetTempPath(), $"rpf-imaging-cache-{Guid.NewGuid():N}.bin");

        /// <summary>Initializes a new instance of the <see cref="Scope"/> class.</summary>
        internal Scope()
        {
            File.WriteAllBytes(_path, Encoded);
            Uri = new(_path);
            Decoder = new();
            ImageServices.Decoder = Decoder;
        }

        /// <summary>Gets the URI of the file.</summary>
        internal Uri Uri { get; }

        /// <summary>Gets the counting decoder.</summary>
        internal CountingDecoder Decoder { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_previous is not null)
            {
                ImageServices.Decoder = _previous;
            }

            File.Delete(_path);
        }

        /// <summary>Reads the registered decoder, if there is one.</summary>
        /// <returns>The decoder, or null.</returns>
        private static IImageDecoder? TryGetDecoder()
        {
            try
            {
                return ImageServices.Decoder;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }
}
