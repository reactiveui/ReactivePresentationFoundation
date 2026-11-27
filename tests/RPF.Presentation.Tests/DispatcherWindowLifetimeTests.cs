// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real Window host ownership without any published application.</summary>
[NotInParallel]
public sealed class DispatcherWindowLifetimeTests
{
    /// <summary>The finite isolated owner-thread completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The independent host and Closed notification count in the failure fixture.</summary>
    private const int ExpectedFailureHostCount = 2;

    /// <summary>An unload first queued inside Started must retire during Finished before queued work is canceled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseInsideShutdownStartedUnloadsBeforeDispatcherClosesAdmission()
    {
        var result = await OnUiThread(static () =>
        {
            var factory = new HostFactory();
            PresentationRuntime.HostFactory = factory;
            var child = new Button();
            var window = new Window { Content = child };
            var dispatcher = window.Dispatcher;
            var deferredDuringStarted = false;
            var unloadedDuringFinished = false;
            var events = new EventCounts();
            dispatcher.ShutdownStarted += (_, _) =>
            {
                window.Close();
                deferredDuringStarted = !dispatcher.HasShutdownStarted && window.IsLoaded && child.IsLoaded;
            };
            window.Unloaded += (_, _) =>
            {
                events.OnUnloaded(window, new(FrameworkElement.UnloadedEvent));
                unloadedDuringFinished = dispatcher.HasShutdownStarted && !dispatcher.HasShutdownFinished;
            };
            child.Unloaded += events.OnChildUnloaded;
            window.Show();
            dispatcher.InvokeShutdown();
            return (deferredDuringStarted, unloadedDuringFinished, events.Unloaded, events.ChildUnloaded,
                factory.Disposed, Retired: !window.IsLoaded && !child.IsLoaded && dispatcher.HasShutdownFinished);
        });
        await Assert.That(result.deferredDuringStarted).IsTrue();
        await Assert.That(result.unloadedDuringFinished).IsTrue();
        await Assert.That(result.Unloaded).IsEqualTo(1);
        await Assert.That(result.ChildUnloaded).IsEqualTo(1);
        await Assert.That(result.Disposed).IsEqualTo(1);
        await Assert.That(result.Retired).IsTrue();
    }

    /// <summary>Dispatcher shutdown destroys a shown window without raising Closing or Closed and unloads the real shown tree without queueing new work.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DispatcherShutdownClosesAHostShownWithoutAnApplication()
    {
        var result = await OnUiThread(static () =>
        {
            var factory = new HostFactory();
            PresentationRuntime.HostFactory = factory;
            var child = new Button();
            var window = new Window { Content = child };
            var events = new EventCounts();
            window.Closing += (_, args) =>
            {
                events.OnClosing();
                args.Cancel = true;
            };
            window.Closed += events.OnClosed;
            window.Unloaded += events.OnUnloaded;
            child.Unloaded += events.OnChildUnloaded;
            window.Show();
            var originallyLoaded = window.IsLoaded && child.IsLoaded;
            var failure = CaptureFailure(window.Dispatcher.InvokeShutdown);
            return (Clean: failure is null, originallyLoaded, factory.Created, factory.Shown, factory.Disposed,
                events.Closing, events.Closed, events.Unloaded, events.ChildUnloaded,
                Retired: !window.IsVisible && window.NativeHost is null && !window.IsLoaded && !child.IsLoaded,
                Finished: window.Dispatcher.HasShutdownFinished);
        });
        await Assert.That(result.Clean).IsTrue();
        await Assert.That(result.originallyLoaded).IsTrue();
        await Assert.That(result.Created).IsEqualTo(1);
        await Assert.That(result.Shown).IsEqualTo(1);
        await Assert.That(result.Disposed).IsEqualTo(1);
        await Assert.That(result.Closing).IsEqualTo(0);
        await Assert.That(result.Closed).IsEqualTo(0);
        await Assert.That(result.Unloaded).IsEqualTo(1);
        await Assert.That(result.ChildUnloaded).IsEqualTo(1);
        await Assert.That(result.Retired).IsTrue();
        await Assert.That(result.Finished).IsTrue();
    }

    /// <summary>Shutdown within actual Loaded cannot leave a stale later child Loaded notification after retirement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownInsideLoadedStopsTheStaleRemainingLoadedRoute()
    {
        var result = await OnUiThread(static () =>
        {
            var factory = new HostFactory();
            PresentationRuntime.HostFactory = factory;
            var child = new Button();
            var window = new Window { Content = child };
            var events = new EventCounts();
            window.Loaded += (_, _) => window.Dispatcher.InvokeShutdown();
            child.Loaded += events.OnChildLoaded;
            window.Unloaded += events.OnUnloaded;
            child.Unloaded += events.OnChildUnloaded;
            window.Closed += events.OnClosed;
            var failure = CaptureFailure(window.Show);
            return (Clean: failure is null, factory.Disposed, events.ChildLoaded, events.Unloaded, events.ChildUnloaded, events.Closed,
                Retired: window.NativeHost is null && !window.IsVisible && !window.IsLoaded && !child.IsLoaded,
                Finished: window.Dispatcher.HasShutdownFinished);
        });
        await Assert.That(result.Clean).IsTrue();
        await Assert.That(result.Disposed).IsEqualTo(1);
        await Assert.That(result.ChildLoaded).IsEqualTo(0);
        await Assert.That(result.Unloaded).IsEqualTo(1);
        await Assert.That(result.ChildUnloaded).IsEqualTo(1);
        await Assert.That(result.Closed).IsEqualTo(0);
        await Assert.That(result.Retired).IsTrue();
        await Assert.That(result.Finished).IsTrue();
    }

    /// <summary>Rejects Show before creating any host after owner dispatcher retirement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowAfterDispatcherShutdownDoesNotCreateAHost()
    {
        var result = await OnUiThread(static () =>
        {
            var factory = new HostFactory();
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            window.Dispatcher.InvokeShutdown();
            var failure = CaptureFailure(window.Show);
            return (Rejected: failure is InvalidOperationException, factory.Created, factory.Shown, factory.Disposed,
                NoHost: window.NativeHost is null && !window.IsVisible);
        });
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.Created).IsEqualTo(0);
        await Assert.That(result.Shown).IsEqualTo(0);
        await Assert.That(result.Disposed).IsEqualTo(0);
        await Assert.That(result.NoHost).IsTrue();
    }

    /// <summary>Rechecks dispatcher admission after genuine layout callbacks and releases the already acquired host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DispatcherShutdownDuringLayoutReleasesHostBeforeShow()
    {
        var result = await OnUiThread(static () =>
        {
            var factory = new HostFactory();
            PresentationRuntime.HostFactory = factory;
            var window = new ShutdownLayoutWindow();
            var failure = CaptureFailure(window.Show);
            return (Rejected: failure is InvalidOperationException, factory.Created, factory.Shown, factory.Disposed,
                Finished: window.Dispatcher.HasShutdownFinished, NoHost: window.NativeHost is null);
        });
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.Created).IsEqualTo(1);
        await Assert.That(result.Shown).IsEqualTo(0);
        await Assert.That(result.Disposed).IsEqualTo(1);
        await Assert.That(result.Finished).IsTrue();
        await Assert.That(result.NoHost).IsTrue();
    }

    /// <summary>Matches WPF's successful Show return when measurement closes the already acquired window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseDuringLayoutReturnsNormallyAndReleasesHostBeforeShow()
    {
        var result = await OnUiThread(static () =>
        {
            var factory = new HostFactory();
            PresentationRuntime.HostFactory = factory;
            var window = new ClosingLayoutWindow();
            var failure = CaptureFailure(window.Show);
            return (Completed: failure is null, factory.Created, factory.Shown, factory.Disposed,
                Retired: window.NativeHost is null && !window.IsVisible);
        });
        await Assert.That(result.Completed).IsTrue();
        await Assert.That(result.Created).IsEqualTo(1);
        await Assert.That(result.Shown).IsEqualTo(0);
        await Assert.That(result.Disposed).IsEqualTo(1);
        await Assert.That(result.Retired).IsTrue();
    }

    /// <summary>Disposes a returned host when real factory callbacks retire the dispatcher or close the window before attachment.</summary>
    /// <param name="shutdown">Whether the factory callback retires the dispatcher instead of closing the window.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ReentrantFactoryRetirementDisposesTheUnattachedHost(bool shutdown)
    {
        var result = await OnUiThread(() =>
        {
            var factory = new HostFactory
            {
                DuringCreate = window =>
                {
                    if (shutdown)
                    {
                        window.Dispatcher.InvokeShutdown();
                    }
                    else
                    {
                        window.Close();
                    }
                },
            };
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            var events = new EventCounts();
            window.Closed += events.OnClosed;
            var failure = CaptureFailure(window.Show);
            return (Rejected: failure is InvalidOperationException, factory.Created, factory.Shown, factory.Disposed,
                events.Closed, Cleared: window.NativeHost is null && !window.IsVisible);
        });
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.Created).IsEqualTo(1);
        await Assert.That(result.Shown).IsEqualTo(0);
        await Assert.That(result.Disposed).IsEqualTo(1);
        await Assert.That(result.Closed).IsEqualTo(1);
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>Reentrant Show during actual factory acquisition cannot create a second native host owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantFactoryShowAcquiresOnlyOneHost()
    {
        var result = await OnUiThread(static () =>
        {
            var factory = new HostFactory { DuringCreate = static window => window.Show() };
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            window.Show();
            var shownOnce = factory.Created == 1 && factory.Shown == 1;
            window.Dispatcher.InvokeShutdown();
            return (shownOnce, factory.Disposed, Cleared: window.NativeHost is null && !window.IsVisible);
        });
        await Assert.That(result.shownOnce).IsTrue();
        await Assert.That(result.Disposed).IsEqualTo(1);
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>A real host property callback may close the window before Show without invoking a disposed host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostTopmostCallbackCanCloseBeforeHostShow()
    {
        var result = await OnUiThread(static () =>
        {
            var factory = new HostFactory();
            factory.DuringCreate = window => factory.DuringTopmost = window.Close;
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            var events = new EventCounts();
            window.Closed += events.OnClosed;
            var failure = CaptureFailure(window.Show);
            window.Dispatcher.InvokeShutdown();
            return (Clean: failure is null, factory.Created, factory.Shown, factory.Disposed, events.Closed,
                Cleared: window.NativeHost is null && !window.IsVisible);
        });
        await Assert.That(result.Clean).IsTrue();
        await Assert.That(result.Created).IsEqualTo(1);
        await Assert.That(result.Shown).IsEqualTo(0);
        await Assert.That(result.Disposed).IsEqualTo(1);
        await Assert.That(result.Closed).IsEqualTo(1);
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>Earlier shutdown, unload, and host failures cannot skip other hosts or subtree state retirement, and dispatcher shutdown raises neither Closing nor Closed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownCallbackFailuresPreserveTheFirstErrorAndReleaseAllHosts()
    {
        var result = await OnUiThread(static () =>
        {
            var first = new InvalidOperationException("earlier dispatcher shutdown callback");
            var later = new InvalidOperationException("later window cleanup callback");
            var dispatcher = Dispatcher.CurrentDispatcher;
            dispatcher.ShutdownStarted += (_, _) => throw first;
            var factory = new HostFactory { DisposeFailure = later };
            PresentationRuntime.HostFactory = factory;
            var child = new Button();
            var firstWindow = new Window { Content = child };
            var secondWindow = new Window();
            var events = new EventCounts();
            firstWindow.Closing += (_, _) => throw later;
            firstWindow.Unloaded += (_, _) =>
            {
                events.OnUnloaded(firstWindow, new(FrameworkElement.UnloadedEvent));
                throw later;
            };
            child.Unloaded += events.OnChildUnloaded;
            firstWindow.Closed += (_, _) =>
            {
                events.OnClosed(firstWindow, EventArgs.Empty);
                throw later;
            };
            secondWindow.Closed += events.OnClosed;
            firstWindow.Show();
            secondWindow.Show();
            var failure = CaptureFailure(dispatcher.InvokeShutdown);
            return (First: ReferenceEquals(failure, first), factory.Disposed, events.Closed, events.Unloaded, events.ChildUnloaded,
                Retired: firstWindow.NativeHost is null && secondWindow.NativeHost is null && !firstWindow.IsVisible && !secondWindow.IsVisible &&
                    !firstWindow.IsLoaded && !secondWindow.IsLoaded && !child.IsLoaded,
                Finished: dispatcher.HasShutdownFinished);
        });
        await Assert.That(result.First).IsTrue();
        await Assert.That(result.Disposed).IsEqualTo(ExpectedFailureHostCount);
        await Assert.That(result.Closed).IsEqualTo(0);
        await Assert.That(result.Unloaded).IsEqualTo(1);
        await Assert.That(result.ChildUnloaded).IsEqualTo(1);
        await Assert.That(result.Retired).IsTrue();
        await Assert.That(result.Finished).IsTrue();
    }

    /// <summary>Repeated close, shutdown and show requests from the shutdown unload callback cannot reopen or redispose the host, and neither Closing nor Closed is raised.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantShutdownCallbacksCloseOnlyOnce()
    {
        var result = await OnUiThread(static () =>
        {
            var factory = new HostFactory();
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            var events = new EventCounts();
            window.Closing += (_, _) => events.OnClosing();
            window.Closed += events.OnClosed;
            window.Unloaded += (_, _) =>
            {
                events.OnUnloaded(window, new(FrameworkElement.UnloadedEvent));
                window.Close();
                window.Dispatcher.InvokeShutdown();
                events.ShowRejection = CaptureFailure(window.Show);
            };
            window.Show();
            var failure = CaptureFailure(window.Dispatcher.InvokeShutdown);
            return (Clean: failure is null, RejectedShow: events.ShowRejection is InvalidOperationException,
                events.Closing, events.Closed, events.Unloaded, factory.Created, factory.Disposed);
        });
        await Assert.That(result.Clean).IsTrue();
        await Assert.That(result.RejectedShow).IsTrue();
        await Assert.That(result.Closing).IsEqualTo(0);
        await Assert.That(result.Closed).IsEqualTo(0);
        await Assert.That(result.Unloaded).IsEqualTo(1);
        await Assert.That(result.Created).IsEqualTo(1);
        await Assert.That(result.Disposed).IsEqualTo(1);
    }

    /// <summary>Failed Show retains its original error and removes the temporary dispatcher ownership subscription.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedShowPreservesItsErrorAndDoesNotCloseTwiceAtDispatcherShutdown()
    {
        var result = await OnUiThread(static () =>
        {
            var showFailure = new InvalidOperationException("original host show error");
            var cleanupFailure = new InvalidOperationException("later host cleanup error");
            var factory = new HostFactory { ShowFailure = showFailure, DisposeFailure = cleanupFailure };
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            var events = new EventCounts();
            window.Closed += events.OnClosed;
            var failure = CaptureFailure(window.Show);
            var shutdownFailure = CaptureFailure(window.Dispatcher.InvokeShutdown);
            return (First: ReferenceEquals(failure, showFailure), ShutdownClean: shutdownFailure is null,
                events.Closed, factory.Disposed, Cleared: window.NativeHost is null && !window.IsVisible);
        });
        await Assert.That(result.First).IsTrue();
        await Assert.That(result.ShutdownClean).IsTrue();
        await Assert.That(result.Closed).IsEqualTo(1);
        await Assert.That(result.Disposed).IsEqualTo(1);
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>A field initializer can own a shown Window before any Application base constructor publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DispatcherRetiresAHostCreatedByAPreBaseApplicationFieldInitializer()
    {
        var result = await OnUiThread(static () =>
        {
            var factory = new HostFactory();
            PresentationRuntime.HostFactory = factory;
            var failure = CaptureFailure(static () => _ = new ThrowingFieldInitializerApplication());
            var showedBeforeFailure = factory.Created == 1 && factory.Shown == 1 && factory.Disposed == 0;
            var shutdownFailure = CaptureFailure(Dispatcher.CurrentDispatcher.InvokeShutdown);
            return (ConstructorFailure: failure is InvalidOperationException { Message: "pre-base application field initializer failure" },
                showedBeforeFailure, CleanShutdown: shutdownFailure is null, factory.Disposed);
        });
        await Assert.That(result.ConstructorFailure).IsTrue();
        await Assert.That(result.showedBeforeFailure).IsTrue();
        await Assert.That(result.CleanShutdown).IsTrue();
        await Assert.That(result.Disposed).IsEqualTo(1);
    }

    /// <summary>Closing removes the strong dispatcher registration while the dispatcher itself remains alive.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosedWindowIsCollectibleWhileItsDispatcherRemainsLive()
    {
        var result = await OnUiThread(static () =>
        {
            var factory = new HostFactory();
            PresentationRuntime.HostFactory = factory;
            var target = MakeClosedWindow();
            Collect();
            return (Collected: !target.IsAlive, factory.Disposed, Live: !Dispatcher.CurrentDispatcher.HasShutdownStarted);
        });
        await Assert.That(result.Collected).IsTrue();
        await Assert.That(result.Disposed).IsEqualTo(1);
        await Assert.That(result.Live).IsTrue();
    }

    /// <summary>Creates and closes a genuine window without preserving it on the caller's stack.</summary>
    /// <returns>The weak reference to the closed target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference MakeClosedWindow()
    {
        var window = new Window();
        window.Show();
        window.Close();
        window.Dispatcher.Pump();
        return new(window);
    }

    /// <summary>Checks real event subscription retention rather than a predicted storage flag.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "This isolated dispatcher subscription lifetime regression requires forced collection to detect a closed window remaining strongly rooted.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Captures the original public lifecycle failure.</summary>
    /// <param name="operation">The public lifecycle operation.</param>
    /// <returns>The actual failure, if any.</returns>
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

    /// <summary>Runs without any activated application on an isolated finite dispatcher thread.</summary>
    /// <typeparam name="T">The value-only observed result.</typeparam>
    /// <param name="operation">The owner-thread lifecycle scenario.</param>
    /// <returns>The scenario result after cleanup completes.</returns>
    private static async Task<T> OnUiThread<T>(Func<T> operation)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var currentField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The established application publication seam is missing.");
        var previousApplication = currentField.GetValue(null);
        currentField.SetValue(null, null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            T result = default!;
            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            try
            {
                result = operation();
            }
            catch (Exception exception)
            {
                failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            try
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
            catch (Exception exception)
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            if (failure is null)
            {
                completion.SetResult(result);
            }
            else
            {
                completion.SetException(failure.SourceException);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            currentField.SetValue(null, previousApplication);
        }
    }

    /// <summary>Records actual public lifecycle notifications.</summary>
    private sealed class EventCounts
    {
        /// <summary>Gets the actual Closing event count.</summary>
        internal int Closing { get; private set; }

        /// <summary>Gets the actual Closed event count.</summary>
        internal int Closed { get; private set; }

        /// <summary>Gets the root Unloaded count.</summary>
        internal int Unloaded { get; private set; }

        /// <summary>Gets the real child Loaded count.</summary>
        internal int ChildLoaded { get; private set; }

        /// <summary>Gets the real child Unloaded count.</summary>
        internal int ChildUnloaded { get; private set; }

        /// <summary>Gets or sets the actual reentrant Show rejection.</summary>
        internal Exception? ShowRejection { get; set; }

        /// <summary>Counts a real Closing callback.</summary>
        internal void OnClosing() => Closing++;

        /// <summary>Counts a real Closed callback.</summary>
        /// <param name="sender">The actual window.</param>
        /// <param name="args">The event arguments.</param>
        internal void OnClosed(object? sender, EventArgs args) => Closed++;

        /// <summary>Counts a real root Unloaded callback.</summary>
        /// <param name="sender">The root.</param>
        /// <param name="args">The routed arguments.</param>
        internal void OnUnloaded(object? sender, RoutedEventArgs args) => Unloaded++;

        /// <summary>Counts a real child Loaded callback.</summary>
        /// <param name="sender">The actual child.</param>
        /// <param name="args">The routed arguments.</param>
        internal void OnChildLoaded(object? sender, RoutedEventArgs args) => ChildLoaded++;

        /// <summary>Counts a real child Unloaded callback.</summary>
        /// <param name="sender">The actual child.</param>
        /// <param name="args">The routed arguments.</param>
        internal void OnChildUnloaded(object? sender, RoutedEventArgs args) => ChildUnloaded++;
    }

    /// <summary>Closes the window during its actual measurement callback.</summary>
    private sealed class ClosingLayoutWindow : Window
    {
        /// <inheritdoc/>
        protected override Size MeasureLayoutCore(Size availableSize)
        {
            Close();
            return base.MeasureLayoutCore(availableSize);
        }
    }

    /// <summary>Retires the real owner dispatcher during Window's actual measurement callback.</summary>
    private sealed class ShutdownLayoutWindow : Window
    {
        /// <inheritdoc/>
        protected override Size MeasureLayoutCore(Size availableSize)
        {
            Dispatcher.InvokeShutdown();
            return base.MeasureLayoutCore(availableSize);
        }
    }

    /// <summary>Creates a real shown Window before the Application base constructor executes.</summary>
    private sealed class ThrowingFieldInitializerApplication : Application
    {
        /// <summary>Runs the deliberately failing pre-base field initializer.</summary>
        private readonly Window _window = ShowAndFail();

        /// <summary>Initializes a new instance of the <see cref="ThrowingFieldInitializerApplication"/> class.</summary>
        public ThrowingFieldInitializerApplication() => GC.KeepAlive(_window);

        /// <summary>Shows a window and fails before this Application's base constructor can publish it.</summary>
        /// <returns>No value because the genuine field initializer throws after owning a host.</returns>
        private static Window ShowAndFail()
        {
            var window = new Window();
            window.Show();
            throw new InvalidOperationException("pre-base application field initializer failure");
        }
    }

    /// <summary>Creates actual IWindowHost owners and observes their resource lifetime.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the real factory call count.</summary>
        internal int Created { get; private set; }

        /// <summary>Gets the actual successful host show count.</summary>
        internal int Shown { get; private set; }

        /// <summary>Gets the actual owned resource disposal count.</summary>
        internal int Disposed { get; private set; }

        /// <summary>Gets or sets a callback during genuine host creation.</summary>
        internal Action<Window>? DuringCreate { get; set; }

        /// <summary>Gets or sets a real host Topmost setter callback.</summary>
        internal Action? DuringTopmost { get; set; }

        /// <summary>Gets or sets the actual host Show error.</summary>
        internal Exception? ShowFailure { get; set; }

        /// <summary>Gets or sets a real failure after owned host disposal.</summary>
        internal Exception? DisposeFailure { get; set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            Created++;
            var host = new Host(this);

            // Only the first creation invokes the callback, keeping the old-source reentrant fixture finite.
            if (Created == 1)
            {
                DuringCreate?.Invoke(window);
            }

            return host;
        }

        /// <summary>Records actual successful host show.</summary>
        internal void RecordShow() => Shown++;

        /// <summary>Records real host owner retirement.</summary>
        internal void RecordDisposal() => Disposed++;
    }

    /// <summary>Owns a genuine observable host lifetime through the published desktop backend seam.</summary>
    /// <param name="factory">The actual resource owner observer.</param>
    private sealed class Host(HostFactory factory) : IWindowHost
    {
        /// <summary>Tracks resource retirement independently of Window's flags.</summary>
        private bool _disposed;

        /// <summary>Gets whether the host is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets the actual host topmost value.</summary>
        public bool Topmost
        {
            get;
            set
            {
                field = value;
                factory.DuringTopmost?.Invoke();
            }
        }

        /// <inheritdoc/>
        public void Show()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (factory.ShowFailure is { } failure)
            {
                throw failure;
            }

            IsOpen = true;
            factory.RecordShow();
        }

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate() => ObjectDisposedException.ThrowIf(_disposed, this);

        /// <inheritdoc/>
        [SuppressMessage(
            "Reliability",
            "SST1485",
            Justification = "This lifetime fixture intentionally throws after actual owned host retirement to verify first-error preservation and independent dispatcher cleanup.")]
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            IsOpen = false;
            factory.RecordDisposal();
            if (factory.DisposeFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }
    }
}
