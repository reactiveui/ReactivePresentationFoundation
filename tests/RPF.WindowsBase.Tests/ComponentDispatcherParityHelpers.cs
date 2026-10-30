// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Interop;

namespace RPF.WindowsBase.Tests;

/// <summary>Runs ComponentDispatcher probes on dedicated threads so thread-static state cannot leak between tests.</summary>
internal static class ComponentDispatcherParityHelpers
{
    /// <summary>The finite deadline, in seconds, for a dedicated probe thread.</summary>
    internal const int JoinSeconds = 10;

    /// <summary>The trace token recorded when a modal entry starts.</summary>
    internal const string EnterToken = "enter";

    /// <summary>The trace token recorded when the last modal entry ends.</summary>
    internal const string LeaveToken = "leave";

    /// <summary>The trace token recorded when the thread is idle.</summary>
    internal const string IdleToken = "idle";

    /// <summary>A Windows WM_KEYDOWN message identifier used as the initial message value.</summary>
    internal const int KeyDownMessage = 0x0100;

    /// <summary>A replacement message identifier written by mutating subscribers.</summary>
    internal const int MutatedMessage = 0x0200;

    /// <summary>The text of the exception thrown by failing subscribers.</summary>
    internal const string FailureText = "subscriber failure";

    /// <summary>Runs a probe on a new thread and returns its result or rethrows its failure.</summary>
    /// <typeparam name="T">The probe result type.</typeparam>
    /// <param name="probe">The work to run on the dedicated thread.</param>
    /// <returns>The value produced by the probe.</returns>
    internal static T RunOnThread<T>(Func<T> probe)
    {
        var outcome = new ProbeOutcome<T>(probe);
        var thread = new Thread(outcome.Run);
        thread.Start();
        return thread.Join(TimeSpan.FromSeconds(JoinSeconds))
            ? outcome.Result()
            : throw new TimeoutException("The ComponentDispatcher probe thread did not complete.");
    }

    /// <summary>Runs a probe on a new thread and rethrows its failure.</summary>
    /// <param name="probe">The work to run on the dedicated thread.</param>
    internal static void RunOnThread(Action probe) => RunOnThread(() =>
    {
        probe();
        return true;
    });

    /// <summary>Creates a first-chance subscriber that records its label and the state it observed.</summary>
    /// <param name="trace">The trace that receives the record.</param>
    /// <param name="label">The label recorded for the subscriber.</param>
    /// <returns>The subscriber.</returns>
    internal static ThreadMessageEventHandler Observe(List<string> trace, string label) =>
        (ref MSG msg, ref bool handled) => trace.Add($"{label}:{msg.message}:{handled}");

    /// <summary>Creates a subscriber that records its label and then marks the message handled.</summary>
    /// <param name="trace">The trace that receives the record.</param>
    /// <param name="label">The label recorded for the subscriber.</param>
    /// <returns>The subscriber.</returns>
    internal static ThreadMessageEventHandler Handle(List<string> trace, string label) =>
        (ref MSG msg, ref bool handled) =>
        {
            trace.Add($"{label}:{msg.message}:{handled}");
            handled = true;
        };

    /// <summary>Creates a subscriber that replaces the message identifier and then records its label.</summary>
    /// <param name="trace">The trace that receives the record.</param>
    /// <param name="label">The label recorded for the subscriber.</param>
    /// <param name="message">The replacement message identifier.</param>
    /// <returns>The subscriber.</returns>
    internal static ThreadMessageEventHandler Mutate(List<string> trace, string label, int message) =>
        (ref MSG msg, ref bool handled) =>
        {
            msg.message = message;
            trace.Add($"{label}:{msg.message}:{handled}");
        };

    /// <summary>Creates a subscriber that throws <see cref="InvalidOperationException"/>.</summary>
    /// <returns>The failing subscriber.</returns>
    internal static ThreadMessageEventHandler Fail() =>
        static (ref MSG msg, ref bool handled) => throw new InvalidOperationException($"{FailureText}:{msg.message}:{handled}");

    /// <summary>Creates a modal-edge subscriber that records its token.</summary>
    /// <param name="trace">The trace that receives the record.</param>
    /// <param name="token">The token to record.</param>
    /// <returns>The subscriber.</returns>
    internal static EventHandler Record(List<string> trace, string token) => (_, _) => trace.Add(token);

    /// <summary>Holds a probe's result or failure across the thread boundary.</summary>
    /// <typeparam name="T">The probe result type.</typeparam>
    /// <param name="probe">The work to run on the dedicated thread.</param>
    private sealed class ProbeOutcome<T>(Func<T> probe)
    {
        /// <summary>The value produced by the probe.</summary>
        private T? _value;

        /// <summary>The failure raised by the probe, captured for rethrow on the calling thread.</summary>
        private ExceptionDispatchInfo? _failure;

        /// <summary>Runs the probe and records either its value or its failure.</summary>
        internal void Run()
        {
            try
            {
                _value = probe();
            }
            catch (Exception exception)
            {
                _failure = ExceptionDispatchInfo.Capture(exception);
            }
        }

        /// <summary>Returns the probe value or rethrows its failure.</summary>
        /// <returns>The value produced by the probe.</returns>
        internal T Result()
        {
            _failure?.Throw();
            return _value!;
        }
    }
}
