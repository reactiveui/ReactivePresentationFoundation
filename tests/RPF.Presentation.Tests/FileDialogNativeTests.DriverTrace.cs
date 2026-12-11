// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Keeps one driver's tick state and optional diagnostic output together.</summary>
    /// <param name="step">The native automation step.</param>
    /// <param name="maximumTicks">The existing automation limit.</param>
    /// <param name="caller">The invoking scenario.</param>
    private sealed class NativeDriveState(Action<nint, bool, int> step, int maximumTicks, string caller)
    {
        /// <summary>The diagnostic sampling interval.</summary>
        private const int TraceTickInterval = 20;

        /// <summary>The optional diagnostic destination.</summary>
        private readonly string? _tracePath = Environment.GetEnvironmentVariable("RPF_NATIVE_TRACE");

        /// <summary>The identifier separating nested driver invocations.</summary>
        private readonly Guid _traceId = Guid.NewGuid();

        /// <summary>The number of completed native dispatch entries.</summary>
        private int _ticks;

        /// <summary>Whether a native tick is still executing.</summary>
        private bool _inFlight;

        /// <summary>Dispatches one existing automation tick.</summary>
        public void Tick()
        {
            if (_inFlight)
            {
                return;
            }

            _inFlight = true;
            try
            {
                var traceTick = _ticks == 0 || (_ticks + 1) % TraceTickInterval == 0;
                TraceTick("dispatch-before", traceTick);
                var owner = Backend.GetField("_gtkThread", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null);
                if (ReferenceEquals(owner, Thread.CurrentThread))
                {
                    _ = RunStep(traceTick);
                }
                else
                {
                    _ = RunOnGtkWorker(() => RunStep(traceTick));
                }

                TraceTick("dispatch-after", traceTick);
            }
            finally
            {
                _inFlight = false;
            }
        }

        /// <summary>Writes one diagnostic milestone when explicitly enabled.</summary>
        /// <param name="phase">The observed phase.</param>
        public void Trace(string phase)
        {
            if (string.IsNullOrEmpty(_tracePath))
            {
                return;
            }

            var prefix = FormattableString.Invariant($"{TimeProvider.System.GetUtcNow():O} thread={Environment.CurrentManagedThreadId} drive={_traceId}");
            var detail = string.Create(CultureInfo.InvariantCulture, $" caller={caller} tick={_ticks} {phase}{Environment.NewLine}");
            File.AppendAllText(_tracePath, prefix + detail);
        }

        /// <summary>Executes an automation step on GTK's owner thread.</summary>
        /// <param name="traceTick">Whether to sample this tick.</param>
        /// <returns>Whether the native operation completed.</returns>
        private bool RunStep(bool traceTick)
        {
            _ticks++;
            TraceTick("gtk-enter", traceTick);
            if (_ticks > maximumTicks)
            {
                throw new TimeoutException("Native file-dialog automation timed out.");
            }

            var windows = NativeMethods.Windows();
            try
            {
                var window = FindWindow(windows, message: true);
                var message = window != 0;
                window = message ? window : FindWindow(windows, message: false);
                if (window != 0)
                {
                    TraceTick("step-before", traceTick);
                    step(window, message, _ticks);
                    TraceTick("step-after", traceTick);
                }
            }
            finally
            {
                NativeMethods.FreeWindows(windows);
            }

            return true;
        }

        /// <summary>Writes only sampled tick diagnostics.</summary>
        /// <param name="phase">The observed phase.</param>
        /// <param name="enabled">Whether this tick is sampled.</param>
        private void TraceTick(string phase, bool enabled)
        {
            if (!enabled)
            {
                return;
            }

            Trace(phase);
        }
    }
}
