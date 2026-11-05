// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks detached layout against actual presentation-root connection state.</summary>
[NotInParallel]
public sealed class VisualBrushNativeRootTests
{
    /// <summary>The finite owner-thread completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>A shown parentless window is excluded from automatic detached layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShownWindowDoesNotReceiveDetachedLayout()
    {
        var result = await OnUiThread(static () =>
        {
            PresentationRuntime.HostFactory = new HostFactory();
            var window = new LayoutWindow();
            window.Show();
            window.ResetCounts();
            var brush = new VisualBrush(window);
            window.Dispatcher.Pump();
            GC.KeepAlive(brush);
            return (window.MeasureCount, window.ArrangeCount, Parentless: window.VisualParent is null);
        });
        await Assert.That(result.Parentless).IsTrue();
        await Assert.That(result.MeasureCount).IsEqualTo(0);
        await Assert.That(result.ArrangeCount).IsEqualTo(0);
    }

    /// <summary>Reentrant native host acquisition excludes detached layout before Loaded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostShowReentrancySkipsDetachedLayout()
    {
        var result = await OnUiThread(static () =>
        {
            var window = new LayoutWindow();
            VisualBrush? brush = null;
            PresentationRuntime.HostFactory = new HostFactory
            {
                Showing = () =>
                {
                    window.ResetCounts();
                    brush = new(window);
                    window.Dispatcher.Pump();
                },
            };
            window.Show();
            window.Dispatcher.Pump();
            GC.KeepAlive(brush);
            return (window.MeasureCount, window.ArrangeCount);
        });
        await Assert.That(result.MeasureCount).IsEqualTo(0);
        await Assert.That(result.ArrangeCount).IsEqualTo(0);
    }

    /// <summary>Connecting after a request is queued prevents stale measurement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConnectionAfterQueueSkipsMeasurement()
    {
        var result = await OnUiThread(static () =>
        {
            var window = new LayoutWindow();
            var brush = new VisualBrush(window);
            SetConnected(window, true);
            window.Dispatcher.Pump();
            SetConnected(window, false);
            GC.KeepAlive(brush);
            return (window.MeasureCount, window.ArrangeCount);
        });
        await Assert.That(result.MeasureCount).IsEqualTo(0);
        await Assert.That(result.ArrangeCount).IsEqualTo(0);
    }

    /// <summary>Disconnecting permits layout before deferred Unloaded has been delivered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosedWindowCanReceiveNewDetachedLayout()
    {
        var result = await OnUiThread(static () =>
        {
            PresentationRuntime.HostFactory = new HostFactory();
            var window = new LayoutWindow();
            window.Show();
            window.Close();
            var pendingUnload = window.IsLoaded;
            window.ResetCounts();
            var brush = new VisualBrush(window);
            window.Dispatcher.Pump();
            GC.KeepAlive(brush);
            return (pendingUnload, window.MeasureCount, window.ArrangeCount);
        });
        await Assert.That(result.pendingUnload).IsTrue();
        await Assert.That(result.MeasureCount).IsEqualTo(1);
        await Assert.That(result.ArrangeCount).IsEqualTo(1);
    }

    /// <summary>Connection during measurement prevents stale arrangement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConnectionDuringMeasureSkipsArrangement()
    {
        var result = await OnUiThread(static () =>
        {
            var window = new LayoutWindow();
            window.Measuring = () => SetConnected(window, true);
            var brush = new VisualBrush(window);
            window.Dispatcher.Pump();
            GC.KeepAlive(brush);
            SetConnected(window, false);
            return (window.MeasureCount, window.ArrangeCount);
        });
        await Assert.That(result.MeasureCount).IsEqualTo(1);
        await Assert.That(result.ArrangeCount).IsEqualTo(0);
    }

    /// <summary>A window without a presentation host remains eligible.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnshownWindowReceivesDetachedLayout()
    {
        var result = await OnUiThread(static () =>
        {
            var window = new LayoutWindow();
            var brush = new VisualBrush(window);
            window.Dispatcher.Pump();
            GC.KeepAlive(brush);
            return (window.MeasureCount, window.ArrangeCount);
        });
        await Assert.That(result.MeasureCount).IsEqualTo(1);
        await Assert.That(result.ArrangeCount).IsEqualTo(1);
    }

    /// <summary>Exercises the internal presentation lifecycle seam without publishing a native host.</summary>
    /// <param name="window">The root whose connection changes.</param>
    /// <param name="connected">The actual connection state.</param>
    private static void SetConnected(Window window, bool connected)
    {
        var method = typeof(FrameworkElement).GetMethod("SetPresentationConnected", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The presentation connection seam is missing.");
        _ = method.Invoke(window, [connected]);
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

    /// <summary>Records root layout without requiring any native display.</summary>
    private sealed class LayoutWindow : Window
    {
        /// <summary>The detached fixture's desired width.</summary>
        private const double ContentWidth = 23;

        /// <summary>The detached fixture's desired height.</summary>
        private const double ContentHeight = 31;

        /// <summary>Keeps layout eligibility independent of Window's collapsed default without showing a host.</summary>
        static LayoutWindow() => VisibilityProperty.OverrideMetadata(typeof(LayoutWindow), new FrameworkPropertyMetadata(Visibility.Visible));

        /// <summary>Gets the measurement count.</summary>
        public int MeasureCount { get; private set; }

        /// <summary>Gets the arrangement count.</summary>
        public int ArrangeCount { get; private set; }

        /// <summary>Gets or sets a measurement-time lifecycle callback.</summary>
        public Action? Measuring { get; set; }

        /// <summary>Starts recording after ordinary Show layout.</summary>
        public void ResetCounts()
        {
            MeasureCount = 0;
            ArrangeCount = 0;
        }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            MeasureCount++;
            Measuring?.Invoke();
            return new(ContentWidth, ContentHeight);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            ArrangeCount++;
            return arrangeBounds;
        }
    }

    /// <summary>Supplies a fake native host for the real Window lifecycle.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <summary>Gets or sets the callback before presentation connection.</summary>
        public Action? Showing { get; set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new Host(this);
    }

    /// <summary>Hosts a window without a platform display.</summary>
    /// <param name="factory">The fixture callbacks.</param>
    private sealed class Host(HostFactory factory) : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show()
        {
            IsOpen = true;
            factory.Showing?.Invoke();
        }

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }
}
