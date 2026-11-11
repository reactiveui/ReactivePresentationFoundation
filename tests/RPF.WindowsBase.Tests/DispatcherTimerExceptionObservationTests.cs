// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks lifetime and exception routing for private timer operations.</summary>
public sealed class DispatcherTimerExceptionObservationTests
{
    /// <summary>A handled tick failure is not reported again when the private operation is collected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandledTickDoesNotRaiseUnobservedTaskException()
    {
        var expected = new InvalidOperationException("timer failure");
        var unobserved = false;
        EventHandler<UnobservedTaskExceptionEventArgs> handler = (_, args) =>
        {
            if (!args.Exception.InnerExceptions.Contains(expected))
            {
                return;
            }

            unobserved = true;
            args.SetObserved();
        };
        TaskScheduler.UnobservedTaskException += handler;
        try
        {
            var (task, routed) = RunFailingTick(expected);
            DispatcherOperationLifetimeTests.CollectCallbacks();
            await Assert.That(task.IsAlive).IsFalse();
            await Assert.That(routed).IsEqualTo(1);
            await Assert.That(unobserved).IsFalse();
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= handler;
        }
    }

    /// <summary>Runs a timer failure and returns only a weak reference to its task.</summary>
    /// <param name="expected">The exception to route.</param>
    /// <returns>The private task and dispatcher notification count.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Task, int Routed) RunFailingTick(Exception expected)
    {
        var clock = new ManualTime();
        var dispatcher = new Dispatcher(clock);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = TimeSpan.FromTicks(1) };
        var routed = 0;
        dispatcher.UnhandledException += (_, args) =>
        {
            if (!ReferenceEquals(args.Exception, expected))
            {
                return;
            }

            routed++;
            args.Handled = true;
        };
        timer.Tick += (_, _) => throw expected;
        timer.Start();
        clock.Advance();
        timer.Pump(clock.GetTimestamp());
        var operation = (DispatcherOperation)typeof(DispatcherTimer).GetField("_pending", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(timer)!;
        var task = new WeakReference(operation.Task);
        dispatcher.Pump();
        timer.Stop();
        dispatcher.InvokeShutdown();
        return (task, routed);
    }

    /// <summary>Supplies deterministic timer time.</summary>
    private sealed class ManualTime : TimeProvider
    {
        /// <summary>Gets the time units per second.</summary>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <summary>Gets or sets elapsed ticks.</summary>
        private long Current { get; set; }

        /// <summary>Gets the current time.</summary>
        /// <returns>The elapsed ticks.</returns>
        public override long GetTimestamp() => Current;

        /// <summary>Advances the clock.</summary>
        internal void Advance() => Current = 1;
    }
}
