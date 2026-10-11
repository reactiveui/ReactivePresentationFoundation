// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Records bounded public observations without changing the pending-close assertion or pump schedule.</content>
public sealed partial class ServoPopupEngineTests
{
    /// <summary>Uses the original timeout, parent/child pump order, predicate, and sleep for the traced scenario.</summary>
    /// <param name="parent">The opener session.</param>
    /// <param name="child">The adopted child.</param>
    /// <param name="trace">The diagnostic recorder.</param>
    private static void PumpPendingChildUntilClosed(ServoBrowserSession parent, ServoBrowserSession child, PendingClosureTrace trace)
    {
        var started = Stopwatch.GetTimestamp();
        var iteration = 0;
        while (Stopwatch.GetElapsedTime(started).TotalMilliseconds < TimeoutMilliseconds)
        {
            trace.Pump(parent, "before-parent-pump", "after-parent-pump", iteration);
            trace.Pump(child, "before-child-pump", "after-child-pump", iteration);
            if (child.IsClosed)
            {
                trace.Capture("closed-predicate-satisfied", iteration);
                return;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
            ++iteration;
        }

        trace.Capture("closed-predicate-timeout", iteration);
        throw new TimeoutException("The real Servo popup transition did not complete within 30 seconds.");
    }

    /// <summary>A copied public observation; sequence and timestamp preserve ordering across omitted pump iterations.</summary>
    /// <param name="Sequence">The local observation number.</param>
    /// <param name="Timestamp">The monotonic Stopwatch timestamp.</param>
    /// <param name="Phase">The fixture boundary.</param>
    /// <param name="Iteration">The original explicit pump iteration.</param>
    /// <param name="Thread">The managed observation thread.</param>
    /// <param name="TaskStatus">The public task state, or null before enqueue.</param>
    /// <param name="ParentClosed">The opener's public closure state when available.</param>
    /// <param name="ChildClosed">The child's public closure state when available.</param>
    private readonly record struct PendingClosureObservation(
        long Sequence,
        long Timestamp,
        string Phase,
        int Iteration,
        int Thread,
        TaskStatus? TaskStatus,
        bool? ParentClosed,
        bool? ChildClosed);

    /// <summary>Retains the beginning, end, and state transitions without progressing native work.</summary>
    private sealed class PendingClosureTrace : IObserver<bool>
    {
        /// <summary>The maximum observations retained from the beginning and end respectively.</summary>
        private const int ObservationLimit = 128;

        /// <summary>The maximum separately retained public state changes.</summary>
        private const int TransitionLimit = 32;

        /// <summary>The original exception's diagnostic attachment key.</summary>
        private const string FailureDataKey = "ServoPopupPendingCloseTrace";

        /// <summary>The local lifecycle identity; no public native window identifier is exposed.</summary>
        private readonly string _run = Guid.NewGuid().ToString("N");

        /// <summary>The monotonic origin shared by all observations.</summary>
        private readonly long _started = Stopwatch.GetTimestamp();

        /// <summary>The initial bounded observations.</summary>
        private readonly List<PendingClosureObservation> _first = [with(capacity: ObservationLimit)];

        /// <summary>The final bounded observations.</summary>
        private readonly Queue<PendingClosureObservation> _last = new(ObservationLimit);

        /// <summary>The first observation of each changed public state.</summary>
        private readonly List<PendingClosureObservation> _transitions = [with(capacity: TransitionLimit)];

        /// <summary>The owner-thread opener, read only before fixture disposal.</summary>
        private ServoBrowserSession? _parent;

        /// <summary>The owner-thread child, read only before fixture disposal.</summary>
        private ServoBrowserSession? _child;

        /// <summary>The public evaluation task.</summary>
        private Task<ServoScriptValue>? _evaluation;

        /// <summary>The most recent owner-thread public observation.</summary>
        private PendingClosureObservation? _previous;

        /// <summary>The total number of observations, including those omitted from the bounded output.</summary>
        private long _sequence;

        /// <summary>Observes closure publication without reentering native code.</summary>
        /// <param name="value">The published closure state.</param>
        public void OnNext(bool value) => Capture(value ? "child-closed-notification" : "child-open-notification");

        /// <summary>Records unexpected stream failure without replacing the scenario's original assertions.</summary>
        /// <param name="error">The stream failure.</param>
        public void OnError(Exception error) => Capture($"child-closure-stream-error:{error.GetType().Name}");

        /// <summary>Records observable lifecycle completion.</summary>
        public void OnCompleted() => Capture("child-closure-stream-completed");

        /// <summary>Attaches already-ready sessions without progressing either native loop.</summary>
        /// <param name="parent">The opener session.</param>
        /// <param name="child">The adopted child.</param>
        internal void Attach(ServoBrowserSession parent, ServoBrowserSession child)
        {
            _parent = parent;
            _child = child;
            Capture("child-adopted-and-ready");
        }

        /// <summary>Records the first public task state immediately after enqueue returns.</summary>
        /// <param name="evaluation">The queued public task.</param>
        internal void SetEvaluation(Task<ServoScriptValue> evaluation)
        {
            _evaluation = evaluation;
            Capture("after-enqueue");
        }

        /// <summary>Snapshots public owner-thread state without advancing either session.</summary>
        /// <param name="phase">The observation boundary.</param>
        /// <param name="iteration">The original pump-loop iteration, or -1 outside it.</param>
        internal void Capture(string phase, int iteration = -1) =>
            Record(phase, iteration, _parent?.IsClosed, _child?.IsClosed);

        /// <summary>Snapshots only the public task after the owner-thread fixture has exited.</summary>
        /// <param name="phase">The assertion boundary.</param>
        internal void CaptureTask(string phase) => Record(phase, -1, null, null);

        /// <summary>Brackets exactly one existing explicit pump, including its exceptional exit.</summary>
        /// <param name="session">The session to pump.</param>
        /// <param name="before">The pre-pump boundary.</param>
        /// <param name="after">The post-pump boundary.</param>
        /// <param name="iteration">The original loop iteration.</param>
        internal void Pump(ServoBrowserSession session, string before, string after, int iteration)
        {
            Capture(before, iteration);
            try
            {
                session.Pump();
            }
            finally
            {
                Capture(after, iteration);
            }
        }

        /// <summary>Emits bounded diagnostics only when the original fixture or assertion fails.</summary>
        /// <param name="error">The original failure, which the caller rethrows unchanged.</param>
        /// <returns>The asynchronous failure-output operation.</returns>
        internal async Task WriteFailureAsync(Exception error)
        {
            CaptureTask("failure-observed");
            var completed = _evaluation?.IsCompletedSuccessfully == true;
            var result = completed ? await _evaluation! : default;
            var report = JsonSerializer.Serialize(new
            {
                Test = nameof(WindowCloseCompletesPendingChildEvaluation),
                Run = _run,
                ParentLifecycle = $"{_run}:parent",
                ChildLifecycle = $"{_run}:child",
                Framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                TargetFramework = AppContext.TargetFrameworkName,
                Process = Environment.ProcessId,
                StopwatchFrequency = Stopwatch.Frequency,
                StartedTimestamp = _started,
                Viewport = ViewportSize,
                DeviceScale = 1,
                ScaleSource = "Session constructor default; fixture does not resize.",
                ObservationScope = "Public snapshots; completion timestamps are observations. Synchronous parent close pumps internally; individual native pumps are not visible.",
                FailureType = error.GetType().FullName,
                TotalObservations = _sequence,
                TaskStateNames = Enum.GetNames<TaskStatus>(),
                First = _first,
                Transitions = _transitions,
                Last = _last,
                ResultKind = completed ? result.Kind.ToString() : null,
                ResultNumber = completed && result.Kind == ServoScriptValueKind.Number ? result.Number.ToString("R", System.Globalization.CultureInfo.InvariantCulture) : null,
                TaskFailures = GetTaskFailures(),
            });
            error.Data[FailureDataKey] = report;
            try
            {
                if (TestContext.Current is { } context)
                {
                    await context.ErrorOutputWriter.WriteLineAsync($"SERVO_POPUP_PENDING_CLOSE_TRACE {report}");
                }
            }
            catch (IOException)
            {
                error.Data[FailureDataKey] = report;
            }
            catch (ObjectDisposedException)
            {
                error.Data[FailureDataKey] = report;
            }
        }

        /// <summary>Copies the completed public task's fault types without inspecting private delivery state.</summary>
        /// <returns>The observed fault types, or null when no task fault is available.</returns>
        private string?[]? GetTaskFailures()
        {
            var failures = _evaluation?.Exception?.InnerExceptions;
            if (failures is null)
            {
                return null;
            }

            var taskFailures = new string?[failures.Count];
            for (var index = 0; index < failures.Count; ++index)
            {
                taskFailures[index] = failures[index].GetType().FullName;
            }

            return taskFailures;
        }

        /// <summary>Retains bounded observations and separately preserves the first observed state changes.</summary>
        /// <param name="phase">The observation boundary.</param>
        /// <param name="iteration">The loop iteration.</param>
        /// <param name="parentClosed">The opener state, or null after fixture cleanup.</param>
        /// <param name="childClosed">The child state, or null after fixture cleanup.</param>
        private void Record(string phase, int iteration, bool? parentClosed, bool? childClosed)
        {
            ++_sequence;
            var observation = new PendingClosureObservation(
                _sequence,
                Stopwatch.GetTimestamp(),
                phase,
                iteration,
                Environment.CurrentManagedThreadId,
                _evaluation?.Status,
                parentClosed,
                childClosed);
            if (_transitions.Count < TransitionLimit && (_previous is not { } previous ||
                previous.TaskStatus != observation.TaskStatus || previous.ParentClosed != parentClosed || previous.ChildClosed != childClosed))
            {
                _transitions.Add(observation);
            }

            _previous = observation;
            if (_first.Count < ObservationLimit)
            {
                _first.Add(observation);
            }
            else
            {
                if (_last.Count == ObservationLimit)
                {
                    _ = _last.Dequeue();
                }

                _last.Enqueue(observation);
            }
        }
    }
}
