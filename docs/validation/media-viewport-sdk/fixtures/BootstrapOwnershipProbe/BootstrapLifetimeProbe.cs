// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Windows;
using System.Windows.Threading;

/// <summary>Checks actual generated-bootstrap registration and exception cleanup in an independent fresh process.</summary>
internal static class BootstrapLifetimeProbe
{
    /// <summary>Checks constructor or markup failure without fabricating a native provider or starting a fake actor.</summary>
    /// <param name="args">Use constructor or initialize to select the failing application phase.</param>
    /// <returns>Zero only when original failure and actual default-provider ownership cleanup are correct.</returns>
    private static int Main(string[] args)
    {
        if (args.Length != 0 && args[0] is "constructor-show-throw" or "caller-current" or "caller-current-initialized")
        {
            return BootstrapConstructionProbe.Run(args[0]);
        }

        var expected = new InvalidOperationException("bootstrap application failure fixture");
        var custom = args.Length != 0 && args[0].StartsWith("custom-", StringComparison.Ordinal);
#if RPF_RUST_MEDIA
        RPF.Media.Rust.RustMediaProvider? media = custom ? new() : null;
        if (custom)
        {
            RPF.Media.MediaServices.Provider = media;
        }

        var configuredMedia = media;
        RPF.Media.Rust.RustMediaProvider? replacementMedia = null;
#endif
#if RPF_RUST_VIEWPORT
        var emptySource = EmptySource();
        RPF.Viewport.Rust.RustViewportProvider? viewport = custom ? new() : null;
        if (custom)
        {
            RPF.Presentation.ViewportServices.Provider = viewport;
        }

        var configuredViewport = viewport;
        RPF.Viewport.Rust.RustViewportProvider? replacementViewport = null;
#endif
        Exception? observed = null;
        try
        {
            RPFBootstrap.Run(() =>
            {
#if RPF_RUST_MEDIA
                media = RPF.Media.MediaServices.Provider as RPF.Media.Rust.RustMediaProvider
                    ?? throw new InvalidOperationException("The actual default media provider was not registered before application construction.");
                if (custom && !ReferenceEquals(media, configuredMedia))
                {
                    throw new InvalidOperationException("Bootstrap replaced the actual caller-owned media provider.");
                }

                if (media.ActiveNativeClientThreads != 0)
                {
                    throw new InvalidOperationException("Media bootstrap registration eagerly started a native actor.");
                }
#endif
#if RPF_RUST_VIEWPORT
                viewport = RPF.Presentation.ViewportServices.Provider as RPF.Viewport.Rust.RustViewportProvider
                    ?? throw new InvalidOperationException("The actual default viewport provider was not registered before application construction.");
                if (custom && !ReferenceEquals(viewport, configuredViewport))
                {
                    throw new InvalidOperationException("Bootstrap replaced the actual caller-owned viewport provider.");
                }

                if (viewport.ActiveNativeClientThreads != 0)
                {
                    throw new InvalidOperationException("Viewport bootstrap registration eagerly started a native actor.");
                }
#endif
                if (args.Length == 0 || args[0].EndsWith("constructor", StringComparison.Ordinal))
                {
                    throw expected;
                }

                return new Application();
            }, _ =>
            {
                if (args.Length != 0 && args[0] is "nested-initialize" or "foreign-initialize")
                {
                    var enteredRejectedConstructor = false;
                    Exception? rejection = null;
                    Action secondRun = () => RPFBootstrap.Run(() =>
                    {
                        enteredRejectedConstructor = true;
                        return new Application();
                    }, _ => throw new InvalidOperationException("A rejected invocation initialized an application."));
                    try
                    {
                        if (args[0] == "foreign-initialize")
                        {
                            System.Threading.Tasks.Task.Run(() =>
                            {
                                try
                                {
                                    secondRun();
                                }
                                finally
                                {
                                    Dispatcher.CurrentDispatcher.InvokeShutdown();
                                }
                            }).GetAwaiter().GetResult();
                        }
                        else
                        {
                            secondRun();
                        }
                    }
                    catch (InvalidOperationException exception)
                    {
                        rejection = exception;
                    }

                    if (rejection is null || enteredRejectedConstructor)
                    {
                        throw new InvalidOperationException("Reentrant/concurrent bootstrap invocation was not rejected before construction.");
                    }
#if RPF_RUST_MEDIA
                    if (!ReferenceEquals(RPF.Media.MediaServices.Provider, media))
                    {
                        throw new InvalidOperationException("Rejected invocation retired the running application's actual media registration.");
                    }
#endif
#if RPF_RUST_VIEWPORT
                    if (!ReferenceEquals(RPF.Presentation.ViewportServices.Provider, viewport))
                    {
                        throw new InvalidOperationException("Rejected invocation retired the running application's actual viewport registration.");
                    }
#endif
                }

                if (args.Length != 0 && args[0] == "replace-initialize")
                {
#if RPF_RUST_MEDIA
                    replacementMedia = new();
                    RPF.Media.MediaServices.Provider = replacementMedia;
#endif
#if RPF_RUST_VIEWPORT
                    replacementViewport = new();
                    RPF.Presentation.ViewportServices.Provider = replacementViewport;
#endif
                }

                throw expected;
            });
        }
        catch (Exception exception)
        {
            observed = exception;
        }

        if (!ReferenceEquals(observed, expected) || !Dispatcher.CurrentDispatcher.HasShutdownFinished)
        {
            throw new InvalidOperationException("Bootstrap did not preserve the application failure through completed dispatcher cleanup.", observed);
        }
#if RPF_RUST_MEDIA
        if (!ReferenceEquals(RPF.Media.MediaServices.Provider, replacementMedia ?? (custom ? media : null)) || media?.ActiveNativeClientThreads != 0)
        {
            throw new InvalidOperationException("Owned media registration or native actor lifetime leaked after bootstrap shutdown.");
        }
#endif
#if RPF_RUST_VIEWPORT
        if (!ReferenceEquals(RPF.Presentation.ViewportServices.Provider, replacementViewport ?? (custom ? viewport : null)) || viewport?.ActiveNativeClientThreads != 0)
        {
            throw new InvalidOperationException("Owned viewport registration or native actor lifetime leaked after bootstrap shutdown.");
        }

        if (custom)
        {
            viewport!.AcquireFrame(emptySource, 1, 1)?.Dispose();
        }
        else
        {
            var disposed = false;
            try { viewport!.AcquireFrame(emptySource, 1, 1)?.Dispose(); }
            catch (ObjectDisposedException) { disposed = true; }
            if (!disposed) throw new InvalidOperationException("Owned viewport default was deregistered without genuine provider disposal.");
        }

        replacementViewport?.AcquireFrame(emptySource, 1, 1)?.Dispose();
#endif
        if (args.Length == 2 && args[0] == "custom-initialize-native")
        {
#if RPF_RUST_MEDIA
            CallerOwnedNativeMedia(media!, args[1]);
#else
            throw new InvalidOperationException("The real caller-media reuse fixture requires the media feature enabled.");
#endif
        }
        if (custom)
        {
#if RPF_RUST_MEDIA
            media!.DisposeAsync().AsTask().GetAwaiter().GetResult();
            RPF.Media.MediaServices.Provider = null;
#endif
#if RPF_RUST_VIEWPORT
            viewport!.DisposeAsync().AsTask().GetAwaiter().GetResult();
            RPF.Presentation.ViewportServices.Provider = null;
#endif
        }

#if RPF_RUST_MEDIA
        replacementMedia?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        RPF.Media.MediaServices.Provider = null;
#endif
#if RPF_RUST_VIEWPORT
        replacementViewport?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        RPF.Presentation.ViewportServices.Provider = null;
#endif
        Console.WriteLine("PASS: real lazy provider registration, original application failure and actual provider ownership policy.");
        return 0;
    }

#if RPF_RUST_VIEWPORT
    /// <summary>Obtains an actual empty public scene command so usability checks start no native actor.</summary>
    private static RPF.Presentation.ViewportSceneSource EmptySource()
    {
        var visual = new System.Windows.Media.Media3D.Viewport3DVisual
        {
            Viewport = new Rect(0, 0, 1, 1),
            Camera = new System.Windows.Media.Media3D.OrthographicCamera(),
        };
        using var drawing = new System.Windows.Media.DrawingContext();
        visual.RenderDrawing(drawing);
        var source = ((System.Windows.Media.ViewportDrawCommand)drawing.Commands[0]).Source;
        visual.Viewport = new Rect(0, 0, 0, 0);
        return source;
    }
#endif

#if RPF_RUST_MEDIA
    /// <summary>Proves a caller-owned media provider still admits a genuine native source after generated bootstrap failure.</summary>
    private static void CallerOwnedNativeMedia(RPF.Media.Rust.RustMediaProvider provider, string fixture)
    {
        const int DeadlineSeconds = 15;
        const int PollMilliseconds = 5;
        var path = System.IO.Path.GetFullPath(fixture);
        var request = new RPF.Media.MediaOpenRequest(new Uri(path), 1, RPF.Media.MediaTransport.Pause,
            RPF.Media.MediaMix.Default, 1, true, RPF.Media.MediaResourceBudget.Default);
        var session = provider.OpenAsync(request, default).AsTask().WaitAsync(TimeSpan.FromSeconds(DeadlineSeconds)).GetAwaiter().GetResult();
        try
        {
            if (!session.Metadata.HasVideo) throw new InvalidOperationException("Actual independent native media fixture has no video.");
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            RPF.Media.IMediaFrameLease? frame = null;
            while ((frame = session.TryAcquireFrame()) is null)
            {
                if (elapsed.Elapsed > TimeSpan.FromSeconds(DeadlineSeconds)) throw new TimeoutException("Caller-owned native source produced no genuine frame.");
                System.Threading.Thread.Sleep(PollMilliseconds);
            }

            using (frame)
            {
                frame.Descriptor.Validate(request.Budget.VideoBytes);
                if (frame.PixelAddress == 0 || frame.Descriptor.ByteLength == 0) throw new InvalidOperationException("Actual caller-owned native frame has no readable allocation.");
                var bytes = new byte[checked((int)frame.Descriptor.ByteLength)];
                System.Runtime.InteropServices.Marshal.Copy(frame.PixelAddress, bytes, 0, bytes.Length);
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { callerOwnedNativeReuse = true, fixture = path,
                    descriptor = frame.Descriptor, actualPixelsSha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant() }));
            }
        }
        finally
        {
            session.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(DeadlineSeconds)).GetAwaiter().GetResult();
        }
    }
#endif
}
