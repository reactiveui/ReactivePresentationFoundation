// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies that the dispatcher raises <see cref="ComponentDispatcher.ThreadIdle"/> when it runs out of work.</summary>
public sealed class ComponentDispatcherIdleTests
{
    /// <summary>The time, in milliseconds, after which the timer of a frame test ends the frame.</summary>
    private const int FrameTimeout = 30;

    /// <summary>The number of idle events that two pumps with work between them raise.</summary>
    private const int TwoIdlePeriods = 2;

    /// <summary>Draining the queue raises the idle event after the hooks report that the dispatcher is inactive.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrainingTheQueueRaisesThreadIdleAfterTheInactiveHook()
    {
        var outcome = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var trace = new List<string>();
            var dispatcher = Dispatcher.CurrentDispatcher;
            dispatcher.Hooks.DispatcherInactive += (_, _) => trace.Add("inactive");
            ComponentDispatcher.ThreadIdle += (_, _) => trace.Add(ComponentDispatcherParityHelpers.IdleToken);
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() => trace.Add("work")));

            dispatcher.Pump();

            return string.Join(',', trace);
        });

        await Assert.That(outcome).IsEqualTo("work,inactive,idle");
    }

    /// <summary>A pump that has no work raises the idle event once and not again until work ran.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdleIsRaisedOncePerIdlePeriod()
    {
        var (first, second, third) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var idle = 0;
            var dispatcher = Dispatcher.CurrentDispatcher;
            ComponentDispatcher.ThreadIdle += (_, _) => idle++;

            dispatcher.Pump();
            var afterFirst = idle;
            dispatcher.Pump();
            var afterSecond = idle;
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(static () => { }));
            dispatcher.Pump();

            return (afterFirst, afterSecond, idle);
        });

        await Assert.That(first).IsEqualTo(1);
        await Assert.That(second).IsEqualTo(1);
        await Assert.That(third).IsEqualTo(TwoIdlePeriods);
    }

    /// <summary>A frame that waits for a timer raises the idle event while it waits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameThatWaitsRaisesThreadIdle()
    {
        var idle = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var count = 0;
            var dispatcher = Dispatcher.CurrentDispatcher;
            var frame = new DispatcherFrame();
            ComponentDispatcher.ThreadIdle += (_, _) => count++;
            var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(FrameTimeout), DispatcherPriority.Normal, (_, _) => frame.Continue = false, dispatcher);
            timer.Start();

            Dispatcher.PushFrame(frame);

            return count;
        });

        await Assert.That(idle).IsGreaterThan(0);
    }
}
