// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Net.Sockets;
using System.Text;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks asynchronous HTTP decoder frame behavior against WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class BitmapDecoderHttpContractTests
{
    /// <summary>The successful image request path.</summary>
    private const string ImagePath = "image";

    /// <summary>The invalid image request path.</summary>
    private const string InvalidPath = "invalid";

    /// <summary>The changed event marker.</summary>
    private const string ChangedEvent = "changed";

    /// <summary>The frame completion event marker.</summary>
    private const string FrameCompletedEvent = "frame-completed";

    /// <summary>The decoder completion event marker.</summary>
    private const string DecoderCompletedEvent = "decoder-completed";

    /// <summary>Checks a pending decoder's frame before and after the response arrives.</summary>
    /// <param name="redirect">Whether the server redirects to the image.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DecoderUpdatesThePendingFrameAndReplacesItsCollection(bool redirect)
    {
        const int ExpectedWidth = 2;
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(redirect ? "redirect" : ImagePath), BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
        var late = (LateBoundBitmapDecoder)decoder;
        bool pendingPropertiesAreNull = late.Decoder is null && late.CodecInfo is null && late.ColorContexts is null && late.Palette is null && late.Preview is null && late.Thumbnail is null;
        var collection = decoder.Frames;
        var image = collection[0];
        bool initialDownloading = decoder.IsDownloading && image.IsDownloading;
        bool initialCollectionStable = ReferenceEquals(collection, decoder.Frames);
        bool initialOwner = ReferenceEquals(image.Decoder, decoder);
        bool initialMutable = !image.IsFrozen && !image.CanFreeze;
        int initialWidth = image.PixelWidth;
        var events = new List<string>();
        var loop = new DispatcherFrame();
        image.Changed += (_, _) => events.Add(ChangedEvent);
        image.DownloadProgress += (_, _) => events.Add("frame-progress");
        decoder.DownloadProgress += (_, _) => events.Add("decoder-progress");
        image.DownloadCompleted += (_, _) => events.Add(FrameCompletedEvent);
        decoder.DownloadCompleted += (_, _) =>
        {
            events.Add(DecoderCompletedEvent);
            loop.Continue = false;
        };
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        bool finalDownloading = decoder.IsDownloading || image.IsDownloading;
        bool collectionReplaced = !ReferenceEquals(collection, decoder.Frames);
        bool frameRetained = ReferenceEquals(image, decoder.Frames[0]);
        bool ownerChanged = !ReferenceEquals(image.Decoder, decoder);
        bool finalFrozen = image.IsFrozen;
        bool finalCanFreeze = image.CanFreeze;
        int finalWidth = image.PixelWidth;
        await Assert.That(initialDownloading).IsTrue();
        await Assert.That(pendingPropertiesAreNull).IsTrue();
        await Assert.That(initialCollectionStable).IsTrue();
        await Assert.That(initialOwner).IsTrue();
        await Assert.That(initialMutable).IsTrue();
        await Assert.That(initialWidth).IsEqualTo(1);
        await Assert.That(finalDownloading).IsFalse();
        await Assert.That(collectionReplaced).IsTrue();
        await Assert.That(frameRetained).IsTrue();
        await Assert.That(ownerChanged).IsTrue();
        await Assert.That(finalFrozen).IsFalse();
        await Assert.That(finalCanFreeze).IsTrue();
        await Assert.That(finalWidth).IsEqualTo(ExpectedWidth);
        await Assert.That(events.Contains("frame-progress")).IsTrue();
        await Assert.That(events.Contains("decoder-progress")).IsTrue();
        await Assert.That(events.Contains(ChangedEvent)).IsTrue();
        await Assert.That(events.Contains(FrameCompletedEvent)).IsTrue();
        await Assert.That(events.IndexOf(ChangedEvent) < events.IndexOf(FrameCompletedEvent)).IsTrue();
        await Assert.That(events.IndexOf(FrameCompletedEvent) < events.IndexOf(DecoderCompletedEvent)).IsTrue();
        await Assert.That(events.Contains(DecoderCompletedEvent)).IsTrue();
    }

    /// <summary>Checks failures are forwarded to the frame before the decoder.</summary>
    /// <param name="invalid">Whether the server returns invalid image bytes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DecoderFailureIsForwardedToThePendingFrame(bool invalid)
    {
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(invalid ? InvalidPath : "missing"), BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
        var image = decoder.Frames[0];
        var events = new List<string>();
        Exception? failure = null;
        var loop = new DispatcherFrame();
        image.DownloadFailed += (_, _) => events.Add("frame-failed");
        image.DecodeFailed += (_, _) => events.Add("frame-decode-failed");
        image.DownloadCompleted += (_, _) => events.Add(FrameCompletedEvent);
        decoder.DownloadFailed += (_, args) =>
        {
            failure = args.ErrorException;
            events.Add("decoder-failed");
            loop.Continue = false;
        };
        decoder.DownloadCompleted += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        bool downloading = decoder.IsDownloading || image.IsDownloading;
        int width = image.PixelWidth;
        await Assert.That(downloading).IsFalse();
        await Assert.That(width).IsEqualTo(1);
        await Assert.That(() => decoder.Frames).ThrowsExactly<NullReferenceException>();
        await Assert.That(string.Join(",", events)).IsEqualTo("frame-failed,decoder-failed");
        if (invalid)
        {
            await Assert.That(failure).IsTypeOf<NotSupportedException>();
        }
        else
        {
            await Assert.That(failure).IsTypeOf<WebException>();
        }
    }

    /// <summary>Checks a cache-only request for an uncached image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CacheOnlyDoesNotRequestAnUncachedImage()
    {
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(ImagePath), BitmapCreateOptions.None, BitmapCacheOption.None, new(RequestCacheLevel.CacheOnly));
        bool completed = false;
        Exception? failure = null;
        var loop = new DispatcherFrame();
        decoder.DownloadCompleted += (_, _) =>
        {
            completed = true;
            loop.Continue = false;
        };
        decoder.DownloadFailed += (_, args) =>
        {
            failure = args.ErrorException;
            loop.Continue = false;
        };
        server.Release();
        Pump(loop);
        await Assert.That(completed).IsFalse();
        await Assert.That(failure).IsTypeOf<WebException>();
        await Assert.That(server.RequestCount).IsEqualTo(0);
    }

    /// <summary>Checks delayed decoding of an invalid downloaded image without requesting a frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedInvalidImageReportsDownloadBeforeDecode()
    {
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(InvalidPath), BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand);
        bool completed = false;
        Exception? failure = null;
        var loop = new DispatcherFrame();
        decoder.DownloadCompleted += (_, _) =>
        {
            completed = true;
            loop.Continue = false;
        };
        decoder.DownloadFailed += (_, args) =>
        {
            failure = args.ErrorException;
            loop.Continue = false;
        };
        server.Release();
        Pump(loop);
        bool downloading = decoder.IsDownloading;
        await Assert.That(completed).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(downloading).IsFalse();
        await Assert.That(() => decoder.Frames).Throws<NotSupportedException>();
    }

    /// <summary>Checks frames first requested after an HTTP download completes.</summary>
    /// <param name="delay">Whether decoder creation is delayed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FramesFirstRequestedAfterDownloadAreFrozen(bool delay)
    {
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var options = delay ? BitmapCreateOptions.DelayCreation : BitmapCreateOptions.None;
        var decoder = BitmapDecoder.Create(server.UriFor(ImagePath), options, BitmapCacheOption.OnDemand);
        bool completed = false;
        var loop = new DispatcherFrame();
        decoder.DownloadCompleted += (_, _) =>
        {
            completed = true;
            loop.Continue = false;
        };
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        bool frozen = decoder.Frames[0].IsFrozen;
        await Assert.That(completed).IsTrue();
        await Assert.That(frozen).IsTrue();
    }

    /// <summary>Checks delayed errors when a placeholder frame was obtained during download.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedInvalidFrameCompletesBeforePixelAccess()
    {
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(InvalidPath), BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand);
        var frame = decoder.Frames[0];
        bool frameCompleted = false;
        bool decoderCompleted = false;
        Exception? failure = null;
        var loop = new DispatcherFrame();
        frame.DownloadCompleted += (_, _) => frameCompleted = true;
        decoder.DownloadCompleted += (_, _) =>
        {
            decoderCompleted = true;
            loop.Continue = false;
        };
        decoder.DownloadFailed += (_, args) =>
        {
            failure = args.ErrorException;
            loop.Continue = false;
        };
        server.Release();
        Pump(loop);
        await Assert.That(frameCompleted).IsTrue();
        await Assert.That(decoderCompleted).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(frame.PixelWidth).IsEqualTo(1);
        await Assert.That(() => decoder.Frames).Throws<NotSupportedException>();
    }

    /// <summary>Checks when a delayed downloaded frame receives its decoded pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedFrameIsRealizedWhenDecoderFramesAreRequested()
    {
        const int ExpectedWidth = 2;
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(ImagePath), BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand);
        var frame = decoder.Frames[0];
        bool completed = false;
        var loop = new DispatcherFrame();
        decoder.DownloadCompleted += (_, _) =>
        {
            completed = true;
            loop.Continue = false;
        };
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        int widthBefore = frame.PixelWidth;
        var completedFrame = decoder.Frames[0];
        int widthAfter = frame.PixelWidth;
        await Assert.That(completed).IsTrue();
        await Assert.That(widthBefore).IsEqualTo(1);
        await Assert.That(ReferenceEquals(frame, completedFrame)).IsTrue();
        await Assert.That(widthAfter).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Checks delayed realization when the pending frame has a clone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedPendingCloneRealizesBothFrames()
    {
        const int ExpectedWidth = 2;
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(ImagePath), BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand);
        var frame = decoder.Frames[0];
        var clone = (BitmapFrame)frame.Clone();
        bool cloneCompleted = false;
        var loop = new DispatcherFrame();
        clone.DownloadCompleted += (_, _) => cloneCompleted = true;
        decoder.DownloadCompleted += (_, _) => loop.Continue = false;
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        int originalWidth = frame.PixelWidth;
        int cloneWidth = clone.PixelWidth;
        await Assert.That(cloneCompleted).IsTrue();
        await Assert.That(originalWidth).IsEqualTo(ExpectedWidth);
        await Assert.That(cloneWidth).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Checks invalid delayed decoding triggered by a pending clone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedInvalidPendingCloneRaisesDuringCompletion()
    {
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(InvalidPath), BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand);
        var clone = (BitmapFrame)decoder.Frames[0].Clone();
        var loop = new DispatcherFrame();
        clone.DownloadCompleted += (_, _) => loop.Continue = false;
        decoder.DownloadCompleted += (_, _) => loop.Continue = false;
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        await Assert.That(() => Pump(loop)).Throws<NotSupportedException>();
    }

#if !WPF_ORACLE
    /// <summary>Checks that a routed completion failure observes the private operation task.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoutedDelayedCloneFailureIsObserved()
    {
        await using var server = new ImageServer();
        ImageServices.Decoder = new SkiaImageDecoder();
        var dispatcher = Dispatcher.CurrentDispatcher;
        var loop = new DispatcherFrame();
        var observation = new FailureObservation();
        DispatcherHookEventHandler completed = (_, args) =>
        {
            if (!args.Operation.Task.IsFaulted)
            {
                return;
            }

            observation.Task = args.Operation.Task;
        };
        DispatcherUnhandledExceptionEventHandler unhandled = (_, args) =>
        {
            observation.Failure = args.Exception;
            args.Handled = true;
            loop.Continue = false;
        };
        dispatcher.Hooks.OperationCompleted += completed;
        dispatcher.UnhandledException += unhandled;
        try
        {
            var decoder = BitmapDecoder.Create(server.UriFor(InvalidPath), BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand);
            var clone = (BitmapFrame)decoder.Frames[0].Clone();
            server.Release();
            Pump(loop);
            GC.KeepAlive(clone);
        }
        finally
        {
            dispatcher.Hooks.OperationCompleted -= completed;
            dispatcher.UnhandledException -= unhandled;
        }

        await Assert.That(observation.Failure).IsTypeOf<NotSupportedException>();
        await Assert.That(observation.Task).IsNotNull();
        bool observed = IsTaskExceptionObserved(observation.Task!);
        _ = observation.Task!.Exception;
        await Assert.That(observed).IsTrue();
    }

    /// <summary>Checks that a stopped dispatcher ends transport without a faulted download task.</summary>
    /// <param name="path">A response that reaches progress or terminal publication.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("image")]
    [Arguments("missing")]
    public async Task DispatcherShutdownEndsDownloadWithoutFault(string path)
    {
        const int TimeoutSeconds = 10;
        await using var server = new ImageServer();
        ImageServices.Decoder = new SkiaImageDecoder();
        var started = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => StartDownloadAfterShutdown(server.UriFor(path), started));
        thread.Start();
        var download = await started.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        server.Release();
        await download.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(download.IsCompletedSuccessfully).IsTrue();
        await Assert.That(server.RequestCount).IsEqualTo(1);
    }

    /// <summary>Checks that an unrelated operation-posted failure is not mistaken for shutdown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PostHookFailureIsNotTreatedAsShutdown()
    {
        await using var server = new ImageServer();
        ImageServices.Decoder = new SkiaImageDecoder();
        var decoder = BitmapDecoder.Create(server.UriFor(ImagePath), BitmapCreateOptions.None, BitmapCacheOption.None, new(RequestCacheLevel.CacheOnly));
        var dispatcher = Dispatcher.CurrentDispatcher;
        var expected = new InvalidOperationException("Hook failure");
        DispatcherHookEventHandler posted = (_, _) => throw expected;
        dispatcher.Hooks.OperationPosted += posted;
        Exception? failure = null;
        try
        {
            var method = typeof(LateBoundBitmapDecoder).GetMethod("TryPost", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            try
            {
                _ = method.Invoke(decoder, [(Action)(static () => { })]);
            }
            catch (System.Reflection.TargetInvocationException exception)
            {
                failure = exception.InnerException;
            }
        }
        finally
        {
            dispatcher.Hooks.OperationPosted -= posted;
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
    }
#endif

    /// <summary>Checks delayed frame realization after the placeholder is frozen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenDelayedPlaceholderIsRealized()
    {
        const int ExpectedWidth = 2;
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(ImagePath), BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand);
        var frame = decoder.Frames[0];
        var loop = new DispatcherFrame();
        decoder.DownloadCompleted += (_, _) => loop.Continue = false;
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        frame.Freeze();
        var decoded = decoder.Frames[0];
        int width = frame.PixelWidth;
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(frame, decoded)).IsTrue();
        await Assert.That(width).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Checks frozen HTTP frame pixel access from another thread before and after realization.</summary>
    /// <param name="realize">Whether to realize the decoder first.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrozenDelayedPixelsRespectDecoderThreadAffinity(bool realize)
    {
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(ImagePath), BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand);
        var frame = decoder.Frames[0];
        var loop = new DispatcherFrame();
        decoder.DownloadCompleted += (_, _) => loop.Continue = false;
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        frame.Freeze();
        if (realize)
        {
            _ = decoder.Frames;
        }

        var result = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker = new Thread(() => result.SetResult(CapturePixelReadException(frame)));
        worker.Start();
        var failure = await result.Task;
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Checks a delayed placeholder cloned inside its change notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedFrameClonedDuringCompletion()
    {
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(ImagePath), BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand);
        var frame = decoder.Frames[0];
        BitmapFrame? clone = null;
        var loop = new DispatcherFrame();
        frame.Changed += (_, _) => clone = (BitmapFrame)frame.Clone();
        decoder.DownloadCompleted += (_, _) => loop.Continue = false;
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        _ = decoder.Frames;
        int width = clone!.PixelWidth;
        await Assert.That(clone).IsNotNull();
        await Assert.That(width).IsEqualTo(1);
    }

#if !WPF_ORACLE
    /// <summary>Rejects a response whose advertised size exceeds the portable decoder limit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OversizedResponseFailsBeforeDecoding()
    {
        await using var server = new ImageServer();
        ImageServices.Decoder = new SkiaImageDecoder();
        var decoder = BitmapDecoder.Create(server.UriFor("oversize"), BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
        Exception? failure = null;
        var loop = new DispatcherFrame();
        decoder.DownloadCompleted += (_, _) => loop.Continue = false;
        decoder.DownloadFailed += (_, args) =>
        {
            failure = args.ErrorException;
            loop.Continue = false;
        };
        server.Release();
        Pump(loop);
        await Assert.That(failure).IsTypeOf<NotSupportedException>();
    }
#endif

    /// <summary>Checks a clone created during download receives the completed pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PendingFrameCloneTracksTheDownload()
    {
        const int ExpectedWidth = 2;
        const int Stride = 8;
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(ImagePath), BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
        var original = decoder.Frames[0];
        var clone = (BitmapFrame)original.Clone();
        bool initiallyDownloading = clone.IsDownloading;
        bool canFreezePending = clone.CanFreeze;
        bool completed = false;
        var loop = new DispatcherFrame();
        clone.DownloadCompleted += (_, _) => completed = true;
        decoder.DownloadCompleted += (_, _) => loop.Continue = false;
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        await using var baselineStream = new MemoryStream(ImageServer.BitmapBytes());
        var baseline = BitmapDecoder.Create(baselineStream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var expected = new byte[Stride];
        var originalPixels = new byte[Stride];
        var clonePixels = new byte[Stride];
        new FormatConvertedBitmap(baseline, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(expected, Stride, 0);
        new FormatConvertedBitmap(original, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(originalPixels, Stride, 0);
        new FormatConvertedBitmap(clone, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(clonePixels, Stride, 0);
        var baselineFormat = baseline.Format;
        var originalFormat = original.Format;
        var cloneFormat = clone.Format;
        double baselineDpi = baseline.DpiX;
        double cloneDpi = clone.DpiX;
        await Assert.That(initiallyDownloading).IsTrue();
        await Assert.That(canFreezePending).IsFalse();
        await Assert.That(completed).IsTrue();
        await Assert.That(clone.IsDownloading).IsFalse();
        await Assert.That(clone.PixelWidth).IsEqualTo(ExpectedWidth);
        await Assert.That(originalFormat).IsEqualTo(baselineFormat);
        await Assert.That(cloneFormat).IsEqualTo(baselineFormat);
        await Assert.That(cloneDpi).IsEqualTo(baselineDpi);
        await Assert.That(Convert.ToHexString(originalPixels)).IsEqualTo(Convert.ToHexString(expected));
        await Assert.That(Convert.ToHexString(clonePixels)).IsEqualTo(Convert.ToHexString(expected));
    }

    /// <summary>Checks clone state when an original frame completion handler runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OriginalFrameCompletionCanInspectPendingClone()
    {
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var decoder = BitmapDecoder.Create(server.UriFor(ImagePath), BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
        var original = decoder.Frames[0];
        var clone = (BitmapFrame)original.Clone();
        bool cloneFrozenAtChange = false;
        bool completed = false;
        var loop = new DispatcherFrame();
        original.Changed += (_, _) =>
        {
            clone.Freeze();
            cloneFrozenAtChange = clone.IsFrozen;
        };
        decoder.DownloadCompleted += (_, _) =>
        {
            completed = true;
            loop.Continue = false;
        };
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        await Assert.That(cloneFrozenAtChange).IsTrue();
        await Assert.That(completed).IsTrue();
    }

    /// <summary>Checks a source-created frame keeps the pending image's placeholder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceCreatedFrameDoesNotTrackPendingImage()
    {
        const int ExpectedWidth = 2;
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var source = new BitmapImage(server.UriFor(ImagePath));
        var image = BitmapFrame.Create(source);
        bool initialDownloading = image.IsDownloading;
        bool initialCanFreeze = image.CanFreeze;
        int initialWidth = image.PixelWidth;
        var events = new List<string>();
        var loop = new DispatcherFrame();
        image.Changed += (_, _) => events.Add(ChangedEvent);
        image.DownloadProgress += (_, _) => events.Add("progress");
        image.DownloadCompleted += (_, _) => events.Add("completed");
        image.DownloadFailed += (_, _) => events.Add("failed");
        source.DownloadCompleted += (_, _) => loop.Continue = false;
        source.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        int finalSourceWidth = source.PixelWidth;
        int finalWidth = image.PixelWidth;
        await Assert.That(initialDownloading).IsFalse();
        await Assert.That(initialCanFreeze).IsTrue();
        await Assert.That(initialWidth).IsEqualTo(1);
        await Assert.That(finalSourceWidth).IsEqualTo(ExpectedWidth);
        await Assert.That(finalWidth).IsEqualTo(1);
        await Assert.That(events.Count).IsEqualTo(0);
    }

    /// <summary>Checks all downloaded GIF frames are available while the first frame retains identity.</summary>
    /// <param name="delay">Whether decoder creation is delayed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DownloadedGifPreservesFirstFrameAndExposesAllFrames(bool delay)
    {
        const int ExpectedFrameCount = 3;
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var options = delay ? BitmapCreateOptions.DelayCreation : BitmapCreateOptions.None;
        var decoder = BitmapDecoder.Create(server.UriFor("gif"), options, BitmapCacheOption.OnDemand);
        var initialFrames = decoder.Frames;
        var first = initialFrames[0];
        int initialCount = initialFrames.Count;
        var loop = new DispatcherFrame();
        bool completed = false;
        decoder.DownloadCompleted += (_, _) =>
        {
            completed = true;
            loop.Continue = false;
        };
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        int finalCount = decoder.Frames.Count;
        bool sameFrame = ReferenceEquals(first, decoder.Frames[0]);
        await Assert.That(initialCount).IsEqualTo(1);
        await Assert.That(completed).IsTrue();
        await Assert.That(finalCount).IsEqualTo(ExpectedFrameCount);
        await Assert.That(sameFrame).IsTrue();
    }

    /// <summary>Checks thumbnails on retained HTTP icon frames and pending clones.</summary>
    /// <param name="delay">Whether decoder creation is delayed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HttpIconThumbnailSurvivesDownloadAndClone(bool delay)
    {
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var options = delay ? BitmapCreateOptions.DelayCreation : BitmapCreateOptions.None;
        var decoder = BitmapDecoder.Create(server.UriFor("icon"), options, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        var clone = (BitmapFrame)frame.Clone();
        bool initiallyEmpty = frame.Thumbnail is null && clone.Thumbnail is null;
        bool completed = false;
        var loop = new DispatcherFrame();
        decoder.DownloadCompleted += (_, _) =>
        {
            completed = true;
            loop.Continue = false;
        };
        decoder.DownloadFailed += (_, _) => loop.Continue = false;
        server.Release();
        Pump(loop);
        var thumbnail = frame.Thumbnail;
        var cloneThumbnail = clone.Thumbnail;
        await Assert.That(initiallyEmpty).IsTrue();
        await Assert.That(completed).IsTrue();
        await Assert.That(thumbnail).IsNotNull();
        await Assert.That(cloneThumbnail).IsNotNull();
        await Assert.That(thumbnail!.IsFrozen).IsTrue();
        await Assert.That(cloneThumbnail!.IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(thumbnail, frame.Thumbnail)).IsTrue();
        await Assert.That(ReferenceEquals(cloneThumbnail, clone.Thumbnail)).IsTrue();
        await Assert.That(ReferenceEquals(thumbnail, cloneThumbnail)).IsFalse();
    }

    /// <summary>Captures an exception from a pixel read on the current thread.</summary>
    /// <param name="frame">The frame to read.</param>
    /// <returns>The failure, or null when the read succeeded.</returns>
    private static InvalidOperationException? CapturePixelReadException(BitmapFrame frame)
    {
        const int Stride = 8;
        try
        {
            frame.CopyPixels(new byte[Stride], Stride, 0);
            return null;
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }

#if !WPF_ORACLE
    /// <summary>Starts a real download against a dispatcher already shut down on its owner thread.</summary>
    /// <param name="uri">The response URI.</param>
    /// <param name="started">Receives the download task.</param>
    private static void StartDownloadAfterShutdown(Uri uri, TaskCompletionSource<Task> started)
    {
        try
        {
            var decoder = BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.None, new(RequestCacheLevel.CacheOnly));
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            var method = typeof(LateBoundBitmapDecoder).GetMethod("DownloadAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            started.SetResult((Task)method.Invoke(decoder, null)!);
        }
        catch (Exception exception)
        {
            started.SetException(exception);
        }
    }

    /// <summary>Reads the runtime's exception-holder state without observing the fault under test.</summary>
    /// <param name="task">The faulted operation task.</param>
    /// <returns>Whether its exception was observed.</returns>
    private static bool IsTaskExceptionObserved(Task task)
    {
        const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var properties = typeof(Task).GetField("m_contingentProperties", Flags)!.GetValue(task)!;
        var holder = properties.GetType().GetField("m_exceptionsHolder", Flags)!.GetValue(properties)!;
        return (bool)holder.GetType().GetField("m_isHandled", Flags)!.GetValue(holder)!;
    }

#endif

    /// <summary>Pumps the owning dispatcher until the notification or timeout.</summary>
    /// <param name="frame">The frame stopped by the notification.</param>
    private static void Pump(DispatcherFrame frame)
    {
        const int TimeoutSeconds = 10;
        var dispatcher = Dispatcher.CurrentDispatcher;
        using var cancellation = new CancellationTokenSource();
        CancellationToken token = cancellation.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(TimeoutSeconds), token);
                _ = dispatcher.BeginInvoke(() => frame.Continue = false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
        });
        Dispatcher.PushFrame(frame);
        cancellation.Cancel();
    }

    /// <summary>Serves test-owned delayed bitmap responses.</summary>
    private sealed class ImageServer : IAsyncDisposable
    {
        /// <summary>A two-pixel red BMP.</summary>
        private const string Bmp = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";

        /// <summary>A three-frame GIF.</summary>
        private const string Gif = "R0lGODlhAgABAIAAAP8AAAAA/yH5BAQAAAAALAAAAAABAAEAAAICRAEAIfkECQAAAAAsAQAAAAEAAQAAAgJMAQAh+QQBAAAAACwAAAAAAQABAAACAkQBADs=";

        /// <summary>A three-pixel 24-bit DIB icon with an AND mask.</summary>
        private const string Icon = "AAABAAEAAwEAAAEAGAA4AAAAFgAAACgAAAADAAAAAgAAAAEAGAAAAAAADAAAAAAAAAAAAAAAAAAAAAAAAAAKFB4oMjxGUFoAAABAAAAA";

        /// <summary>The listener.</summary>
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        /// <summary>Bounds the server lifetime.</summary>
        private readonly CancellationTokenSource _cancellation = new(TimeSpan.FromSeconds(20));

        /// <summary>Controls when responses may be sent.</summary>
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The listener task.</summary>
        private readonly Task _task;

        /// <summary>The number of HTTP requests received.</summary>
        private int _requestCount;

        /// <summary>Initializes a new instance of the <see cref="ImageServer"/> class.</summary>
        internal ImageServer()
        {
            _listener.Start();
            _task = Task.Run(ServeAsync);
        }

        /// <summary>Gets the number of requests received by the server.</summary>
        internal int RequestCount => Volatile.Read(ref _requestCount);

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            await _cancellation.CancelAsync();
            _listener.Stop();
            try
            {
                await _task;
            }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
            {
            }
            catch (SocketException) when (_cancellation.IsCancellationRequested)
            {
            }
            catch (ObjectDisposedException) when (_cancellation.IsCancellationRequested)
            {
                // The server was about to accept another client when the listener stopped.
            }
            finally
            {
                ((IDisposable)_listener).Dispose();
                _cancellation.Dispose();
            }
        }

        /// <summary>Returns the bitmap served by the success endpoint.</summary>
        /// <returns>Encoded BMP bytes.</returns>
        internal static byte[] BitmapBytes() => Convert.FromBase64String(Bmp);

        /// <summary>Returns a URI for this server.</summary>
        /// <param name="path">The resource path.</param>
        /// <returns>The URI.</returns>
        internal Uri UriFor(string path) => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/{path}");

        /// <summary>Allows the server to send its responses.</summary>
        internal void Release() => _release.TrySetResult();

        /// <summary>Accepts and answers requests.</summary>
        /// <returns>The server task.</returns>
        private async Task ServeAsync()
        {
            while (!_cancellation.IsCancellationRequested)
            {
                using var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
                await RespondAsync(client);
            }
        }

        /// <summary>Handles one request.</summary>
        /// <param name="client">The client.</param>
        /// <returns>The response task.</returns>
        private async Task RespondAsync(TcpClient client)
        {
            const int BufferSize = 1024;
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, false, BufferSize, leaveOpen: true);
            string? firstLine = await reader.ReadLineAsync(_cancellation.Token);
            if (firstLine is null)
            {
                return;
            }

            _ = Interlocked.Increment(ref _requestCount);

            while (!string.IsNullOrEmpty(await reader.ReadLineAsync(_cancellation.Token)))
            {
                // Consume the remaining headers before sending the response.
            }

            await _release.Task.WaitAsync(_cancellation.Token);
            string path = firstLine.Split(' ')[1];
            byte[] body = path switch
            {
                "/image" => Convert.FromBase64String(Bmp),
                "/gif" => Convert.FromBase64String(Gif),
                "/icon" => Convert.FromBase64String(Icon),
                "/invalid" => "invalid"u8.ToArray(),
                _ => [],
            };
            string status = path switch
            {
                "/redirect" => "302 Found",
                "/missing" => "404 Not Found",
                _ => "200 OK",
            };
            string location = path == "/redirect" ? "Location: /image\r\n" : string.Empty;
            const int OversizedLength = (32 * 1024 * 1024) + 1;
            int length = path == "/oversize" ? OversizedLength : body.Length;
            byte[] header = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\n{location}Content-Length: {length}\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(header, _cancellation.Token);
            await stream.WriteAsync(body, _cancellation.Token);
        }
    }
#if !WPF_ORACLE
    /// <summary>Captures the failure and task without observing the task exception.</summary>
    private sealed class FailureObservation
    {
        /// <summary>Gets or sets the dispatcher-routed exception.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Gets or sets the operation task.</summary>
        internal Task? Task { get; set; }
    }
#endif
}
