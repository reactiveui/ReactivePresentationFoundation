// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks decoded frame ownership and frozen behavior against WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class BitmapFrameDecodedContractTests
{
    /// <summary>Three independent 1x1 GIF image rectangles.</summary>
    private const string Gif = "R0lGODlhAgABAIAAAP8AAAAA/yH5BAQAAAAALAAAAAABAAEAAAICRAEAIfkECQAAAAAsAQAAAAEAAQAAAgJMAQAh+QQBAAAAACwAAAAAAQABAAACAkQBADs=";

    /// <summary>A frozen source-created frame can be read and cloned on another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenSourceFrameReadsAcrossThreads()
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(Convert.FromBase64String(Gif));
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = stream;
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        var frame = BitmapFrame.Create(image);
        frame.Freeze();
        bool sourceFrozen = image.IsFrozen;
        var ownerThread = Environment.CurrentManagedThreadId;
        var result = await RunOnSeparateThread(() =>
        {
            byte[] pixels = new byte[1];
            frame.CopyPixels(pixels, 1, 0);
            var clone = (BitmapFrame)frame.Clone();
            return (pixels, frame.PixelWidth, frame.Format, clone.IsFrozen, threadId: Environment.CurrentManagedThreadId);
        });
        await Assert.That(result.threadId).IsNotEqualTo(ownerThread);
        await Assert.That(sourceFrozen).IsFalse();
        await Assert.That(Convert.ToHexString(result.pixels)).IsEqualTo("00");
        await Assert.That(result.PixelWidth).IsEqualTo(1);
        await Assert.That(result.Format).IsEqualTo(PixelFormats.Indexed8);
        await Assert.That(result.IsFrozen).IsFalse();
    }

    /// <summary>Frozen decoded pixels are cross-thread readable, but cloning still requires the decoder's thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecodedFrameCrossThreadReadsAndClone()
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(Convert.FromBase64String(Gif));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var ownerThread = Environment.CurrentManagedThreadId;
        var result = await RunOnSeparateThread(() =>
        {
            byte[] pixels = new byte[1];
            frame.CopyPixels(pixels, 1, 0);
            int width = frame.PixelWidth;
            var format = frame.Format;
            Exception? downloadError = null;
            try
            {
                _ = frame.IsDownloading;
            }
            catch (InvalidOperationException exception)
            {
                downloadError = exception;
            }

            Exception? cloneError = null;
            try
            {
                _ = frame.Clone();
            }
            catch (InvalidOperationException exception)
            {
                cloneError = exception;
            }

            return (pixels, width, format, downloadError, cloneError, threadId: Environment.CurrentManagedThreadId);
        });
        await Assert.That(result.threadId).IsNotEqualTo(ownerThread);
        await Assert.That(Convert.ToHexString(result.pixels)).IsEqualTo("00");
        await Assert.That(result.width).IsEqualTo(1);
        await Assert.That(result.format).IsEqualTo(PixelFormats.Indexed8);
        await Assert.That(result.downloadError).IsNotNull();
        await Assert.That(result.cloneError).IsNotNull();
    }

    /// <summary>Frames are stable, frozen, ordered and refer back to their decoder.</summary>
    /// <param name="cache">The requested cache mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCacheOption.Default)]
    [Arguments(BitmapCacheOption.OnLoad)]
    [Arguments(BitmapCacheOption.None)]
    public async Task DecoderExposesStableFrozenFrames(BitmapCacheOption cache)
    {
        const int FrameCount = 3;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new MemoryStream(Convert.FromBase64String(Gif));
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, cache);
        var frames = decoder.Frames;
        bool stableCollection = ReferenceEquals(frames, decoder.Frames);
        bool owner = ReferenceEquals(frames[0].Decoder, decoder);
        bool firstFrozen = frames[0].IsFrozen;
        bool secondFrozen = frames[1].IsFrozen;
        Uri? baseUri = frames[0].BaseUri;
        byte[] first = new byte[1];
        byte[] second = new byte[1];
        frames[0].CopyPixels(first, 1, 0);
        frames[1].CopyPixels(second, 1, 0);
        var clone = (BitmapFrame)frames[0].Clone();
        bool cloneFrozen = clone.IsFrozen;
        bool cloneOwner = ReferenceEquals(clone.Decoder, decoder);
        bool streamOpen = stream.CanRead;
        await Assert.That(frames.Count).IsEqualTo(FrameCount);
        await Assert.That(stableCollection).IsTrue();
        await Assert.That(owner).IsTrue();
        await Assert.That(firstFrozen).IsTrue();
        await Assert.That(secondFrozen).IsTrue();
        await Assert.That(baseUri).IsNull();
        await Assert.That(Convert.ToHexString(first)).IsEqualTo("00");
        await Assert.That(Convert.ToHexString(second)).IsEqualTo("01");
        await Assert.That(cloneFrozen).IsFalse();
        await Assert.That(cloneOwner).IsTrue();
        await Assert.That(streamOpen).IsTrue();
    }

    /// <summary>Decoded frames keep their owner and ancillary state when cloned across codecs.</summary>
    /// <param name="codec">The encoded fixture format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("bmp")]
    [Arguments("png")]
    [Arguments("gif")]
    [Arguments("jpeg")]
    [Arguments("tiff")]
    public async Task CrossCodecDecodedFrameCloneState(string codec)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        byte[] encoded = codec switch
        {
            "bmp" => Convert.FromBase64String("Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA="),
            "png" => Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAQAAAABCAAAAADcV1ARAAAAAnRSTlMAgJsrThgAAAANSURBVHicY2BwaPgPAALEAcA4vmGRAAAAAElFTkSuQmCC"),
            "gif" => Convert.FromBase64String(Gif),
            "jpeg" => await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "exif-primary.jpg")),
            "tiff" => await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "lzw-rgba.tiff")),
            _ => throw new ArgumentOutOfRangeException(nameof(codec)),
        };
        await using var stream = new MemoryStream(encoded);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        var metadata = frame.Metadata as BitmapMetadata;
        var thumbnail = frame.Thumbnail;
        var clone = (BitmapFrame)frame.Clone();
        bool owner = ReferenceEquals(frame.Decoder, decoder);
        bool cloneOwner = ReferenceEquals(clone.Decoder, decoder);
        bool stableFrame = ReferenceEquals(frame, decoder.Frames[0]);
        bool frozen = frame.IsFrozen;
        bool cloneFrozen = clone.IsFrozen;
        bool downloading = frame.IsDownloading;
        int width = frame.PixelWidth;
        int height = frame.PixelHeight;
        int cloneWidth = clone.PixelWidth;
        int cloneHeight = clone.PixelHeight;
        var format = frame.Format;
        var cloneFormat = clone.Format;
        string? metadataFormat = metadata?.Format;
        string? cloneMetadataFormat = (clone.Metadata as BitmapMetadata)?.Format;
        int? thumbnailWidth = thumbnail?.PixelWidth;
        int? cloneThumbnailWidth = clone.Thumbnail?.PixelWidth;
        await Assert.That(owner).IsTrue();
        await Assert.That(cloneOwner).IsTrue();
        await Assert.That(stableFrame).IsTrue();
        await Assert.That(frozen).IsTrue();
        await Assert.That(cloneFrozen).IsFalse();
        await Assert.That(downloading).IsFalse();
        await Assert.That(cloneWidth).IsEqualTo(width);
        await Assert.That(cloneHeight).IsEqualTo(height);
        await Assert.That(cloneFormat).IsEqualTo(format);
        await Assert.That(cloneMetadataFormat).IsEqualTo(metadataFormat);
        await Assert.That(cloneThumbnailWidth).IsEqualTo(thumbnailWidth);
    }

    /// <summary>JPEG frames expose readable pixels in the selected storage layout.</summary>
    /// <param name="preserve">Whether to preserve the native three-byte layout.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task JpegFramePixels(bool preserve)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "exif-primary.jpg"));
        var options = preserve ? BitmapCreateOptions.PreservePixelFormat : BitmapCreateOptions.None;
        var frame = BitmapDecoder.Create(stream, options, BitmapCacheOption.OnLoad).Frames[0];
        var expected = preserve ? PixelFormats.Bgr24 : PixelFormats.Bgr32;
        const int BitsPerByte = 8;
        int stride = frame.PixelWidth * expected.BitsPerPixel / BitsPerByte;
        var pixels = new byte[stride * frame.PixelHeight];
        frame.CopyPixels(pixels, stride, 0);
        await Assert.That(frame.Format).IsEqualTo(expected);
        await Assert.That(pixels.AsSpan().ContainsAnyExcept((byte)0)).IsTrue();
    }

    /// <summary>Runs an action on a thread distinct from the decoder owner.</summary>
    /// <typeparam name="T">The action's result type.</typeparam>
    /// <param name="action">The action to execute.</param>
    /// <returns>The action's result or exception.</returns>
    private static Task<T> RunOnSeparateThread<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
#if WPF_ORACLE
        worker.SetApartmentState(ApartmentState.STA);
#endif
        worker.Start();
        return completion.Task;
    }
}
