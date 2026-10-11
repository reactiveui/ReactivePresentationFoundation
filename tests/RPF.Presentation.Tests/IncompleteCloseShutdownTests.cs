// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies accepted-close failure recovery and reentrant ownership through real window lifetimes.</summary>
[NotInParallel]
public sealed class IncompleteCloseShutdownTests
{
    /// <summary>The finite isolated UI-thread completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The owner and child host count.</summary>
    private const int ExpectedHosts = 2;

    /// <summary>Preserves a child callback error while completing parent cleanup before later mandatory shutdown.</summary>
    /// <returns>The asynchronous behavioral assertions.</returns>
    [Test]
    public async Task AcceptedNormalCloseChildFailureCannotEscapeLaterApplicationShutdown()
    {
        var result = await OnUiThread(static () =>
        {
            var callbackFailure = new InvalidOperationException("accepted close child callback failure");
            var app = ActivateExplicitApplication();
            var factory = new TestHostFactory();
            PresentationRuntime.HostFactory = factory;
            var owner = new Window();
            var child = new Window();
            owner.Show();
            child.Owner = owner;
            child.Show();
            var events = new EventCounts();
            owner.Closed += events.OnOwnerClosed;
            child.Closed += (_, _) =>
            {
                events.OnChildClosed(child, EventArgs.Empty);
                throw callbackFailure;
            };
            var first = CaptureFailure(owner.Close);
            var shutdownFailure = CaptureFailure(app.Shutdown);
            var repeatedCloseFailure = CaptureFailure(owner.Close);
            owner.Owner = null;
            child.Owner = null;
            return (First: ReferenceEquals(first, callbackFailure), ShutdownSucceeded: shutdownFailure is null,
                RepeatSucceeded: repeatedCloseFailure is null, Windows: app.Windows.Count, Released: factory.DisposedHosts,
                events.OwnerClosed, events.ChildClosed, Owned: owner.OwnedWindows.Count,
                Cleared: child.Owner is null && owner.Owner is null && owner.NativeHost is null && child.NativeHost is null,
                Hidden: !owner.IsVisible && !child.IsVisible);
        });
        await Assert.That(result.First).IsTrue();
        await Assert.That(result.ShutdownSucceeded).IsTrue();
        await Assert.That(result.RepeatSucceeded).IsTrue();
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Released).IsEqualTo(ExpectedHosts);
        await Assert.That(result.OwnerClosed).IsEqualTo(1);
        await Assert.That(result.ChildClosed).IsEqualTo(1);
        await Assert.That(result.Owned).IsEqualTo(0);
        await Assert.That(result.Cleared).IsTrue();
        await Assert.That(result.Hidden).IsTrue();
    }

    /// <summary>Exercises real Run finally when a host pump accepts owner close and a child Closed callback fails.</summary>
    /// <returns>The asynchronous behavioral assertions.</returns>
    [Test]
    public async Task RunFinallyAfterAcceptedNormalCloseFailureRetiresTheParentHost()
    {
        var result = await OnUiThread(static () =>
        {
            var callbackFailure = new InvalidOperationException("run child Closed callback failure");
            var previousContext = new SynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(previousContext);
            var app = ActivateExplicitApplication();
            var owner = new Window();
            var child = new Window();
            var factory = new TestHostFactory
            {
                OnPump = window =>
                {
                    if (!ReferenceEquals(window, owner))
                    {
                        return;
                    }

                    owner.Close();
                },
            };
            PresentationRuntime.HostFactory = factory;
            owner.Show();
            child.Owner = owner;
            child.Show();
            var events = new EventCounts();
            owner.Closed += events.OnOwnerClosed;
            owner.Unloaded += events.OnOwnerUnloaded;
            child.Closed += (_, _) =>
            {
                events.OnChildClosed(child, EventArgs.Empty);
                throw callbackFailure;
            };
            var failure = CaptureFailure(() => app.Run(owner));
            return (First: ReferenceEquals(failure, callbackFailure), Windows: app.Windows.Count, Released: factory.DisposedHosts,
                events.OwnerClosed, events.ChildClosed, events.OwnerUnloaded,
                Cleared: owner.NativeHost is null && child.NativeHost is null && child.Owner is null && owner.OwnedWindows.Count == 0,
                Hidden: !owner.IsVisible && !child.IsVisible, Unloaded: !owner.IsLoaded && !child.IsLoaded,
                Finished: Dispatcher.CurrentDispatcher.HasShutdownFinished,
                Restored: ReferenceEquals(SynchronizationContext.Current, previousContext));
        });
        await Assert.That(result.First).IsTrue();
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Released).IsEqualTo(ExpectedHosts);
        await Assert.That(result.OwnerClosed).IsEqualTo(1);
        await Assert.That(result.ChildClosed).IsEqualTo(1);
        await Assert.That(result.OwnerUnloaded).IsEqualTo(1);
        await Assert.That(result.Cleared).IsTrue();
        await Assert.That(result.Hidden).IsTrue();
        await Assert.That(result.Unloaded).IsTrue();
        await Assert.That(result.Finished).IsTrue();
        await Assert.That(result.Restored).IsTrue();
    }

    /// <summary>Mandatory shutdown within normal Closing completes once and cannot be undone by later cancellation.</summary>
    /// <param name="cancelAfterShutdown">Whether the normal Closing callback requests cancellation after mandatory shutdown.</param>
    /// <returns>The asynchronous behavioral assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShutdownInsideNormalClosingDoesNotRepeatClosingOrClosed(bool cancelAfterShutdown)
    {
        var result = await OnUiThread(() =>
        {
            var app = ActivateExplicitApplication();
            var factory = new TestHostFactory();
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            window.Show();
            var events = new EventCounts();
            window.Closed += events.OnOwnerClosed;
            window.Closing += (_, args) =>
            {
                events.Closing++;
                app.Shutdown();
                args.Cancel = cancelAfterShutdown;
            };
            var failure = CaptureFailure(window.Close);
            var repeatedFailure = CaptureFailure(window.Close);
            return (Succeeded: failure is null && repeatedFailure is null, events.Closing, events.OwnerClosed,
                Windows: app.Windows.Count, Released: factory.DisposedHosts,
                Cleared: window.NativeHost is null && !window.IsVisible);
        });
        await Assert.That(result.Succeeded).IsTrue();
        await Assert.That(result.Closing).IsEqualTo(1);
        await Assert.That(result.OwnerClosed).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Released).IsEqualTo(1);
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>Throwing Closed after reentrant application shutdown preserves one notification and the first callback error.</summary>
    /// <returns>The asynchronous behavioral assertions.</returns>
    [Test]
    public async Task ClosedCallbackCanShutdownAndThrowWithoutRepeatingItsNotification()
    {
        var result = await OnUiThread(static () =>
        {
            var callbackFailure = new InvalidOperationException("reentrant Closed callback failure");
            var app = ActivateExplicitApplication();
            var factory = new TestHostFactory();
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            window.Show();
            var events = new EventCounts();
            window.Closed += (_, _) =>
            {
                events.OnOwnerClosed(window, EventArgs.Empty);
                app.Shutdown();
                throw callbackFailure;
            };
            var first = CaptureFailure(window.Close);
            var repeatedShutdown = CaptureFailure(app.Shutdown);
            var repeatedClose = CaptureFailure(window.Close);
            return (First: ReferenceEquals(first, callbackFailure), Repeated: repeatedShutdown is null && repeatedClose is null,
                events.OwnerClosed, Windows: app.Windows.Count, Released: factory.DisposedHosts,
                Cleared: window.NativeHost is null && !window.IsVisible);
        });
        await Assert.That(result.First).IsTrue();
        await Assert.That(result.Repeated).IsTrue();
        await Assert.That(result.OwnerClosed).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Released).IsEqualTo(1);
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>Prevents a forced child's Closed callback from reattaching it to the closing parent.</summary>
    /// <returns>The asynchronous behavioral assertions.</returns>
    [Test]
    public async Task ForcedChildClosedCannotReattachToItsClosingParent()
    {
        var result = await OnUiThread(static () =>
        {
            var app = ActivateExplicitApplication();
            var factory = new TestHostFactory();
            PresentationRuntime.HostFactory = factory;
            var owner = new Window();
            var child = new Window();
            owner.Show();
            child.Owner = owner;
            child.Show();
            var events = new EventCounts();
            owner.Closed += events.OnOwnerClosed;
            child.Closed += (_, _) =>
            {
                events.OnChildClosed(child, EventArgs.Empty);
                events.ReparentFailure = CaptureFailure(() => child.Owner = owner);
            };
            var failure = CaptureFailure(app.Shutdown);
            return (Succeeded: failure is null, Rejected: events.ReparentFailure is InvalidOperationException,
                events.OwnerClosed, events.ChildClosed, Windows: app.Windows.Count, Released: factory.DisposedHosts,
                Owned: owner.OwnedWindows.Count, OwnerCleared: child.Owner is null,
                HostsCleared: owner.NativeHost is null && child.NativeHost is null && !owner.IsVisible && !child.IsVisible);
        });
        await Assert.That(result.Succeeded).IsTrue();
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.OwnerClosed).IsEqualTo(1);
        await Assert.That(result.ChildClosed).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Released).IsEqualTo(ExpectedHosts);
        await Assert.That(result.Owned).IsEqualTo(0);
        await Assert.That(result.OwnerCleared).IsTrue();
        await Assert.That(result.HostsCleared).IsTrue();
    }

    /// <summary>Rejects a closed source before adding it to a genuinely shown open owner's collection.</summary>
    /// <returns>The asynchronous behavioral assertions.</returns>
    [Test]
    public async Task ClosedWindowCannotAcquireAShownOpenOwner()
    {
        var result = await OnUiThread(static () =>
        {
            var app = ActivateExplicitApplication();
            var factory = new TestHostFactory();
            PresentationRuntime.HostFactory = factory;
            var owner = new Window();
            var child = new Window();
            owner.Show();
            child.Show();
            child.Close();
            var failure = CaptureFailure(() => child.Owner = owner);
            var cleared = child.Owner is null && owner.OwnedWindows.Count == 0;
            child.Owner = null;
            app.Shutdown();
            return (Rejected: failure is InvalidOperationException, ClearedBeforeShutdown: cleared,
                Windows: app.Windows.Count, Released: factory.DisposedHosts,
                ClearedAfterShutdown: child.Owner is null && owner.OwnedWindows.Count == 0);
        });
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.ClearedBeforeShutdown).IsTrue();
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Released).IsEqualTo(ExpectedHosts);
        await Assert.That(result.ClearedAfterShutdown).IsTrue();
    }

    /// <summary>Rejects a closing owner while the assigning child is still open and independently registered.</summary>
    /// <returns>The asynchronous behavioral assertions.</returns>
    [Test]
    public async Task OpenWindowCannotAcquireAClosingOwner()
    {
        var result = await OnUiThread(static () =>
        {
            var app = ActivateExplicitApplication();
            var factory = new TestHostFactory();
            PresentationRuntime.HostFactory = factory;
            var owner = new Window();
            var child = new Window();
            owner.Show();
            child.Show();
            var events = new EventCounts();
            owner.Closing += (_, _) =>
            {
                events.ReparentFailure = CaptureFailure(() => child.Owner = owner);
                events.OpenChildDuringReparent = child.IsVisible && child.NativeHost is not null;
            };
            app.Shutdown();
            return (Rejected: events.ReparentFailure is InvalidOperationException, events.OpenChildDuringReparent,
                Windows: app.Windows.Count, Released: factory.DisposedHosts,
                Cleared: child.Owner is null && owner.OwnedWindows.Count == 0 && owner.NativeHost is null && child.NativeHost is null);
        });
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.OpenChildDuringReparent).IsTrue();
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Released).IsEqualTo(ExpectedHosts);
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>Normal cancellation retains both hosts and ownership until an actual mandatory shutdown.</summary>
    /// <returns>The asynchronous behavioral assertions.</returns>
    [Test]
    public async Task NormalCloseCancellationKeepsPresentationAndOwnership()
    {
        var result = await OnUiThread(static () =>
        {
            var app = ActivateExplicitApplication();
            var factory = new TestHostFactory();
            PresentationRuntime.HostFactory = factory;
            var owner = new Window();
            var child = new Window();
            owner.Show();
            child.Owner = owner;
            child.Show();
            var events = new EventCounts();
            owner.Closing += static (_, args) => args.Cancel = true;
            owner.Closed += events.OnOwnerClosed;
            owner.Close();
            var unchanged = owner.IsVisible && child.IsVisible && owner.IsLoaded && child.IsLoaded &&
                owner.NativeHost is not null && child.NativeHost is not null && ReferenceEquals(child.Owner, owner) &&
                owner.OwnedWindows.Count == 1 && app.Windows.Count == ExpectedHosts && factory.DisposedHosts == 0 && events.OwnerClosed == 0;
            app.Shutdown();
            return (Unchanged: unchanged, Windows: app.Windows.Count, Released: factory.DisposedHosts,
                events.OwnerClosed, Cleared: child.Owner is null && owner.OwnedWindows.Count == 0);
        });
        await Assert.That(result.Unchanged).IsTrue();
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Released).IsEqualTo(ExpectedHosts);
        await Assert.That(result.OwnerClosed).IsEqualTo(1);
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>Publishes an actual application with explicit shutdown policy.</summary>
    /// <returns>The activated application.</returns>
    private static Application ActivateExplicitApplication()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        PresentationRuntime.ActivateApplication(app);
        return app;
    }

    /// <summary>Captures a public lifecycle failure by its original exception identity.</summary>
    /// <param name="operation">The public lifecycle operation.</param>
    /// <returns>The observed failure, if any.</returns>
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

    /// <summary>Isolates dispatcher ownership and restores shared application/host publication seams.</summary>
    /// <typeparam name="T">The value-only observed result.</typeparam>
    /// <param name="operation">The actual owner-thread scenario.</param>
    /// <returns>The completed scenario result.</returns>
    private static async Task<T> OnUiThread<T>(Func<T> operation)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var currentField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The established application publication test seam is missing.");
        var previousApplication = currentField.GetValue(null);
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

    /// <summary>Records real lifecycle callback attempts without captured-local constant assumptions.</summary>
    private sealed class EventCounts
    {
        /// <summary>Gets or sets the count of actual normal Closing notifications.</summary>
        internal int Closing { get; set; }

        /// <summary>Gets the owner's Closed notification count.</summary>
        internal int OwnerClosed { get; private set; }

        /// <summary>Gets the child's Closed notification count.</summary>
        internal int ChildClosed { get; private set; }

        /// <summary>Gets the actual owner's deferred Unloaded notification count.</summary>
        internal int OwnerUnloaded { get; private set; }

        /// <summary>Gets or sets the failure observed while attempting actual public Owner assignment.</summary>
        internal Exception? ReparentFailure { get; set; }

        /// <summary>Gets or sets whether the independently shown child stayed open during Owner assignment.</summary>
        internal bool OpenChildDuringReparent { get; set; }

        /// <summary>Records the owner's actual Closed event.</summary>
        /// <param name="sender">The owner.</param>
        /// <param name="args">The actual event arguments.</param>
        internal void OnOwnerClosed(object? sender, EventArgs args) => OwnerClosed++;

        /// <summary>Records the child's actual Closed event.</summary>
        /// <param name="sender">The child.</param>
        /// <param name="args">The actual event arguments.</param>
        internal void OnChildClosed(object? sender, EventArgs args) => ChildClosed++;

        /// <summary>Records the owner's actual deferred unload.</summary>
        /// <param name="sender">The owner.</param>
        /// <param name="args">The routed event arguments.</param>
        internal void OnOwnerUnloaded(object? sender, RoutedEventArgs args) => OwnerUnloaded++;
    }

    /// <summary>Creates genuine public host-interface owners with observable disposal.</summary>
    private sealed class TestHostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the actual host resource release count.</summary>
        internal int DisposedHosts { get; private set; }

        /// <summary>Gets or sets the callback invoked by the actual application PumpWindows path.</summary>
        internal Action<Window>? OnPump { get; set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new TestHost(this, window);

        /// <summary>Records a resource release by its actual host owner.</summary>
        internal void Released() => DisposedHosts++;
    }

    /// <summary>Owns an actual resource lifetime through the published desktop host seam.</summary>
    /// <param name="factory">The actual host release observer.</param>
    /// <param name="window">The actual public window supplied by the runtime.</param>
    private sealed class TestHost(TestHostFactory factory, Window window) : IWindowHost
    {
        /// <summary>Guards host disposal independently of the window's flags.</summary>
        private bool _disposed;

        /// <summary>Gets whether the host is actually open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets the real host topmost setting.</summary>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump() => factory.OnPump?.Invoke(window);

        /// <inheritdoc/>
        public void Invalidate() => ObjectDisposedException.ThrowIf(_disposed, this);

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            IsOpen = false;
            factory.Released();
        }
    }
}
