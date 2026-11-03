// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Runs timing scenarios on an isolated dispatcher whose time is advanced by hand.</summary>
internal static class ManualDispatcher
{
    /// <summary>Runs a scenario on an isolated dispatcher thread with manual time.</summary>
    /// <param name="action">The owner-thread scenario.</param>
    internal static void Run(Action<ManualTime, Dispatcher> action)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            var time = new ManualTime();
            var dispatcher = new Dispatcher(time);
            typeof(Dispatcher).GetField("_current", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, dispatcher);
            try
            {
                action(time, dispatcher);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                dispatcher.InvokeShutdown();
            }
        });
        thread.Start();
        thread.Join();
        failure?.Throw();
    }

    /// <summary>Advances manual time and drains the dispatcher.</summary>
    /// <param name="time">The manual time source.</param>
    /// <param name="dispatcher">The dispatcher to drain.</param>
    /// <param name="milliseconds">The virtual time to advance.</param>
    internal static void Advance(ManualTime time, Dispatcher dispatcher, int milliseconds)
    {
        time.Advance(TimeSpan.FromMilliseconds(milliseconds));
        dispatcher.Pump();
    }

    /// <summary>Provides manually advanced monotonic time for a dispatcher.</summary>
    internal sealed class ManualTime : TimeProvider
    {
        /// <summary>Stores manually advanced monotonic test time.</summary>
        private long _ticks;

        /// <summary>Gets the manual timestamp frequency.</summary>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <summary>Reads manually advanced monotonic time.</summary>
        /// <returns>The current manual timestamp in ticks.</returns>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances the manual time.</summary>
        /// <param name="elapsed">The virtual time to advance.</param>
        internal void Advance(TimeSpan elapsed) => _ticks += elapsed.Ticks;
    }
}
