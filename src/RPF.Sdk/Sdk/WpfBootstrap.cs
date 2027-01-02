// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using RPF.Baml;
using RPF.Platform;
using RPF.Presentation;
#if RPF_ENABLE_WEB_BROWSER
using RPF.Browser.Servo;
#endif
#if RPF_RUST_MEDIA
using RPF.Media;
#endif
#if RPF_RUST_VIEWPORT
using RPF.Viewport;
#endif

namespace RPF.Sdk.Internal;

/// <summary>Owns optional portable desktop providers for one generated application lifetime.</summary>
internal static class WpfBootstrap
{
    /// <summary>The assembly metadata key under which the SplashScreen build action records the resource name of the splash screen image.</summary>
    private const string SplashScreenMetadataKey = "RPF.SplashScreen";

    /// <summary>Bounds caller waiting without force-freeing independently held native frames.</summary>
    private const int ShutdownSeconds = 10;

    /// <summary>The genuine owner dispatcher registered before application construction.</summary>
    private static Dispatcher? _dispatcher;

    /// <summary>The provider cleanup task, started without an owner-thread native wait.</summary>
    private static Task _shutdown = Task.CompletedTask;

    /// <summary>Tracks idempotent provider shutdown.</summary>
    private static bool _stopping;

    /// <summary>Admits one generated application invocation without allowing rejected reentry to retire its providers.</summary>
    private static int _running;

#if RPF_RUST_MEDIA
    /// <summary>The default media provider actually owned by this bootstrap, if registration was absent.</summary>
    private static FFmpegMediaProvider? _media;
#endif
#if RPF_RUST_VIEWPORT
    /// <summary>The default viewport provider actually owned by this bootstrap, if registration was absent.</summary>
    private static SoftwareViewportProvider? _viewport;
#endif

    /// <summary>Preserves window/input/text/image setup while lazily registering enabled absent native providers.</summary>
    internal static void Initialize()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        dispatcher.VerifyAccess();
        if (dispatcher.HasShutdownStarted)
        {
            throw new InvalidOperationException("The desktop bootstrap requires a live owner dispatcher.");
        }

        if (_dispatcher is not null)
        {
            if (!ReferenceEquals(_dispatcher, dispatcher))
            {
                throw new InvalidOperationException("The generated desktop bootstrap owns one application dispatcher.");
            }

            return;
        }

        _dispatcher = dispatcher;
        dispatcher.ShutdownStarted += OnShutdown;
        InitializePlatform();
        PresentationRuntime.ComponentLoader = new BamlComponentLoader();
#if RPF_ENABLE_WEB_BROWSER
        PresentationRuntime.BrowserBackendFactory ??= new ServoBrowserBackendFactory();
#endif
#if RPF_RUST_MEDIA
        if (MediaServices.Provider is null)
        {
            var media = new FFmpegMediaProvider();
            if (MediaServices.CompareExchangeProvider(media, null) is null)
            {
                _media = media;
            }
            // An unpublished losing default remains lazy and owns no actor or session.
        }
#endif
#if RPF_RUST_VIEWPORT
        if (ViewportServices.Provider is not null)
        {
            return;
        }

        var viewport = new SoftwareViewportProvider();
        if (ViewportServices.CompareExchangeProvider(viewport, null) is null)
        {
            _viewport = viewport;
        }
        else
        {
            viewport.Dispose();
        }
#endif
    }

    /// <summary>Runs a real generated application and preserves its first error through all mandatory cleanup paths.</summary>
    /// <param name="create">The actual generated application constructor.</param>
    /// <param name="initialize">The actual generated markup initializer.</param>
    /// <returns>The application shutdown exit code.</returns>
    internal static async Task<int> RunAsync(Func<Application> create, Action<Application> initialize)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
        {
            throw new InvalidOperationException("The generated desktop application is already running.");
        }

        ApplicationConstruction? construction = null;
        ExceptionDispatchInfo? failure = null;
        var exitCode = 0;
        try
        {
            construction = PresentationRuntime.BeginApplicationConstruction();
            Initialize();
            ShowSplashScreen();
            var application = construction.Create(create);
            PresentationRuntime.ActivateApplication(application);
            initialize(application);
            exitCode = application.Run();
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            if (construction is not null && ReferenceEquals(_dispatcher, dispatcher))
            {
                CaptureCleanup(() => construction.Application?.Shutdown(), ref failure);
                CaptureCleanup(BeginProviderShutdown, ref failure);
                CaptureCleanup(dispatcher.Pump, ref failure);
                CaptureCleanup(dispatcher.InvokeShutdown, ref failure);
                failure = await CaptureCleanupAsync(WaitForProviderShutdownAsync, failure).ConfigureAwait(false);
            }

            Volatile.Write(ref _running, 0);
        }

        failure?.Throw();
        return exitCode;
    }

    /// <summary>Shows the splash screen that the SplashScreen build action recorded in the entry assembly, which closes once the first window loads.</summary>
    private static void ShowSplashScreen()
    {
        var assembly = Assembly.GetEntryAssembly();
        if (assembly is null)
        {
            return;
        }

        foreach (var metadata in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (metadata.Key == SplashScreenMetadataKey && !string.IsNullOrEmpty(metadata.Value))
            {
                new SplashScreen(assembly, metadata.Value).Show(autoClose: true);
                return;
            }
        }
    }

    /// <summary>Installs the window, input, clipboard and text services of the operating system the app runs on.</summary>
    private static void InitializePlatform()
    {
        if (RPF.Platform.PlatformBootstrap.TryInitialize())
        {
            return;
        }

#if RPF_PLATFORM_LINUX
        if (OperatingSystem.IsLinux())
        {
            RPF.Platform.Linux.LinuxWpfBootstrap.Initialize();
            return;
        }
#endif
        throw new PlatformNotSupportedException("No RPF window backend is available for this operating system.");
    }

    /// <summary>Starts owner-safe retirement at dispatcher shutdown without joining native work.</summary>
    /// <param name="sender">The dispatcher.</param>
    /// <param name="args">The shutdown notification.</param>
    private static void OnShutdown(object? sender, EventArgs args) => BeginProviderShutdown();

    /// <summary>Deregisters only owned defaults, detaches viewport callbacks on their owner and starts asynchronous provider retirement.</summary>
    private static void BeginProviderShutdown()
    {
        if (_stopping)
        {
            return;
        }

        _stopping = true;
        var tasks = new List<Task>();
        ExceptionDispatchInfo? failure = null;
#if RPF_RUST_VIEWPORT
        var viewport = _viewport;
        _viewport = null;
        if (viewport is not null)
        {
            _ = ViewportServices.CompareExchangeProvider(null, viewport);

            CaptureCleanup(() => tasks.Add(viewport.DisposeAsync().AsTask()), ref failure);
        }
#endif
#if RPF_RUST_MEDIA
        var media = _media;
        _media = null;
        if (media is not null)
        {
            _ = MediaServices.CompareExchangeProvider(null, media);

            CaptureCleanup(
                () => tasks.Add(Task.Run(async () => await media.DisposeAsync().ConfigureAwait(false))),
                ref failure);
        }
#endif
        _shutdown = CompleteProviderShutdown(tasks, failure);
    }

    /// <summary>Observes all started provider cleanup tasks and retains the first owner-side or asynchronous cleanup failure.</summary>
    /// <param name="tasks">The actual provider retirements.</param>
    /// <param name="failure">The first owner-side cleanup error, if any.</param>
    /// <returns>Completion of every admitted provider cleanup.</returns>
    private static async Task CompleteProviderShutdown(List<Task> tasks, ExceptionDispatchInfo? failure)
    {
        try
        {
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Bounds asynchronous shutdown after owner callbacks have been retired.</summary>
    /// <returns>Completion of provider shutdown, or a timeout failure.</returns>
    private static Task WaitForProviderShutdownAsync() => _shutdown.WaitAsync(TimeSpan.FromSeconds(ShutdownSeconds));

    /// <summary>Attempts a mandatory cleanup even after an earlier callback or application failure.</summary>
    /// <param name="operation">The real cleanup operation.</param>
    /// <param name="failure">The first exception retained for the caller.</param>
    private static void CaptureCleanup(Action operation, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            operation();
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Attempts asynchronous cleanup while retaining an earlier failure.</summary>
    /// <param name="operation">The asynchronous cleanup operation.</param>
    /// <param name="failure">The first failure already retained for the caller.</param>
    /// <returns>The first retained failure after the operation completes.</returns>
    private static async Task<ExceptionDispatchInfo?> CaptureCleanupAsync(Func<Task> operation, ExceptionDispatchInfo? failure)
    {
        try
        {
            await operation().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        return failure;
    }
}
