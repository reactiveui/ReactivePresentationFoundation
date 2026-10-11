// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace System.Windows;

/// <summary>Contains the GC-aware scheduler for weak-event cleanup.</summary>
public abstract partial class WeakEventManager
{
    /// <summary>Polls after a collection, promoting starved cleanup and adapting subsequent intervals.</summary>
    private sealed class CleanupHelper
    {
        /// <summary>Serializes batch generation publication with owner-thread activation.</summary>
        private readonly Lock _activationGate = new();

        /// <summary>The dispatcher captured when the owning table was created.</summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>The table callback, whose argument requests forced cleanup.</summary>
        private readonly Func<bool, bool> _cleanupCallback;

        /// <summary>The initial interval and increment used by adaptive backoff.</summary>
        private readonly TimeSpan _basePollingInterval;

        /// <summary>The nominal maximum checked before adding one more base interval.</summary>
        private readonly TimeSpan _maxPollingInterval;

        /// <summary>The reusable context-idle timer.</summary>
        private readonly DispatcherTimer _defaultCleanupTimer;

        /// <summary>The normal-priority timer that promotes starved cleanup.</summary>
        private readonly DispatcherTimer _starvationTimer;

        /// <summary>The current polling timer, including any promoted replacement.</summary>
        private DispatcherTimer _cleanupTimer;

        /// <summary>The priority of the current polling timer.</summary>
        private DispatcherPriority _cleanupTimerPriority;

        /// <summary>The number of requests admitted since cleanup last started.</summary>
        private int _cleanupRequests;

        /// <summary>The identity of the current batch, rejecting stale queued activations.</summary>
        private long _generation;

        /// <summary>Whether polling must wait until a detector has been finalized.</summary>
        private bool _waitingForGC;

        /// <summary>Initializes a new instance of the <see cref="CleanupHelper"/> class.</summary>
        /// <param name="dispatcher">The owner of both timers.</param>
        /// <param name="callback">The cleanup callback.</param>
        /// <param name="pollingInterval">The initial interval in milliseconds.</param>
        /// <param name="promotionInterval">The promotion interval in milliseconds.</param>
        /// <param name="maxInterval">The nominal maximum polling interval in milliseconds.</param>
        private CleanupHelper(Dispatcher dispatcher, Func<bool, bool> callback, int pollingInterval, int promotionInterval, int maxInterval)
        {
            _dispatcher = dispatcher;
            _cleanupCallback = callback;
            _basePollingInterval = TimeSpan.FromMilliseconds(pollingInterval);
            _maxPollingInterval = TimeSpan.FromMilliseconds(maxInterval);
            _cleanupTimerPriority = DispatcherPriority.ContextIdle;
            _defaultCleanupTimer = new(_cleanupTimerPriority, dispatcher) { Interval = _basePollingInterval };
            _starvationTimer = new(DispatcherPriority.Normal, dispatcher) { Interval = TimeSpan.FromMilliseconds(promotionInterval) };
            _cleanupTimer = _defaultCleanupTimer;
        }

        /// <summary>Creates the complete helper before subscribing its timer callbacks.</summary>
        /// <param name="dispatcher">The owner of both timers.</param>
        /// <param name="callback">The cleanup callback.</param>
        /// <param name="pollingInterval">The initial interval in milliseconds.</param>
        /// <param name="promotionInterval">The promotion interval in milliseconds.</param>
        /// <param name="maxInterval">The nominal maximum polling interval in milliseconds.</param>
        /// <returns>The initialized scheduler.</returns>
        internal static CleanupHelper Create(Dispatcher dispatcher, Func<bool, bool> callback, int pollingInterval = 400, int promotionInterval = 10_000, int maxInterval = 5000)
        {
            var helper = new CleanupHelper(dispatcher, callback, pollingInterval, promotionInterval, maxInterval);
            helper._defaultCleanupTimer.Tick += helper.OnCleanupTick;
            helper._starvationTimer.Tick += helper.OnStarvationTick;
            return helper;
        }

        /// <summary>Schedules one owner-thread activation for the first request in a batch.</summary>
        internal void ScheduleCleanup()
        {
            long generation;
            lock (_activationGate)
            {
                if (Interlocked.Increment(ref _cleanupRequests) != 1)
                {
                    return;
                }

                _generation = unchecked(_generation + 1);
                generation = _generation;
            }

            if (_dispatcher.CheckAccess())
            {
                Activate(generation);
            }
            else
            {
                var operation = _dispatcher.InvokeAsync(() => Activate(generation), DispatcherPriority.Send);
                _ = operation.Task.ContinueWith(
                    static task => _ = task.Exception,
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }
        }

        /// <summary>Stops the current batch and adjusts its interval after invoking cleanup.</summary>
        /// <param name="forceCleanup">Whether the callback must bypass disabled automatic cleanup.</param>
        /// <returns>Whether the callback reported stale entries.</returns>
        internal bool DoCleanup(bool forceCleanup = false)
        {
            _cleanupTimer.Stop();
            _starvationTimer.Stop();
            lock (_activationGate)
            {
                _generation = unchecked(_generation + 1);
                _ = Interlocked.Exchange(ref _cleanupRequests, 0);
            }

            var foundDirt = _cleanupCallback(forceCleanup);
            if (foundDirt)
            {
                _defaultCleanupTimer.Interval = _basePollingInterval;
            }
            else
            {
                if (_cleanupTimer.Interval < _maxPollingInterval)
                {
                    _cleanupTimer.Interval += _basePollingInterval;
                }

                _defaultCleanupTimer.Interval = _cleanupTimer.Interval;
            }

            return foundDirt;
        }

        /// <summary>Starts a batch only while its captured generation remains current.</summary>
        /// <param name="generation">The first request's batch identity.</param>
        private void Activate(long generation)
        {
            lock (_activationGate)
            {
                if (generation != _generation || _cleanupRequests == 0 || _dispatcher.HasShutdownFinished)
                {
                    return;
                }

                _cleanupTimer = _defaultCleanupTimer;
                _cleanupTimerPriority = DispatcherPriority.ContextIdle;
                Volatile.Write(ref _waitingForGC, true);
                _cleanupTimer.Start();
                _starvationTimer.Start();
                _ = new GCDetector(this);
            }
        }

        /// <summary>Runs cleanup once a collection or starvation promotion has opened the gate.</summary>
        /// <param name="sender">The current polling timer.</param>
        /// <param name="e">The tick arguments.</param>
        private void OnCleanupTick(object? sender, EventArgs e)
        {
            if (Volatile.Read(ref _waitingForGC))
            {
                return;
            }

            _ = DoCleanup();
        }

        /// <summary>Replaces the current timer at successively higher priorities through render.</summary>
        /// <param name="sender">The starvation timer.</param>
        /// <param name="e">The tick arguments.</param>
        private void OnStarvationTick(object? sender, EventArgs e)
        {
            if (_cleanupTimerPriority < DispatcherPriority.Render)
            {
                _cleanupTimer.Stop();
                _cleanupTimerPriority++;
                _cleanupTimer = new(_cleanupTimer.Interval, _cleanupTimerPriority, OnCleanupTick, _dispatcher);
                Volatile.Write(ref _waitingForGC, false);
            }
            else
            {
                _starvationTimer.Stop();
            }
        }

        /// <summary>Releases a collection gate from the finalizer while retaining the helper until then.</summary>
        private sealed class GCDetector
        {
            /// <summary>The helper whose collection gate this detector opens.</summary>
            private readonly CleanupHelper _parent;

            /// <summary>Initializes a new instance of the <see cref="GCDetector"/> class.</summary>
            /// <param name="parent">The helper retained until finalization.</param>
            internal GCDetector(CleanupHelper parent) => _parent = parent;

            /// <summary>Finalizes an instance of the <see cref="GCDetector"/> class.</summary>
            ~GCDetector() => Volatile.Write(ref _parent._waitingForGC, false);
        }
    }
}
