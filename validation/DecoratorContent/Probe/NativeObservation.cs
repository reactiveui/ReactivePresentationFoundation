// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using RPF.Platform;
using RPF.Wpf.Skia;

namespace RPF.Validation.DecoratorContent;

/// <summary>Observes one real owner-thread native lifetime in the instrumented consumer.</summary>
internal static class NativeObservation
{
    /// <summary>The owner deadline before the supervisor's hard process deadline.</summary>
    private const int DeadlineSeconds = 14;

    /// <summary>The real dispatcher polling interval.</summary>
    private const int TickMilliseconds = 50;

    /// <summary>The bounded wait after the shutdown-finished event begins.</summary>
    private const int CompletionDeadlineSeconds = 5;

    /// <summary>Stores the actual dispatcher timer until all observer roots retire.</summary>
    private static DispatcherTimer? _timer;

    /// <summary>Stores the real owner dispatcher until its shutdown-finished notification.</summary>
    private static Dispatcher? _dispatcher;

    /// <summary>Stores the real startup window until finalization.</summary>
    private static Window? _window;

    /// <summary>Stores the first original observation or cleanup failure.</summary>
    private static ExceptionDispatchInfo? _failure;

    /// <summary>Measures actual owner-observed elapsed time.</summary>
    private static Stopwatch? _elapsed;

    /// <summary>Stores the fresh output directory.</summary>
    private static string? _directory;

    /// <summary>Stores actual visibility immediately before capture.</summary>
    private static bool? _visible;

    /// <summary>Stores actual loading immediately before capture.</summary>
    private static bool? _loaded;

    /// <summary>Stores scalar actual actor observations until final shutdown.</summary>
    private static object[]? _actors;

    /// <summary>Stores the real raster observations until final shutdown.</summary>
    private static object? _image;

    /// <summary>Stores the actual installation thread.</summary>
    private static int _owner;

    /// <summary>Stores the actual tick thread.</summary>
    private static int _tick;

    /// <summary>Stores the actual close callback thread.</summary>
    private static int _closeThread;

    /// <summary>Counts actual native close deliveries.</summary>
    private static int _closed;

    /// <summary>Stores actual shutdown-finished delivery thread identity.</summary>
    private static int _finishedThread;

    /// <summary>Installs the real timer on the actual application dispatcher.</summary>
    /// <param name="directory">The fresh output directory.</param>
    internal static void Start(string directory)
    {
        _directory = directory;
        _owner = Environment.CurrentManagedThreadId;
        _elapsed = Stopwatch.StartNew();
        var dispatcher = Dispatcher.CurrentDispatcher;
        dispatcher.VerifyAccess();
        _dispatcher = dispatcher;
        dispatcher.ShutdownFinished += ShutdownFinished;
        _timer = new(DispatcherPriority.Normal, dispatcher) { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        _timer.Tick += Observe;
        _timer.Start();
    }

    /// <summary>Runs independent cleanup and retains the first original dispatch information.</summary>
    /// <param name="operation">The actual cleanup operation.</param>
    private static void Cleanup(Action operation)
    {
        try
        {
            operation();
        }
        catch (Exception error)
        {
            _failure ??= ExceptionDispatchInfo.Capture(error);
        }
    }

    /// <summary>Observes the real visible loaded window once, then retires every observer root.</summary>
    /// <param name="sender">The actual owner timer.</param>
    /// <param name="args">The owner timer delivery.</param>
    private static void Observe(object? sender, EventArgs args)
    {
        var elapsed = _elapsed;
        if (elapsed is null)
        {
            return;
        }

        var window = Application.Current?.MainWindow;
        if (window is not { IsVisible: true, IsLoaded: true } && elapsed.Elapsed < TimeSpan.FromSeconds(DeadlineSeconds))
        {
            return;
        }

        _tick = Environment.CurrentManagedThreadId;
        _window = window;
        _visible = window?.IsVisible;
        _loaded = window?.IsLoaded;
        try
        {
            _image = CaptureWindow(window, elapsed, out _actors);
        }
        catch (Exception error)
        {
            _failure ??= ExceptionDispatchInfo.Capture(error);
        }
        finally
        {
            RequestShutdown();
        }
    }

    /// <summary>Verifies and captures the actual ready window without changing observation phase order.</summary>
    /// <param name="window">The actual startup window.</param>
    /// <param name="elapsed">The actual readiness clock.</param>
    /// <param name="actors">The actual actor identities, retained even if later capture fails.</param>
    /// <returns>The actual capture and host observations.</returns>
    private static object CaptureWindow(Window? window, Stopwatch elapsed, out object[]? actors)
    {
        Check(_tick == _owner && Dispatcher.CurrentDispatcher.CheckAccess(), "The real tick left its owner thread.");
        if (elapsed.Elapsed >= TimeSpan.FromSeconds(DeadlineSeconds))
        {
            throw new TimeoutException("Native startup exceeded the cooperative readiness deadline.");
        }

        if (window is not global::DecoratorContent.MainWindow { IsVisible: true, IsLoaded: true })
        {
            throw new InvalidOperationException("The actual visible startup window is not the generated sample.");
        }

        if (window.NativeHost is not PlatformWpfWindow host)
        {
            throw new InvalidOperationException("The real window does not own a platform native host.");
        }

        Check(((global::DecoratorContent.MainWindow)window).VerifyContent(), "The actual native scene failed content verification.");
        actors = DescribeActors();
        window.Closed += Closed;
        window.UpdateLayout();
        return new
        {
            raster = RasterCapture.Capture(window, Path.Combine(_directory!, "native.png")),
            nativeHostType = host.GetType().AssemblyQualifiedName,
            windowType = window.GetType().AssemblyQualifiedName,
        };
    }

    /// <summary>Stops observation before actual close and independently requests application shutdown.</summary>
    private static void RequestShutdown()
    {
        if (_timer is { } timer)
        {
            timer.Tick -= Observe;
            Cleanup(timer.Stop);
        }

        _elapsed = null;
        Cleanup(static () => _window?.Close());
        Cleanup(static () => Application.Current?.Shutdown());
    }

    /// <summary>Checks close and unload state during the dispatcher's shutdown-finished notification.</summary>
    /// <param name="sender">The actual owner dispatcher.</param>
    /// <param name="args">The actual shutdown-finished delivery.</param>
    private static void ShutdownFinished(object? sender, EventArgs args)
    {
        _finishedThread = Environment.CurrentManagedThreadId;
        try
        {
            Cleanup(ValidateFinished);
            Cleanup(StartCompletionObservation);
            Cleanup(WriteOutcome);
            if (_failure is not null)
            {
                Cleanup(WriteFailure);
            }
        }
        finally
        {
            if (_dispatcher is { } dispatcher)
            {
                dispatcher.ShutdownFinished -= ShutdownFinished;
            }

            if (_timer is { } timer)
            {
                timer.Tick -= Observe;
                Cleanup(timer.Stop);
            }

            if (_window is { } window)
            {
                window.Closed -= Closed;
            }

            _timer = null;
            _window = null;
            _dispatcher = null;
            _elapsed = null;
            _directory = null;
            _actors = null;
            _image = null;
            _failure = null;
        }
    }

    /// <summary>Requires actual close, unloading and the WPF shutdown-event state on the owner thread.</summary>
    private static void ValidateFinished()
    {
        Check(_visible == true && _loaded == true && _image is not null, "The native observer did not capture one ready window.");
        Check(_closed == 1 && _closeThread == _owner && _finishedThread == _owner, "The real native close did not complete once on the owner.");
        Check(_window is { IsVisible: false, IsLoaded: false }, "The actual native window remained visible or loaded after shutdown.");
        Check(_dispatcher is { HasShutdownStarted: true, HasShutdownFinished: false }, "The dispatcher state during ShutdownFinished was unexpected.");
    }

    /// <summary>Starts a bounded independent observer that can see the flag after this event returns.</summary>
    private static void StartCompletionObservation()
    {
        var dispatcher = _dispatcher ?? throw new InvalidOperationException("Missing owner dispatcher.");
        var directory = _directory ?? throw new InvalidOperationException("Missing observation directory.");
        var thread = new Thread(() => ObserveCompletion(dispatcher, directory)) { IsBackground = false, Name = "Decorator shutdown completion" };
        thread.Start();
    }

    /// <summary>Records the free-threaded dispatcher flag after the event returns or a finite timeout.</summary>
    /// <param name="dispatcher">The real owner dispatcher.</param>
    /// <param name="directory">The fresh output directory.</param>
    private static void ObserveCompletion(Dispatcher dispatcher, string directory)
    {
        var observed = SpinWait.SpinUntil(() => dispatcher.HasShutdownFinished, TimeSpan.FromSeconds(CompletionDeadlineSeconds));
        using var output = new FileStream(Path.Combine(directory, "native-completion.json"), FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(output, new { observed, shutdownFinished = dispatcher.HasShutdownFinished });
    }

    /// <summary>Preserves a failed observer's original details without throwing from shutdown notification.</summary>
    private static void WriteFailure()
    {
        using var output = new StreamWriter(Console.OpenStandardError());
        output.WriteLine(_failure?.SourceException);
    }

    /// <summary>Records actual close event delivery.</summary>
    /// <param name="sender">The actual native window.</param>
    /// <param name="args">The actual close delivery.</param>
    private static void Closed(object? sender, EventArgs args)
    {
        _closed++;
        _closeThread = Environment.CurrentManagedThreadId;
    }

    /// <summary>Captures actual shared-context actor paths, hashes and identities.</summary>
    /// <returns>The actual observer and application actor observations.</returns>
    private static object[] DescribeActors()
    {
        Type[] types =
        [
            typeof(NativeCapture), typeof(global::DecoratorContent.MainWindow), typeof(Application), typeof(Window),
            typeof(Dispatcher), typeof(PlatformWpfWindow), typeof(SkiaVisualRenderer),
        ];
        var context = AssemblyLoadContext.GetLoadContext(typeof(NativeCapture).Assembly);
        var result = new object[types.Length];
        for (var index = 0; index < types.Length; index++)
        {
            var assembly = types[index].Assembly;
            var actualContext = AssemblyLoadContext.GetLoadContext(assembly);
            Check(ReferenceEquals(actualContext, context) && !ReferenceEquals(context, AssemblyLoadContext.Default), "A real native actor belongs to a different context.");
            using var input = File.OpenRead(assembly.Location);
            result[index] = new
            {
                type = types[index].FullName,
                assembly.Location,
                assembly.FullName,
                context = actualContext?.Name,
                contextIdentity = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(actualContext!),
                sha256 = Convert.ToHexStringLower(SHA256.HashData(input)),
            };
        }

        return result;
    }

    /// <summary>Requires a concrete actual observation.</summary>
    /// <param name="condition">The actual condition.</param>
    /// <param name="message">The concrete failure.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Writes a fresh native receipt without inventing successful shutdown or Microsoft pixels.</summary>
    private static void WriteOutcome()
    {
        using var output = new FileStream(Path.Combine(_directory!, "native.json"), FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(output, new
        {
            instrumentedConsumer = true,
            visible = _visible,
            loaded = _loaded,
            owner = _owner,
            tick = _tick,
            closeThread = _closeThread,
            finishedThread = _finishedThread,
            closed = _closed,
            visibleAfterClose = _window?.IsVisible,
            loadedAfterClose = _window?.IsLoaded,
            shutdownStarted = Dispatcher.CurrentDispatcher.HasShutdownStarted,
            shutdownFinished = Dispatcher.CurrentDispatcher.HasShutdownFinished,
            actors = _actors,
            image = _image,
            failureType = _failure?.SourceException.GetType().FullName,
        });
    }
}
