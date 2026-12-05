// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.ImageHeaderTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks when a BitmapImage reads its source and decodes its pixels (BitmapImage.EndInit, BitmapImage.FinalizeCreation, BitmapDecoder.GetIStreamFromStream).</summary>
[NotInParallel]
public sealed class BitmapImageLazyDecodeTests
{
    /// <summary>The width of the test image.</summary>
    private const int Width = 7;

    /// <summary>The height of the test image.</summary>
    private const int Height = 5;

    /// <summary>The number of bytes of a BGRA pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The size of a file that is read on demand, a little more than 1 MiB.</summary>
    private const int LargeFileLength = 1_048_576 + 1_024;

    /// <summary>The pixel size requested for the decode transform.</summary>
    private const int RequestedSize = 2;

    /// <summary>A header read at EndInit gives the size, the resolution and IsDownloading without decoding; the first pixel read decodes (BitmapImage.EndInit with OnDemand).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnDemandReadsOnlyTheHeaderUntilFirstPixelRead()
    {
        var host = new CountingHost();
        int afterEndInit = -1;
        int afterSize = -1;
        int afterFreeze = -1;
        var width = 0;
        var height = 0;
        var downloading = true;
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var image = Load(Png(Width, Height, EightBits, PngTrueColor, null, null, 0), BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
            afterEndInit = host.Decodes;
            width = image.PixelWidth;
            height = image.PixelHeight;
            downloading = image.IsDownloading;
            afterSize = host.Decodes;
            image.Freeze();
            afterFreeze = host.Decodes;
            image.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
        });

        await Assert.That(afterEndInit).IsEqualTo(0);
        await Assert.That(afterSize).IsEqualTo(0);
        await Assert.That(afterFreeze).IsEqualTo(0);
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(height).IsEqualTo(Height);
        await Assert.That(downloading).IsFalse();
        await Assert.That(host.Decodes).IsEqualTo(1);
    }

    /// <summary>A writable stream that is closed before the first pixel read raises ObjectDisposedException at that read (BitmapDecoder.GetIStreamFromStream, StreamAsIStream).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosedWritableStreamFailsAtFirstUse()
    {
        Exception? failure = null;
        BitmapMetadataTestImages.WithHost(new CountingHost(), () =>
        {
            var stream = new MemoryStream();
            stream.Write(Png(Width, Height, EightBits, PngTrueColor, null, null, 0));
            stream.Position = 0;
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = stream;
            image.CacheOption = BitmapCacheOption.OnDemand;
            image.EndInit();
            stream.Dispose();
            try
            {
                image.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
            }
            catch (ObjectDisposedException exception)
            {
                failure = exception;
            }
        });

        await Assert.That(failure).IsNotNull();
    }

    /// <summary>A read-only stream of at most 1 MiB is copied when the image is initialized, so it may be closed afterwards.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SmallReadOnlyStreamMayBeClosedAfterEndInit()
    {
        var host = new CountingHost();
        var width = 0;
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var stream = new MemoryStream(Png(Width, Height, EightBits, PngTrueColor, null, null, 0), false);
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = stream;
            image.CacheOption = BitmapCacheOption.OnDemand;
            image.EndInit();
            stream.Dispose();
            image.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
            width = image.PixelWidth;
        });

        await Assert.That(host.Decodes).IsEqualTo(1);
        await Assert.That(width).IsEqualTo(1);
    }

    /// <summary>A stream that cannot seek is read completely when the image is initialized, so it may be closed afterwards (BitmapDecoder.GetIStreamFromStream).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonSeekableStreamIsReadAtEndInit()
    {
        var host = new CountingHost();
        var width = 0;
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var stream = new ForwardOnlyStream(Png(Width, Height, EightBits, PngTrueColor, null, null, 0));
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = stream;
            image.CacheOption = BitmapCacheOption.OnDemand;
            image.EndInit();
            stream.Dispose();
            image.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
            width = image.PixelWidth;
        });

        await Assert.That(host.Decodes).IsEqualTo(1);
        await Assert.That(width).IsEqualTo(1);
    }

    /// <summary>OnLoad decodes at EndInit and releases the stream, so a writable stream may be closed right after it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnLoadDecodesAtEndInit()
    {
        var host = new CountingHost();
        int afterEndInit = -1;
        Exception? failure = null;
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var stream = new MemoryStream();
            stream.Write(Png(Width, Height, EightBits, PngTrueColor, null, null, 0));
            stream.Position = 0;
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = stream;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            afterEndInit = host.Decodes;
            stream.Dispose();
            try
            {
                image.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
            }
            catch (ObjectDisposedException exception)
            {
                failure = exception;
            }
        });

        await Assert.That(afterEndInit).IsEqualTo(1);
        await Assert.That(host.Decodes).IsEqualTo(1);
        await Assert.That(failure).IsNull();
    }

    /// <summary>A file larger than 1 MiB is read on first use and not when the image is initialized.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LargeFileIsDecodedOnFirstUse()
    {
        var host = new CountingHost();
        var path = Path.Combine(Path.GetTempPath(), $"rpf-lazy-{Guid.NewGuid():N}.png");
        var bytes = new byte[LargeFileLength];
        Png(Width, Height, EightBits, PngTrueColor, null, null, 0).CopyTo(bytes, 0);
        await File.WriteAllBytesAsync(path, bytes);
        int afterEndInit = -1;
        var width = 0;
        try
        {
            BitmapMetadataTestImages.WithHost(host, () =>
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.UriSource = new(path);
                image.CacheOption = BitmapCacheOption.OnDemand;
                image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                image.EndInit();
                afterEndInit = host.Decodes;
                width = image.PixelWidth;
                image.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
            });
        }
        finally
        {
            File.Delete(path);
        }

        await Assert.That(afterEndInit).IsEqualTo(0);
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(host.Decodes).IsEqualTo(1);
    }

    /// <summary>With the None cache option every pixel request decodes again, and no decoded copy is kept (BitmapCacheOption.None).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoneDecodesForEveryRequest()
    {
        var host = new CountingHost();
        int afterFirst = -1;
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var image = Load(Png(Width, Height, EightBits, PngTrueColor, null, null, 0), BitmapCreateOptions.None, BitmapCacheOption.None);
            image.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
            afterFirst = host.Decodes;
            image.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
        });

        await Assert.That(host.Decodes - afterFirst).IsEqualTo(1);
    }

    /// <summary>Damaged pixel data under a valid header raises DecodeFailed at the first use and gives an empty image (BitmapImage.OnDecodeFailed).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DamagedPixelsRaiseDecodeFailedAtFirstUse()
    {
        var host = new CountingHost { Failure = new InvalidDataException("damaged") };
        int failuresAtEndInit = -1;
        var failures = 0;
        BitmapMetadataTestImages.WithHost(host, () =>
        {
            var image = new BitmapImage();
            image.DecodeFailed += (_, _) => failures++;
            image.BeginInit();
            image.StreamSource = new MemoryStream(Png(Width, Height, EightBits, PngTrueColor, null, null, 0), false);
            image.CacheOption = BitmapCacheOption.OnDemand;
            image.EndInit();
            failuresAtEndInit = failures;
            image.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
        });

        await Assert.That(failuresAtEndInit).IsEqualTo(0);
        await Assert.That(failures).IsEqualTo(1);
    }

    /// <summary>Images of the same file share one decode through the image cache with every cache option that keeps a decoded copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageCacheStillSharesTheDecode()
    {
        var host = new CountingHost();
        var path = Path.Combine(Path.GetTempPath(), $"rpf-lazy-{Guid.NewGuid():N}.png");
        await File.WriteAllBytesAsync(path, Png(Width, Height, EightBits, PngTrueColor, null, null, 0));
        try
        {
            BitmapMetadataTestImages.WithHost(host, () =>
            {
                var first = FromFile(path, BitmapCacheOption.OnDemand);
                var second = FromFile(path, BitmapCacheOption.OnDemand);
                first.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
                second.CopyPixels(new byte[PixelBytes], PixelBytes, 0);
            });
        }
        finally
        {
            File.Delete(path);
        }

        await Assert.That(host.Decodes).IsEqualTo(1);
    }

    /// <summary>DelayCreation applies the decode pixel size when the image is created on first use.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedImageAppliesDecodePixelSize()
    {
        var width = 0;
        BitmapMetadataTestImages.WithHost(new CountingHost(), () =>
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = new MemoryStream(Png(Width, Height, EightBits, PngTrueColor, null, null, 0), false);
            image.CreateOptions = BitmapCreateOptions.DelayCreation;
            image.DecodePixelWidth = RequestedSize;
            image.DecodePixelHeight = RequestedSize;
            image.EndInit();
            image.CopyPixels(new byte[RequestedSize * RequestedSize * PixelBytes], RequestedSize * PixelBytes, 0);
            width = image.PixelWidth;
        });

        await Assert.That(width).IsEqualTo(RequestedSize);
    }

    /// <summary>Loads an image from a file path.</summary>
    /// <param name="path">The file.</param>
    /// <param name="cache">The cache option.</param>
    /// <returns>The image.</returns>
    private static BitmapImage FromFile(string path, BitmapCacheOption cache)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new(path);
        image.CacheOption = cache;
        image.EndInit();
        return image;
    }

    /// <summary>A stream that reports no seeking.</summary>
    /// <param name="data">The bytes.</param>
    private sealed class ForwardOnlyStream(byte[] data) : MemoryStream(data, false)
    {
        /// <inheritdoc/>
        public override bool CanSeek => false;

        /// <inheritdoc/>
        public override long Length => throw new NotSupportedException();

        /// <inheritdoc/>
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }
    }
}
