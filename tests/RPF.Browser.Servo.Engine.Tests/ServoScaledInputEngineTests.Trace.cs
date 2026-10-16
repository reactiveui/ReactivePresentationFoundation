// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Captures passive host observations and one explicitly post-timeout DOM snapshot.</content>
public sealed partial class ServoScaledInputEngineTests
{
    /// <summary>A public host-state observation; timestamps indicate observation, not native event delivery.</summary>
    /// <param name="Timestamp">The monotonic observation timestamp.</param>
    /// <param name="Phase">The original transition being awaited.</param>
    /// <param name="Operation">The current host operation.</param>
    /// <param name="Boundary">The event or fixture boundary.</param>
    /// <param name="ExplicitPumps">The original explicit backend pump count.</param>
    /// <param name="LoadEvents">The observed load completion count.</param>
    /// <param name="FrameEvents">The observed frame notification count.</param>
    /// <param name="HasFrame">Whether an immutable cached frame exists.</param>
    /// <param name="FrameWidth">The cached frame width.</param>
    /// <param name="FrameHeight">The cached frame height.</param>
    private readonly record struct ScaledInputObservation(
        long Timestamp,
        string Phase,
        string Operation,
        string Boundary,
        long ExplicitPumps,
        long LoadEvents,
        long FrameEvents,
        bool HasFrame,
        double? FrameWidth,
        double? FrameHeight);

    /// <summary>Retains bounded observations without scripts, input, or native pumping.</summary>
    private sealed class ScaledInputTrace : IDisposable
    {
        /// <summary>The independent bound for each observation collection.</summary>
        private const int ObservationLimit = 32;

        /// <summary>The bound for the failure-only DOM text.</summary>
        private const int SnapshotLimit = 4096;

        /// <summary>The cached public backend being observed.</summary>
        private readonly IBrowserBackend _backend;

        /// <summary>The requested device scale.</summary>
        private readonly int _scale;

        /// <summary>The monotonic observation origin.</summary>
        private readonly long _started = Stopwatch.GetTimestamp();

        /// <summary>The bounded explicit fixture boundaries, independent of frame frequency.</summary>
        private readonly List<ScaledInputObservation> _milestones = [with(capacity: ObservationLimit)];

        /// <summary>The earliest public notifications, preserving initial readiness ordering.</summary>
        private readonly List<ScaledInputObservation> _firstEvents = [with(capacity: ObservationLimit)];

        /// <summary>The latest public notifications.</summary>
        private readonly Queue<ScaledInputObservation> _lastEvents = new(ObservationLimit);

        /// <summary>The latest explicit pump boundaries.</summary>
        private readonly Queue<ScaledInputObservation> _lastPumps = new(ObservationLimit);

        /// <summary>The transition under observation.</summary>
        private string _phase = "setup";

        /// <summary>The host operation that may deliver an event.</summary>
        private string _operation = "fixture";

        /// <summary>The number of explicit backend pumps; internal script bridge pumps are unobservable.</summary>
        private long _pumps;

        /// <summary>The total number of load completion notifications.</summary>
        private long _loads;

        /// <summary>The total number of frame notifications.</summary>
        private long _frames;

        /// <summary>The total notification count, including omitted entries.</summary>
        private long _events;

        /// <summary>Initializes a new instance of the <see cref="ScaledInputTrace"/> class.</summary>
        /// <param name="backend">The owner-thread backend.</param>
        /// <param name="scale">The requested device scale.</param>
        internal ScaledInputTrace(IBrowserBackend backend, int scale)
        {
            _backend = backend;
            _scale = scale;
            backend.LoadCompleted += OnLoadCompleted;
            backend.Navigated += OnNavigated;
            backend.FrameChanged += OnFrameChanged;
            Capture("trace-attached");
        }

        /// <summary>Unsubscribes before backend disposal.</summary>
        public void Dispose()
        {
            _backend.LoadCompleted -= OnLoadCompleted;
            _backend.Navigated -= OnNavigated;
            _backend.FrameChanged -= OnFrameChanged;
        }

        /// <summary>Records a fixture boundary using cached frame properties only.</summary>
        /// <param name="boundary">The existing operation boundary.</param>
        internal void Capture(string boundary)
        {
            if (_milestones.Count >= ObservationLimit)
            {
                return;
            }

            _milestones.Add(Observe(boundary));
        }

        /// <summary>Labels the existing predicate without invoking it or adding a pump.</summary>
        /// <param name="phase">The original awaited transition.</param>
        internal void BeginWait(string phase)
        {
            _phase = phase;
            _operation = "existing-predicate";
            Capture("wait-started");
        }

        /// <summary>Records the boundary before one original explicit pump.</summary>
        internal void BeforePump()
        {
            ++_pumps;
            _operation = "explicit-backend-pump";
            RetainLast(_lastPumps, Observe("before-pump"));
        }

        /// <summary>Records the boundary after that same original explicit pump.</summary>
        internal void AfterPump()
        {
            RetainLast(_lastPumps, Observe("after-pump"));
            _operation = "existing-predicate";
        }

        /// <summary>Reports a failed original deadline; the diagnostic script can never make it pass.</summary>
        /// <param name="waitStarted">The unchanged transition deadline origin.</param>
        /// <returns>The original timeout kind with labelled bounded diagnostic evidence.</returns>
        internal TimeoutException CreateTimeout(long waitStarted)
        {
            var failureTimestamp = Stopwatch.GetTimestamp();
            Capture("timeout-before-diagnostic");
            _operation = "post-timeout-diagnostic-script";
            var snapshotStarted = Stopwatch.GetTimestamp();
            string? snapshot = null;
            string? snapshotError = null;
            try
            {
                // The sole diagnostic evaluation was already failure-only; its backend timeout remains five seconds.
                snapshot = _backend.InvokeScript("diagnostic", [])?.ToString();
                if (snapshot?.Length > SnapshotLimit)
                {
                    snapshot = snapshot[..SnapshotLimit];
                }
            }
            catch (Exception error)
            {
                // Preserve the failed transition even when its additional observation cannot be obtained.
                snapshotError = error.GetType().FullName;
            }

            var snapshotEnded = Stopwatch.GetTimestamp();
            Capture("timeout-after-diagnostic");
            var report = JsonSerializer.Serialize(new
            {
                Test = nameof(LogicalInputHitsCssTargetAtDeviceScale),
                Framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                TargetFramework = AppContext.TargetFrameworkName,
                Process = Environment.ProcessId,
                OwnerThread = Environment.CurrentManagedThreadId,
                RequestedScale = _scale,
                LogicalViewport = ViewSize,
                RequestedDeviceViewport = ViewSize * _scale,
                LogicalPointer = PointerPosition,
                ExpectedDevicePointer = PointerPosition * _scale,
                Phase = _phase,
                StopwatchFrequency = Stopwatch.Frequency,
                StartedTimestamp = _started,
                WaitStartedTimestamp = waitStarted,
                FailureTimestamp = failureTimestamp,
                ExplicitBackendPumps = _pumps,
                LoadCompletedEvents = _loads,
                FrameChangedEvents = _frames,
                TotalEvents = _events,
                ObservationLimitPerCollection = ObservationLimit,
                Scope = "Cached frame and public event observations only; a frame or LoadCompleted does not establish initial hit-test readiness. " +
                    "Existing synchronous predicates pump internally; those native pumps are unobservable here.",
                CursorObservation = "No cursor notification/state API is exposed by IBrowserBackend. Snapshot cssCursor is the target computed style after timeout, not a native cursor event.",
                Milestones = _milestones,
                FirstEvents = _firstEvents,
                LastEvents = _lastEvents,
                LastExplicitPumps = _lastPumps,
                SnapshotPhase = "after-original-timeout; evaluation may progress native state",
                SnapshotStartedTimestamp = snapshotStarted,
                SnapshotEndedTimestamp = snapshotEnded,
                SnapshotCharacterLimit = SnapshotLimit,
                Snapshot = snapshot,
                SnapshotErrorType = snapshotError,
            });
            return new($"The scaled DOM transition did not finish. SERVO_SCALED_INPUT_TRACE {report}");
        }

        /// <summary>Retains a bounded tail without changing any engine state.</summary>
        /// <param name="observations">The independent bounded collection.</param>
        /// <param name="observation">The passive host observation.</param>
        private static void RetainLast(Queue<ScaledInputObservation> observations, in ScaledInputObservation observation)
        {
            if (observations.Count == ObservationLimit)
            {
                _ = observations.Dequeue();
            }

            observations.Enqueue(observation);
        }

        /// <summary>Records the host load notification without reentering native code.</summary>
        /// <param name="sender">The notifying backend.</param>
        /// <param name="args">The public navigation notification.</param>
        private void OnLoadCompleted(object? sender, BrowserNavigationEventArgs args)
        {
            ++_loads;
            RecordEvent("LoadCompleted");
        }

        /// <summary>Records the host navigation notification without retaining the fixture data URI.</summary>
        /// <param name="sender">The notifying backend.</param>
        /// <param name="args">The public navigation notification.</param>
        private void OnNavigated(object? sender, BrowserNavigationEventArgs args) => RecordEvent("Navigated");

        /// <summary>Records the host frame notification and cached frame dimensions.</summary>
        /// <param name="sender">The notifying backend.</param>
        /// <param name="args">The public frame notification.</param>
        private void OnFrameChanged(object? sender, EventArgs args)
        {
            ++_frames;
            RecordEvent("FrameChanged");
        }

        /// <summary>Retains the earliest and latest notifications separately.</summary>
        /// <param name="name">The public event name.</param>
        private void RecordEvent(string name)
        {
            ++_events;
            var observation = Observe(name);
            if (_firstEvents.Count < ObservationLimit)
            {
                _firstEvents.Add(observation);
            }

            RetainLast(_lastEvents, observation);
        }

        /// <summary>Reads only managed cached state; never requests a screenshot or script.</summary>
        /// <param name="boundary">The notification or fixture boundary.</param>
        /// <returns>The immutable host observation.</returns>
        private ScaledInputObservation Observe(string boundary)
        {
            var frame = _backend.Frame;
            return new(
                Stopwatch.GetTimestamp(),
                _phase,
                _operation,
                boundary,
                _pumps,
                _loads,
                _frames,
                frame is not null,
                frame?.Width,
                frame?.Height);
        }
    }
}
