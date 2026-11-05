// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies mandatory application/window cleanup retains the first real callback failure.</summary>
[NotInParallel]
public sealed class ForceShutdownTests
{
    /// <summary>The bounded isolated dispatcher completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The owner, owned child and independent window host count.</summary>
    private const int ExpectedHosts = 3;

    /// <summary>Throwing Closing, Closed and host disposal cannot skip any registered window or its ownership cleanup.</summary>
    /// <returns>The assertions after owner-thread cleanup completes.</returns>
    [Test]
    public async Task ForcedShutdownRetiresEveryWindowAndPreservesClosingFailure()
    {
        var result = await OnUiThread(static () =>
        {
            var closingFailure = new InvalidOperationException("closing fixture failure");
            var laterFailure = new InvalidOperationException("later cleanup fixture failure");
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            PresentationRuntime.ActivateApplication(app);
            var factory = new TestHostFactory(null, laterFailure);
            PresentationRuntime.HostFactory = factory;
            var owner = new Window();
            var child = new Window();
            var independent = new Window();
            owner.Show();
            child.Owner = owner;
            child.Show();
            independent.Show();
            var events = new EventCounts();
            owner.Closing += (_, _) => throw closingFailure;
            owner.Closed += events.OnClosed;
            child.Closed += (_, _) =>
            {
                events.OnClosed(child, EventArgs.Empty);
                throw laterFailure;
            };
            independent.Closed += events.OnClosed;
            var failure = CaptureFailure(app.Shutdown);
            return (First: ReferenceEquals(failure, closingFailure), Windows: app.Windows.Count,
                Released: factory.DisposedHosts, events.Closed, Owned: owner.OwnedWindows.Count,
                OwnersCleared: child.Owner is null,
                Hidden: !owner.IsVisible && !child.IsVisible && !independent.IsVisible,
                HostsCleared: owner.NativeHost is null && child.NativeHost is null && independent.NativeHost is null);
        });
        await Assert.That(result.First).IsTrue();
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Released).IsEqualTo(ExpectedHosts);
        await Assert.That(result.Closed).IsEqualTo(ExpectedHosts);
        await Assert.That(result.Owned).IsEqualTo(0);
        await Assert.That(result.OwnersCleared).IsTrue();
        await Assert.That(result.Hidden).IsTrue();
        await Assert.That(result.HostsCleared).IsTrue();
    }

    /// <summary>The real Run loop keeps its pump error while window and dispatcher callbacks also fail, then restores caller context.</summary>
    /// <returns>The assertions after the owner thread ends.</returns>
    [Test]
    public async Task RunPreservesPumpFailureAndCompletesAllShutdownStages()
    {
        var result = await OnUiThread(static () =>
        {
            var pumpFailure = new InvalidOperationException("pump fixture failure");
            var laterFailure = new InvalidOperationException("shutdown fixture failure");
            var previousContext = new SynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(previousContext);
            var factory = new TestHostFactory(pumpFailure, laterFailure);
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            window.Closing += (_, _) => throw laterFailure;
            var app = new Application { MainWindow = window };
            var events = new EventCounts();
            var dispatcher = Dispatcher.CurrentDispatcher;
            dispatcher.ShutdownStarted += (_, _) => throw laterFailure;
            dispatcher.ShutdownStarted += events.OnShutdown;
            var failure = CaptureFailure(() => app.Run());
            return (First: ReferenceEquals(failure, pumpFailure), Windows: app.Windows.Count,
                Released: factory.DisposedHosts, events.Shutdown,
                Finished: dispatcher.HasShutdownFinished,
                Restored: ReferenceEquals(SynchronizationContext.Current, previousContext),
                HostCleared: window.NativeHost is null && !window.IsVisible);
        });
        await Assert.That(result.First).IsTrue();
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Released).IsEqualTo(1);
        await Assert.That(result.Shutdown).IsEqualTo(1);
        await Assert.That(result.Finished).IsTrue();
        await Assert.That(result.Restored).IsTrue();
        await Assert.That(result.HostCleared).IsTrue();
    }

    /// <summary>Captures a real public lifecycle exception by identity.</summary>
    /// <param name="operation">The actual public application operation.</param>
    /// <returns>The actual exception, or null when no failure was raised.</returns>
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

    /// <summary>Runs on a fresh dispatcher and restores the established shared application publication test seam.</summary>
    /// <typeparam name="T">The value-only observed result.</typeparam>
    /// <param name="operation">The actual owner-thread lifecycle scenario.</param>
    /// <returns>The scenario result after finite completion.</returns>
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

    /// <summary>Counts real lifecycle event deliveries without captured-local flow assumptions.</summary>
    private sealed class EventCounts
    {
        /// <summary>Gets actual Closed event count.</summary>
        internal int Closed { get; private set; }

        /// <summary>Gets actual later dispatcher shutdown handler count.</summary>
        internal int Shutdown { get; private set; }

        /// <summary>Records a genuine window completion event.</summary>
        /// <param name="sender">The window.</param>
        /// <param name="args">The event arguments.</param>
        internal void OnClosed(object? sender, EventArgs args) => Closed++;

        /// <summary>Records a genuine dispatcher shutdown event.</summary>
        /// <param name="sender">The dispatcher.</param>
        /// <param name="args">The event arguments.</param>
        internal void OnShutdown(object? sender, EventArgs args) => Shutdown++;
    }

    /// <summary>Uses the actual public window host seam to observe mandatory resource release without native display requirements.</summary>
    /// <param name="pumpFailure">The optional real host pump failure.</param>
    /// <param name="disposeFailure">The optional failure after host ownership is genuinely released.</param>
    private sealed class TestHostFactory(Exception? pumpFailure, Exception? disposeFailure) : IPresentationHostFactory
    {
        /// <summary>Gets the number of actual disposable host owners released.</summary>
        internal int DisposedHosts { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new TestHost(this, pumpFailure, disposeFailure);

        /// <summary>Records mandatory host release.</summary>
        internal void Released() => DisposedHosts++;
    }

    /// <summary>Owns an actual frame host lifetime through the same interface as the Rust desktop host.</summary>
    /// <param name="factory">The actual ownership counter.</param>
    /// <param name="pumpFailure">The optional host pump exception.</param>
    /// <param name="disposeFailure">The optional exception after host release.</param>
    private sealed class TestHost(TestHostFactory factory, Exception? pumpFailure, Exception? disposeFailure) : IWindowHost
    {
        /// <summary>Tracks release independently of whether the acquired host has been shown.</summary>
        private bool _disposed;

        /// <summary>Gets whether the host is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets the actual topmost setting.</summary>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            IsOpen = true;
        }

        /// <inheritdoc/>
        public void Pump()
        {
            if (pumpFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }

        /// <inheritdoc/>
        public void Invalidate() => ObjectDisposedException.ThrowIf(_disposed, this);

        /// <inheritdoc/>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Reliability",
            "SST1485",
            Justification = "This test host intentionally throws after releasing its owned resource to prove mandatory shutdown completes later cleanup and preserves the first lifecycle failure.")]
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            IsOpen = false;
            factory.Released();
            if (disposeFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }
    }
}
