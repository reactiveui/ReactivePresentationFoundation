// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks decoded GIF frame ownership and frozen behavior against WPF.</summary>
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
