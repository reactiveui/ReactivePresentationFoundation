// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using System.Windows.Threading;
using RPF.Media;
using RPF.Presentation;
#if NET8_0
using VideoFixtureLock = object;
#else
using VideoFixtureLock = System.Threading.Lock;
#endif

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies actual video raster output and independently retained native frame lifetimes.</summary>
[NotInParallel]
public sealed partial class MediaVideoRenderingTests
{
    /// <summary>The width and height of the independently allocated source frame.</summary>
    private const int FrameExtent = 4;

    /// <summary>The bytes per straight-alpha RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The padded source row stride.</summary>
    private const int RowStride = (FrameExtent + 1) * BytesPerPixel;

    /// <summary>The complete accessible source allocation size, including row padding.</summary>
    private const int FrameBytes = RowStride * FrameExtent;

    /// <summary>The last source pixel coordinate.</summary>
    private const int LastFramePixel = FrameExtent - 1;

    /// <summary>The arranged element's taller extent for aspect-layout checks.</summary>
    private const int TallExtent = FrameExtent * 2;

    /// <summary>The last row inside the taller arranged element.</summary>
    private const int LastTallPixel = TallExtent - 1;

    /// <summary>The larger raster width, exposing pixels outside the element's clip.</summary>
    private const int SurfaceWidth = FrameExtent + 2;

    /// <summary>The first row of a centered uniform video rectangle.</summary>
    private const int UniformTop = FrameExtent / 2;

    /// <summary>The last row of a centered uniform video rectangle.</summary>
    private const int UniformBottom = UniformTop + FrameExtent - 1;

    /// <summary>The first white row below the uniformly fitted video.</summary>
    private const int UniformLetterboxBottom = UniformBottom + 1;

    /// <summary>The alpha stored in the bottom-right red quadrant.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>The white background contribution beneath half-alpha red.</summary>
    private const byte BackgroundChannel = byte.MaxValue - HalfAlpha;

    /// <summary>The row-padding marker which must never become a displayed pixel.</summary>
    private const byte PaddingMarker = 77;

    /// <summary>The bounded fixture observation deadline.</summary>
    private const int WaitSeconds = 5;

    /// <summary>The independent synthetic source URI.</summary>
    private const string SourceUri = "file:///skia-video-fixture.rgba";

    /// <summary>Gets the immutable RGBA quadrants and sentinel padding for four top-down rows.</summary>
    private static ReadOnlySpan<byte> FixturePixels =>
    [
        byte.MaxValue, 0, 0, byte.MaxValue, byte.MaxValue, 0, 0, byte.MaxValue,
        0, 0, byte.MaxValue, byte.MaxValue, 0, 0, byte.MaxValue, byte.MaxValue,
        PaddingMarker, PaddingMarker, PaddingMarker, PaddingMarker,
        byte.MaxValue, 0, 0, byte.MaxValue, byte.MaxValue, 0, 0, byte.MaxValue,
        0, 0, byte.MaxValue, byte.MaxValue, 0, 0, byte.MaxValue, byte.MaxValue,
        PaddingMarker, PaddingMarker, PaddingMarker, PaddingMarker,
        0, byte.MaxValue, 0, byte.MaxValue, 0, byte.MaxValue, 0, byte.MaxValue,
        byte.MaxValue, 0, 0, HalfAlpha, byte.MaxValue, 0, 0, HalfAlpha,
        PaddingMarker, PaddingMarker, PaddingMarker, PaddingMarker,
        0, byte.MaxValue, 0, byte.MaxValue, 0, byte.MaxValue, 0, byte.MaxValue,
        byte.MaxValue, 0, 0, HalfAlpha, byte.MaxValue, 0, 0, HalfAlpha,
        PaddingMarker, PaddingMarker, PaddingMarker, PaddingMarker,
    ];

    /// <summary>Actual frame events enable padded straight-alpha video raster output and each paint releases its scoped lease.</summary>
    [Test]
    public void VideoRasterPreservesRgbaAlphaStrideAndScopedLeaseRelease()
    {
        const int PaintPasses = 2;
        var provider = new FixtureProvider();
        using var providerScope = new ProviderScope(provider);
        var player = new MediaPlayer();
        var visual = CreateVideoDrawing(player);
        try
        {
            var session = OpenPlayer(player, provider);
            using var beforeFrame = Render(visual, FrameExtent, FrameExtent);
            CheckWhiteRaster(beforeFrame);
            Check(session.FrameAcquisitions == 0, "No frame may be acquired before a real frame-available event.");
            PublishFrame(session);
            Check(session.FrameAcquisitions == 1, "The controller must acquire the actual provider frame when the event publishes.");
            var pixels = session.Pixels;
            var created = pixels.CreatedLeases;
            var disposed = pixels.DisposedLeases;
            var references = pixels.OutstandingReferences;
            using var bitmap = Render(visual, FrameExtent, FrameExtent);
            CheckQuadrants(bitmap, 0, LastFramePixel);
            Check(pixels.CreatedLeases == created + 1, "Rendering must retain one independent frame lease.");
            Check(pixels.DisposedLeases == disposed + 1, "Rendering must release its lease before returning.");
            Check(pixels.OutstandingReferences == references, "Synchronous paint must leave no additional allocation reference.");
            using var secondPaint = Render(visual, FrameExtent, FrameExtent);
            CheckQuadrants(secondPaint, 0, LastFramePixel);
            Check(pixels.CreatedLeases == created + PaintPasses, "Each actual paint must retain its own allocation lifetime.");
            Check(pixels.DisposedLeases == disposed + PaintPasses, "Repeated paints must release both independently acquired leases.");
            ClosePlayer(player, provider);
            Check(pixels.Freed, "Closing the source must reclaim the allocation after controller and session ownership end.");
            Check(pixels.CreatedLeases == pixels.DisposedLeases, "All acquired leases must be released after source closure.");
            CheckQuadrants(bitmap, 0, LastFramePixel);
        }
        finally
        {
            ClosePlayer(player, provider);
        }
    }

    /// <summary>Actual MediaElement aspect layout letterboxes Uniform and clips an enlarged UniformToFill video to its arranged bounds.</summary>
    [Test]
    public void MediaElementUniformAndFillRenderAspectAndClip()
    {
        const int SessionAndControllerReferences = 2;
        var provider = new FixtureProvider();
        using var providerScope = new ProviderScope(provider);
        var element = new Controls.MediaElement
        {
            Width = FrameExtent,
            Height = TallExtent,
            LoadedBehavior = Controls.MediaState.Manual,
            UnloadedBehavior = Controls.MediaState.Manual,
            Stretch = Stretch.Uniform,
        };
        try
        {
            var session = OpenElement(element, provider);
            PublishFrame(session);
            element.Measure(new(FrameExtent, TallExtent));
            element.Arrange(new(0, 0, FrameExtent, TallExtent));
            using var uniform = Render(element, SurfaceWidth, TallExtent);
            CheckPixel(uniform, 0, 0, SKColors.White);
            CheckPixel(uniform, 0, UniformLetterboxBottom, SKColors.White);
            CheckQuadrants(uniform, UniformTop, UniformBottom);
            CheckOutsideElementClip(uniform);
            element.Stretch = Stretch.UniformToFill;
            element.Width = double.NaN;
            element.Height = double.NaN;
            element.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            element.Arrange(new(0, 0, FrameExtent, TallExtent));
            Size actualFillSize = new(element.ActualWidth, element.ActualHeight);
            Size expectedFillSize = new(FrameExtent, TallExtent);
            Check(actualFillSize == expectedFillSize, "The naturally measured fill element must render in its independently arranged four-by-eight slot.");
            using var fill = Render(element, SurfaceWidth, TallExtent);
            CheckQuadrants(fill, 0, LastTallPixel);
            CheckOutsideElementClip(fill);
            Check(session.Pixels.OutstandingReferences == SessionAndControllerReferences, "Both aspect paints must release their leases, preserving only session and current-frame ownership.");
            Check(session.Pixels.CreatedLeases == session.Pixels.DisposedLeases + 1, "The sole unreturned lease must be the controller's current frame.");
        }
        finally
        {
            element.Close();
            WaitForDisposal(provider);
        }

        Check(provider.Last!.Pixels.Freed, "Closing the real element must release the final native frame ownership.");
    }

    /// <summary>A separately acquired public drawing lease keeps complete native pixels valid after player Close and session disposal.</summary>
    [Test]
    public void RetainedFrameSurvivesCloseAndFrozenSourceStopsPainting()
    {
        var provider = new FixtureProvider();
        using var providerScope = new ProviderScope(provider);
        var player = new MediaPlayer();
        IMediaFrameLease? retained = null;
        try
        {
            var session = OpenPlayer(player, provider);
            PublishFrame(session);
            var visual = CreateVideoDrawing(player);
            using var replay = new DrawingRecorder();
            visual.RenderDrawing(replay);
            var command = (VideoDrawCommand)replay.Commands[0];
            retained = command.AcquireFrame() ?? throw new InvalidOperationException("The published real frame was not available through the public drawing command.");
            CheckNativePixels(retained);
            ClosePlayer(player, provider);
            Check(session.Disposed, "Close must finish actual asynchronous session disposal before retained-frame checks.");
            Check(!session.Pixels.Freed, "An independently retained drawing lease must prevent premature native reclamation.");
            Check(session.Pixels.OutstandingReferences == 1, "Only the independently acquired drawing lease may remain after Close.");
            CheckNativePixels(retained);
            var created = session.Pixels.CreatedLeases;
            player.Freeze();
            using var afterClose = Render(visual, FrameExtent, FrameExtent);
            CheckWhiteRaster(afterClose);
            Check(session.Pixels.CreatedLeases == created, "Closed frozen sources must not retain or paint the detached old frame.");
            CheckNativePixels(retained);
            retained.Dispose();
            retained = null;
            Check(session.Pixels.Freed, "Releasing the last retained lease must reclaim its native allocation.");
            Check(session.Pixels.CreatedLeases == session.Pixels.DisposedLeases, "Every independently acquired lease must be released exactly once.");
        }
        finally
        {
            retained?.Dispose();
            if (!player.IsFrozen)
            {
                ClosePlayer(player, provider);
            }
        }
    }

    /// <summary>A genuine provider failure clears an already painted frame and invalidates before user failure handling.</summary>
    [Test]
    public void ProviderFailureInvalidatesAndClearsPublishedVideoRaster()
    {
        var provider = new FixtureProvider();
        using var providerScope = new ProviderScope(provider);
        var player = new MediaPlayer();
        FailureRasterProbe? probe = null;
        try
        {
            var session = OpenPlayer(player, provider);
            PublishFrame(session);
            var visual = CreateVideoDrawing(player);
            using var beforeFailure = Render(visual, FrameExtent, FrameExtent);
            CheckQuadrants(beforeFailure, 0, LastFramePixel);
            probe = FailureRasterProbe.Observe(player, visual, null, null);
            var providerFailure = new InvalidDataException("provider frame failure fixture");
            session.PublishFailure(providerFailure);
            WaitUntil(() => probe.FailedCalls == 1);
            Check(ReferenceEquals(probe.ProviderError, providerFailure), "The actual failure event must preserve the provider's error identity.");
            Check(probe.Invalidations > 0, "Clearing a published frame must invalidate its retained visual before user failure handling.");
            using var afterFailure = Render(visual, FrameExtent, FrameExtent);
            CheckWhiteRaster(afterFailure);
            WaitForDisposal(provider);
            Check(session.Pixels.Freed, "Terminal failure must release actual session and current-frame native ownership.");
        }
        finally
        {
            probe?.Dispose();
            ClosePlayer(player, provider);
        }
    }

    /// <summary>Notification exceptions cannot skip cleared-frame raster invalidation or replace the first callback failure.</summary>
    /// <param name="throwOnInvalidation">Whether invalidation throws before the user failure callback also throws.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void RejectedTransportFailurePreservesFirstNotificationError(bool throwOnInvalidation)
    {
        var provider = new FixtureProvider();
        using var providerScope = new ProviderScope(provider);
        var player = new MediaPlayer();
        FailureRasterProbe? probe = null;
        try
        {
            var session = OpenPlayer(player, provider);
            PublishFrame(session);
            var visual = CreateVideoDrawing(player);
            using var beforeFailure = Render(visual, FrameExtent, FrameExtent);
            CheckQuadrants(beforeFailure, 0, LastFramePixel);
            var callbackFailure = new InvalidOperationException("user media failure fixture");
            var invalidationFailure = throwOnInvalidation ? new InvalidOperationException("visual invalidation failure fixture") : null;
            probe = FailureRasterProbe.Observe(player, visual, callbackFailure, invalidationFailure);
            session.RejectCommands = true;
            var failure = CaptureFailure(player.Pause);
            Check(ReferenceEquals(failure, invalidationFailure ?? callbackFailure), "Terminal failure must preserve the first actual notification exception.");
            Check(probe.FailedCalls == 1, "User MediaFailed handling must run once even when earlier frame invalidation throws.");
            Check(probe.Invalidations > 0, "Cleared-frame invalidation must precede a throwing user MediaFailed callback.");
            Check(
                probe.ProviderError is InvalidOperationException && !ReferenceEquals(probe.ProviderError, callbackFailure),
                "MediaFailed must report the actual rejected provider command rather than a callback exception.");
            using var afterFailure = Render(visual, FrameExtent, FrameExtent);
            CheckWhiteRaster(afterFailure);
            WaitForDisposal(provider);
            Check(session.Pixels.Freed, "Notification exceptions must not skip final native session or frame cleanup.");
        }
        finally
        {
            probe?.Dispose();
            ClosePlayer(player, provider);
        }
    }

    /// <summary>Creates retained video through the public drawing transaction without acquiring pixels early.</summary>
    /// <param name="player">The genuine playback source.</param>
    /// <returns>The retained drawing visual.</returns>
    private static DrawingVisual CreateVideoDrawing(MediaPlayer player)
    {
        var visual = new DrawingVisual();
        using var drawing = visual.RenderOpen();
        drawing.DrawVideo(player, new(0, 0, FrameExtent, FrameExtent));
        return visual;
    }

    /// <summary>Opens a genuine player and waits for its deferred public opened event.</summary>
    /// <param name="player">The owner-thread media player.</param>
    /// <param name="provider">The independent provider installed for this scenario.</param>
    /// <returns>The session opened by the actual player controller.</returns>
    private static FixtureSession OpenPlayer(MediaPlayer player, FixtureProvider provider)
    {
        var events = new OpenEvents();
        player.MediaOpened += events.OnOpened;
        player.MediaFailed += events.OnFailed;
        player.Open(new(SourceUri));
        WaitUntil(() => events.Opened, events);
        Check(
            player.HasVideo && player.NaturalVideoWidth == FrameExtent && player.NaturalVideoHeight == FrameExtent,
            "The actual player must publish validated natural video metadata before opening completes.");
        return provider.Last ?? throw new InvalidOperationException("The real player did not open a provider session.");
    }

    /// <summary>Opens a genuine manual MediaElement and waits for its deferred routed opened event.</summary>
    /// <param name="element">The owner-thread media element.</param>
    /// <param name="provider">The independent provider installed for this scenario.</param>
    /// <returns>The session opened by the element's actual player controller.</returns>
    private static FixtureSession OpenElement(Controls.MediaElement element, FixtureProvider provider)
    {
        var events = new OpenEvents();
        element.MediaOpened += (_, _) => events.OnOpened(element, EventArgs.Empty);
        element.MediaFailed += (_, error) => events.RecordFailure(error.ErrorException);
        element.Source = new(SourceUri);
        element.Play();
        WaitUntil(() => events.Opened, events);
        Check(
            element.HasVideo && element.NaturalVideoWidth == FrameExtent && element.NaturalVideoHeight == FrameExtent,
            "The actual element must expose the provider's validated natural video metadata.");
        return provider.Last ?? throw new InvalidOperationException("The real element did not open a provider session.");
    }

    /// <summary>Delivers a genuine ordered frame-available event and pumps the actual owner publication.</summary>
    /// <param name="session">The actual provider session.</param>
    private static void PublishFrame(FixtureSession session)
    {
        session.PublishFrame();
        WaitUntil(() => session.FrameAcquisitions == 1);
    }

    /// <summary>Closes the owner-thread player and waits for real asynchronous session teardown.</summary>
    /// <param name="player">The owner-thread player.</param>
    /// <param name="provider">The provider whose session must release ownership.</param>
    private static void ClosePlayer(MediaPlayer player, FixtureProvider provider)
    {
        player.Close();
        WaitForDisposal(provider);
    }

    /// <summary>Waits for the actual provider session to dispose, or for a failed open to remain sessionless.</summary>
    /// <param name="provider">The scenario's independent provider.</param>
    private static void WaitForDisposal(FixtureProvider provider) => WaitUntil(() => provider.Last?.Disposed is not false);

    /// <summary>Pumps finite actual dispatcher work without sleeps, private state access or fabricated callbacks.</summary>
    /// <param name="condition">The public or provider-observable completion condition.</param>
    /// <param name="events">Optional public open/failure observation.</param>
    private static void WaitUntil(Func<bool> condition, OpenEvents? events = null)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var started = Stopwatch.GetTimestamp();
        while (!condition())
        {
            if (events?.Failure is { } failure)
            {
                throw new InvalidOperationException("The actual media source failed before raster publication.", failure);
            }

            if (Stopwatch.GetElapsedTime(started) > TimeSpan.FromSeconds(WaitSeconds))
            {
                throw new TimeoutException("The synthetic video session did not complete its real dispatcher publication before the fixture deadline.");
            }

            dispatcher.Pump();
            _ = Thread.Yield();
        }
    }

    /// <summary>Renders actual retained commands to an opaque white raster.</summary>
    /// <param name="visual">The real visual or media element.</param>
    /// <param name="width">The raster width.</param>
    /// <param name="height">The raster height.</param>
    /// <returns>The caller-owned painted raster.</returns>
    private static SKBitmap Render(Visual visual, int width, int height)
    {
        var bitmap = new SKBitmap(width, height);
        try
        {
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.White);
            new SkiaVisualRenderer().Render(visual, canvas);
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    /// <summary>Checks that no video pixel reaches any raster column outside the arranged element width.</summary>
    /// <param name="bitmap">The larger actual raster exposing the element's right overflow.</param>
    private static void CheckOutsideElementClip(SKBitmap bitmap)
    {
        for (var x = FrameExtent; x < bitmap.Width; x++)
        {
            for (var y = 0; y < bitmap.Height; y++)
            {
                CheckPixel(bitmap, x, y, SKColors.White);
            }
        }
    }

    /// <summary>Checks every destination pixel before first-frame publication or after source closure.</summary>
    /// <param name="bitmap">The actual video raster.</param>
    private static void CheckWhiteRaster(SKBitmap bitmap)
    {
        for (var x = 0; x < bitmap.Width; x++)
        {
            for (var y = 0; y < bitmap.Height; y++)
            {
                CheckPixel(bitmap, x, y, SKColors.White);
            }
        }
    }

    /// <summary>Checks exact solid quadrant corners, including straight-alpha blending over white.</summary>
    /// <param name="bitmap">The actual raster.</param>
    /// <param name="top">The top row of the displayed video.</param>
    /// <param name="bottom">The bottom row of the displayed video.</param>
    private static void CheckQuadrants(SKBitmap bitmap, int top, int bottom)
    {
        CheckPixel(bitmap, 0, top, SKColors.Red);
        CheckPixel(bitmap, LastFramePixel, top, SKColors.Blue);
        CheckPixel(bitmap, 0, bottom, SKColors.Lime);
        CheckPixel(bitmap, LastFramePixel, bottom, new(byte.MaxValue, BackgroundChannel, BackgroundChannel, byte.MaxValue));
    }

    /// <summary>Checks one meaningful pixel through the real Skia raster result.</summary>
    /// <param name="bitmap">The painted bitmap.</param>
    /// <param name="x">The sampled column.</param>
    /// <param name="y">The sampled row.</param>
    /// <param name="expected">The expected RGBA color after compositing.</param>
    private static void CheckPixel(SKBitmap bitmap, int x, int y, SKColor expected)
    {
        var actual = bitmap.GetPixel(x, y);
        Check(actual == expected, $"The video pixel at ({x}, {y}) must be {expected}, but was {actual}.");
    }

    /// <summary>Copies the complete allocation while the independent lease protects it and verifies all original pixels and padding.</summary>
    /// <param name="lease">The active independent public frame lease.</param>
    private static void CheckNativePixels(IMediaFrameLease lease)
    {
        var descriptor = lease.Descriptor;
        Check(descriptor.Width == FrameExtent && descriptor.Height == FrameExtent, "Retained frame geometry must remain immutable after source closure.");
        Check(descriptor.RowBytes == RowStride && descriptor.ByteLength == FrameBytes, "The active lease must preserve its padded allocation bounds.");
        var actual = new byte[FrameBytes];
        Marshal.Copy(lease.PixelAddress, actual, 0, actual.Length);
        Check(actual.AsSpan().SequenceEqual(FixturePixels), "The independently retained allocation must preserve every RGBA pixel and padding byte after Close.");
    }

    /// <summary>Captures the actual synchronous public operation failure for exception identity assertions.</summary>
    /// <param name="operation">The real player command.</param>
    /// <returns>The actual thrown exception, or null when the operation unexpectedly succeeds.</returns>
    private static Exception? CaptureFailure(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Fails a behavioral fixture requirement while leaving all ownership cleanup active.</summary>
    /// <param name="condition">The observable requirement.</param>
    /// <param name="message">The specific failure message.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Records public failure ordering and paints the cleared frame inside the actual user callback.</summary>
    private sealed class FailureRasterProbe : IDisposable
    {
        /// <summary>The actual player whose failure callback is observed.</summary>
        private readonly MediaPlayer _player;

        /// <summary>The actual retained video drawing whose invalidations are observed.</summary>
        private readonly DrawingVisual _visual;

        /// <summary>The optional user callback exception after the cleared raster is verified.</summary>
        private readonly Exception? _callbackFailure;

        /// <summary>The optional earlier invalidation callback exception.</summary>
        private readonly Exception? _invalidationFailure;

        /// <summary>Initializes a new instance of the <see cref="FailureRasterProbe"/> class.</summary>
        /// <param name="player">The real source.</param>
        /// <param name="visual">The retained video drawing.</param>
        /// <param name="callbackFailure">The optional user failure exception.</param>
        /// <param name="invalidationFailure">The optional earlier invalidation exception.</param>
        private FailureRasterProbe(MediaPlayer player, DrawingVisual visual, Exception? callbackFailure, Exception? invalidationFailure)
        {
            _player = player;
            _visual = visual;
            _callbackFailure = callbackFailure;
            _invalidationFailure = invalidationFailure;
        }

        /// <summary>Gets actual source failure callback count.</summary>
        internal int FailedCalls { get; private set; }

        /// <summary>Gets actual cleared-frame visual invalidation count.</summary>
        internal int Invalidations { get; private set; }

        /// <summary>Gets the real error delivered by the provider/controller path.</summary>
        internal Exception? ProviderError { get; private set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            _player.MediaFailed -= OnFailed;
            _visual.Invalidated -= OnInvalidated;
        }

        /// <summary>Attaches a fully constructed observer to actual public events.</summary>
        /// <param name="player">The real source.</param>
        /// <param name="visual">The retained drawing.</param>
        /// <param name="callbackFailure">The optional user failure exception.</param>
        /// <param name="invalidationFailure">The optional invalidation exception.</param>
        /// <returns>The scoped event observer.</returns>
        internal static FailureRasterProbe Observe(MediaPlayer player, DrawingVisual visual, Exception? callbackFailure, Exception? invalidationFailure)
        {
            var probe = new FailureRasterProbe(player, visual, callbackFailure, invalidationFailure);
            visual.Invalidated += probe.OnInvalidated;
            player.MediaFailed += probe.OnFailed;
            return probe;
        }

        /// <summary>Records actual invalidation before optionally throwing its specific first failure.</summary>
        /// <param name="sender">The drawing source.</param>
        /// <param name="args">The visual event arguments.</param>
        private void OnInvalidated(object? sender, EventArgs args)
        {
            Invalidations++;
            if (_invalidationFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }

        /// <summary>Verifies committed raster clearing and invalidation before a user failure handler can throw.</summary>
        /// <param name="sender">The actual media source.</param>
        /// <param name="args">The actual terminal provider error.</param>
        private void OnFailed(object? sender, ExceptionEventArgs args)
        {
            FailedCalls++;
            ProviderError = args.ErrorException;
            Check(Invalidations > 0, "The retained drawing must be invalidated before MediaFailed invokes user code.");
            using var raster = Render(_visual, FrameExtent, FrameExtent);
            CheckWhiteRaster(raster);
            if (_callbackFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }
    }

    /// <summary>Records real deferred player events after the source and observer have both been constructed.</summary>
    private sealed class OpenEvents
    {
        /// <summary>Gets whether the actual source opened.</summary>
        internal bool Opened { get; private set; }

        /// <summary>Gets an actual public source failure.</summary>
        internal Exception? Failure { get; private set; }

        /// <summary>Observes the actual owner-thread opened event.</summary>
        /// <param name="sender">The media source.</param>
        /// <param name="args">The event arguments.</param>
        internal void OnOpened(object? sender, EventArgs args) => Opened = true;

        /// <summary>Observes the actual owner-thread player failure event.</summary>
        /// <param name="sender">The media source.</param>
        /// <param name="args">The real player failure arguments.</param>
        internal void OnFailed(object? sender, ExceptionEventArgs args) => RecordFailure(args.ErrorException);

        /// <summary>Records either a routed element failure or an ordinary player failure.</summary>
        /// <param name="error">The real public failure.</param>
        internal void RecordFailure(Exception error) => Failure = error;
    }

    /// <summary>Restores the previous provider even when raster or lifetime assertions fail.</summary>
    private sealed class ProviderScope : IDisposable
    {
        /// <summary>The original provider to restore.</summary>
        private readonly IMediaProvider? _previous;

        /// <summary>Initializes a new instance of the <see cref="ProviderScope"/> class.</summary>
        /// <param name="provider">The independent synthetic provider.</param>
        internal ProviderScope(IMediaProvider provider)
        {
            _previous = MediaServices.Provider;
            MediaServices.Provider = provider;
        }

        /// <inheritdoc/>
        public void Dispose() => MediaServices.Provider = _previous;
    }

    /// <summary>Allocates independent source pixels through the actual public session boundary.</summary>
    private sealed class FixtureProvider : IMediaProvider
    {
        /// <summary>The actual asynchronously opened session.</summary>
        private FixtureSession? _last;

        /// <summary>Gets the current session published across provider and owner threads.</summary>
        internal FixtureSession? Last => Volatile.Read(ref _last);

        /// <inheritdoc/>
        public ValueTask<IMediaSession> OpenAsync(MediaOpenRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var session = new FixtureSession(request.SourceGeneration);
            Volatile.Write(ref _last, session);
            return ValueTask.FromResult<IMediaSession>(session);
        }
    }

    /// <summary>Publishes bounded real frame events and owns only its independent allocation reference.</summary>
    private sealed class FixtureSession : IMediaSession
    {
        /// <summary>The bounded single-frame fixture event capacity.</summary>
        private const int EventCapacity = 2;

        /// <summary>The bounded actual provider event stream.</summary>
        private readonly Channel<MediaEvent> _events = Channel.CreateBounded<MediaEvent>(EventCapacity);

        /// <summary>The exactly immutable initial provider state.</summary>
        private readonly MediaSnapshot _snapshot;

        /// <summary>The actual current-frame acquisition count.</summary>
        private int _frameAcquisitions;

        /// <summary>The asynchronously published disposal completion.</summary>
        private int _disposed;

        /// <summary>Initializes a new instance of the <see cref="FixtureSession"/> class.</summary>
        /// <param name="generation">The source generation allocated by the actual controller.</param>
        internal FixtureSession(ulong generation)
        {
            _snapshot = new(generation, 0, 1, MediaPlaybackState.Paused, TimeSpan.Zero, false, null, null);
            Pixels = new(generation);
        }

        /// <inheritdoc/>
        public MediaMetadata Metadata { get; } = new(new(TimeSpan.FromSeconds(1)), FrameExtent, FrameExtent, false, true, true, true);

        /// <inheritdoc/>
        public MediaSnapshot InitialSnapshot => _snapshot;

        /// <summary>Gets the independently allocated native RGBA storage and lifetime counters.</summary>
        internal NativePixels Pixels { get; }

        /// <summary>Gets how many actual controller frame acquisitions occurred.</summary>
        internal int FrameAcquisitions => Volatile.Read(ref _frameAcquisitions);

        /// <summary>Gets whether asynchronous session disposal completed.</summary>
        internal bool Disposed => Volatile.Read(ref _disposed) != 0;

        /// <summary>Gets or sets whether subsequent actual transport commands are rejected.</summary>
        internal bool RejectCommands { get; set; }

        /// <inheritdoc/>
        public MediaCommandResult TryCommand(MediaCommand command) => RejectCommands ? MediaCommandResult.Busy : MediaCommandResult.Accepted;

        /// <inheritdoc/>
        public async IAsyncEnumerable<MediaEvent> ReadEventsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var record in _events.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                yield return record;
            }
        }

        /// <inheritdoc/>
        public IMediaFrameLease? TryAcquireFrame()
        {
            _ = Interlocked.Increment(ref _frameAcquisitions);
            return Pixels.CreateLease();
        }

        /// <inheritdoc/>
        public void Cancel() => _ = _events.Writer.TryComplete();

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            Pixels.Dispose();
            Volatile.Write(ref _disposed, 1);
            return ValueTask.CompletedTask;
        }

        /// <summary>Queues a genuine terminal provider event after its frame was actually published and painted.</summary>
        /// <param name="error">The independently supplied provider failure.</param>
        internal void PublishFailure(Exception error)
        {
            var snapshot = _snapshot with { State = MediaPlaybackState.Failed };
            Check(_events.Writer.TryWrite(new(MediaEventKind.Failed, snapshot, error)), "The bounded provider stream must accept the actual terminal failure event.");
        }

        /// <summary>Queues one genuine ordered event instead of setting any private controller frame field.</summary>
        internal void PublishFrame()
        {
            Check(_events.Writer.TryWrite(new(MediaEventKind.FrameAvailable, _snapshot)), "The bounded provider stream must accept its single frame publication.");
        }
    }

    /// <summary>Owns immutable independently allocated RGBA bytes until the final session or lease reference is released.</summary>
    private sealed class NativePixels : IDisposable
    {
        /// <summary>Serializes independent reference acquisition and final reclamation.</summary>
        private readonly VideoFixtureLock _gate = new();

        /// <summary>The immutable descriptor for the independently allocated storage.</summary>
        private readonly MediaFrameDescriptor _descriptor;

        /// <summary>The native allocation, cleared after its final reference releases.</summary>
        private nint _address;

        /// <summary>The count including the original session-owned reference.</summary>
        private int _references = 1;

        /// <summary>The total independently acquired lease references.</summary>
        private int _createdLeases;

        /// <summary>The total independently disposed lease references.</summary>
        private int _disposedLeases;

        /// <summary>The idempotent release state of the initial session reference.</summary>
        private int _sessionReleased;

        /// <summary>Initializes a new instance of the <see cref="NativePixels"/> class.</summary>
        /// <param name="generation">The actual source generation.</param>
        internal NativePixels(ulong generation)
        {
            _descriptor = new(generation, 1, TimeSpan.Zero, TimeSpan.FromSeconds(1), FrameExtent, FrameExtent, RowStride, FrameBytes);
            _address = Marshal.AllocHGlobal(FrameBytes);
            Marshal.Copy(FixturePixels.ToArray(), 0, _address, FrameBytes);
        }

        /// <summary>Gets the independently acquired lease count.</summary>
        internal int CreatedLeases => Volatile.Read(ref _createdLeases);

        /// <summary>Gets the independently returned lease count.</summary>
        internal int DisposedLeases => Volatile.Read(ref _disposedLeases);

        /// <summary>Gets the actual remaining allocation references.</summary>
        internal int OutstandingReferences => Volatile.Read(ref _references);

        /// <summary>Gets whether the final reference reclaimed native bytes.</summary>
        internal bool Freed => Volatile.Read(ref _address) == 0;

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _sessionReleased, 1) != 0)
            {
                return;
            }

            ReleaseReference();
        }

        /// <summary>Creates a new independent allocation lease, rejecting already reclaimed storage.</summary>
        /// <returns>The caller-owned frame lease.</returns>
        internal IMediaFrameLease CreateLease()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_address == 0, this);
                _references++;
                _createdLeases++;
                return new FrameLease(this, _descriptor, _address);
            }
        }

        /// <summary>Records one idempotently disposed lease and releases its allocation reference.</summary>
        private void ReleaseLease()
        {
            _ = Interlocked.Increment(ref _disposedLeases);
            ReleaseReference();
        }

        /// <summary>Reclaims the native allocation exactly when no session or independent lease reference remains.</summary>
        private void ReleaseReference()
        {
            lock (_gate)
            {
                _references--;
                if (_references != 0)
                {
                    return;
                }

                Marshal.FreeHGlobal(_address);
                Volatile.Write(ref _address, 0);
            }
        }

        /// <summary>Protects one independently disposable immutable frame allocation reference.</summary>
        /// <param name="pixels">The independently allocated storage.</param>
        /// <param name="descriptor">The immutable geometry.</param>
        /// <param name="address">The native bytes protected by this active lease.</param>
        private sealed class FrameLease(NativePixels pixels, MediaFrameDescriptor descriptor, nint address) : IMediaFrameLease
        {
            /// <summary>The active independent allocation reference.</summary>
            [SuppressMessage(
                "Usage",
                "CA2213",
                Justification = "Lease Dispose clears this field and calls ReleaseLease/ReleaseReference to free pixels on the last shared reference. Session Dispose owns a separate reference.")]
            private NativePixels? _pixels = pixels;

            /// <inheritdoc/>
            public MediaFrameDescriptor Descriptor { get; } = descriptor;

            /// <inheritdoc/>
            [SuppressMessage(
                "Interop",
                "SST2328",
                Justification = "Implements the public retained IMediaFrameLease pointer contract; the active independently allocated fixture lease protects this address.")]
            public nint PixelAddress
            {
                get
                {
                    ObjectDisposedException.ThrowIf(Volatile.Read(ref _pixels) is null, this);
                    return address;
                }
            }

            /// <inheritdoc/>
            public IMediaFrameLease Retain() => (Volatile.Read(ref _pixels) ?? throw new ObjectDisposedException(nameof(FrameLease))).CreateLease();

            /// <inheritdoc/>
            public void Dispose() => Interlocked.Exchange(ref _pixels, null)?.ReleaseLease();
        }
    }
}
