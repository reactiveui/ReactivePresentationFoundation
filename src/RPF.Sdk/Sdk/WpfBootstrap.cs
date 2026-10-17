// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

/// <summary>Owns optional portable desktop providers for one generated application lifetime.</summary>
internal static class RPFBootstrap
{
    /// <summary>Bounds caller waiting without force-freeing independently held native frames.</summary>
    private const int ShutdownSeconds = 10;

    /// <summary>The genuine owner dispatcher registered before application construction.</summary>
    private static global::System.Windows.Threading.Dispatcher? _dispatcher;

    /// <summary>The provider cleanup task, started without an owner-thread native wait.</summary>
    private static global::System.Threading.Tasks.Task _shutdown = global::System.Threading.Tasks.Task.CompletedTask;

    /// <summary>Tracks idempotent provider shutdown.</summary>
    private static bool _stopping;

    /// <summary>Admits one generated application invocation without allowing rejected reentry to retire its providers.</summary>
    private static int _running;

#if RPF_RUST_MEDIA
    /// <summary>The default media provider actually owned by this bootstrap, if registration was absent.</summary>
    private static global::RPF.Media.Rust.RustMediaProvider? _media;
#endif
#if RPF_RUST_VIEWPORT
    /// <summary>The default viewport provider actually owned by this bootstrap, if registration was absent.</summary>
    private static global::RPF.Viewport.Rust.RustViewportProvider? _viewport;
#endif

    /// <summary>Preserves window/input/text/image setup while lazily registering enabled absent native providers.</summary>
    internal static void Initialize()
    {
        var dispatcher = global::System.Windows.Threading.Dispatcher.CurrentDispatcher;
        dispatcher.VerifyAccess();
        if (dispatcher.HasShutdownStarted)
        {
            throw new global::System.InvalidOperationException("The desktop bootstrap requires a live owner dispatcher.");
        }

        if (_dispatcher is not null)
        {
            if (!global::System.Object.ReferenceEquals(_dispatcher, dispatcher))
            {
                throw new global::System.InvalidOperationException("The generated desktop bootstrap owns one application dispatcher.");
            }

            return;
        }

        _dispatcher = dispatcher;
        dispatcher.ShutdownStarted += OnShutdown;
        global::RPF.Platform.Rust.RustWpfBootstrap.Initialize();
        global::RPF.Presentation.PresentationRuntime.ComponentLoader = new global::RPF.Baml.BamlComponentLoader();
#if RPF_ENABLE_WEB_BROWSER
        global::RPF.Presentation.PresentationRuntime.BrowserBackendFactory ??= new global::RPF.Browser.Servo.ServoBrowserBackendFactory();
#endif
#if RPF_RUST_MEDIA
        if (global::RPF.Media.MediaServices.Provider is null)
        {
            var media = new global::RPF.Media.Rust.RustMediaProvider();
            if (global::RPF.Media.MediaServices.CompareExchangeProvider(media, null) is null)
            {
                _media = media;
            }
            else
            {
                // The unpublished losing default remains lazy and owns no actor or session.
                media.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
        }
#endif
#if RPF_RUST_VIEWPORT
        if (global::RPF.Presentation.ViewportServices.Provider is null)
        {
            var viewport = new global::RPF.Viewport.Rust.RustViewportProvider();
            if (global::RPF.Presentation.ViewportServices.CompareExchangeProvider(viewport, null) is null)
            {
                _viewport = viewport;
            }
            else
            {
                viewport.Dispose();
            }
        }
#endif
    }

    /// <summary>Runs a real generated application and preserves its first error through all mandatory cleanup paths.</summary>
    /// <param name="create">The actual generated application constructor.</param>
    /// <param name="initialize">The actual generated markup initializer.</param>
    /// <returns>The application shutdown exit code.</returns>
    internal static int Run(global::System.Func<global::System.Windows.Application> create, global::System.Action<global::System.Windows.Application> initialize)
    {
        var dispatcher = global::System.Windows.Threading.Dispatcher.CurrentDispatcher;
        if (global::System.Threading.Interlocked.CompareExchange(ref _running, 1, 0) != 0)
        {
            throw new global::System.InvalidOperationException("The generated desktop application is already running.");
        }

        global::RPF.Presentation.ApplicationConstruction? construction = null;
        global::System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        var exitCode = 0;
        try
        {
            construction = global::RPF.Presentation.PresentationRuntime.BeginApplicationConstruction();
            Initialize();
            var application = construction.Create(create);
            global::RPF.Presentation.PresentationRuntime.ActivateApplication(application);
            initialize(application);
            exitCode = application.Run();
        }
        catch (global::System.Exception exception)
        {
            failure = global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        finally
        {
            if (construction is not null && global::System.Object.ReferenceEquals(_dispatcher, dispatcher))
            {
                CaptureCleanup(() => construction.Application?.Shutdown(), ref failure);
                CaptureCleanup(BeginProviderShutdown, ref failure);
                CaptureCleanup(dispatcher.Pump, ref failure);
                CaptureCleanup(dispatcher.InvokeShutdown, ref failure);
                CaptureCleanup(WaitForProviderShutdown, ref failure);
            }

            global::System.Threading.Volatile.Write(ref _running, 0);
        }

        failure?.Throw();
        return exitCode;
    }

    /// <summary>Starts owner-safe retirement at dispatcher shutdown without joining native work.</summary>
    /// <param name="sender">The dispatcher.</param>
    /// <param name="args">The shutdown notification.</param>
    private static void OnShutdown(object? sender, global::System.EventArgs args) => BeginProviderShutdown();

    /// <summary>Deregisters only owned defaults, detaches viewport callbacks on their owner and starts asynchronous provider retirement.</summary>
    private static void BeginProviderShutdown()
    {
        if (_stopping)
        {
            return;
        }

        _stopping = true;
        var tasks = new global::System.Collections.Generic.List<global::System.Threading.Tasks.Task>();
        global::System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
#if RPF_RUST_VIEWPORT
        var viewport = _viewport;
        _viewport = null;
        if (viewport is not null)
        {
            _ = global::RPF.Presentation.ViewportServices.CompareExchangeProvider(null, viewport);

            CaptureCleanup(() => tasks.Add(viewport.DisposeAsync().AsTask()), ref failure);
        }
#endif
#if RPF_RUST_MEDIA
        var media = _media;
        _media = null;
        if (media is not null)
        {
            _ = global::RPF.Media.MediaServices.CompareExchangeProvider(null, media);

            CaptureCleanup(
                () => tasks.Add(global::System.Threading.Tasks.Task.Run(async () => await media.DisposeAsync().ConfigureAwait(false))),
                ref failure);
        }
#endif
        _shutdown = CompleteProviderShutdown(tasks, failure);
    }

    /// <summary>Observes all started provider cleanup tasks and retains the first owner-side or asynchronous cleanup failure.</summary>
    /// <param name="tasks">The actual provider retirements.</param>
    /// <param name="failure">The first owner-side cleanup error, if any.</param>
    /// <returns>Completion of every admitted provider cleanup.</returns>
    private static async global::System.Threading.Tasks.Task CompleteProviderShutdown(
        global::System.Collections.Generic.List<global::System.Threading.Tasks.Task> tasks,
        global::System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            await global::System.Threading.Tasks.Task.WhenAll(tasks).ConfigureAwait(false);
        }
        catch (global::System.Exception exception)
        {
            failure ??= global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Bounds shutdown waiting after owner callbacks have been retired; a timeout is a real cleanup failure.</summary>
    private static void WaitForProviderShutdown() => _shutdown.WaitAsync(global::System.TimeSpan.FromSeconds(ShutdownSeconds)).GetAwaiter().GetResult();

    /// <summary>Attempts a mandatory cleanup even after an earlier callback or application failure.</summary>
    /// <param name="operation">The real cleanup operation.</param>
    /// <param name="failure">The first exception retained for the caller.</param>
    private static void CaptureCleanup(global::System.Action operation, ref global::System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            operation();
        }
        catch (global::System.Exception exception)
        {
            failure ??= global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }
}
