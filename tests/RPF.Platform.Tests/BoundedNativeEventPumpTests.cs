// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks that native event floods cannot monopolize a pump pass.</summary>
public sealed class BoundedNativeEventPumpTests
{
    /// <summary>The number of events processed across two passes.</summary>
    private const int TwoEvents = 2;

    /// <summary>A sheet stopping during one event prevents another event from being dequeued.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StopScopeEndsBurstAndRestoresOrdinaryPumping()
    {
        const int Limit = 64;
        var stopped = false;
        var processed = 0;
        bool Process()
        {
            processed++;
            stopped = true;
            return true;
        }

        using (BoundedNativeEventPump.EnterStopScope(() => stopped))
        {
            BoundedNativeEventPump.Drain(Process, Limit);
            BoundedNativeEventPump.Drain(Process, Limit);
        }

        await Assert.That(processed).IsEqualTo(1);
        BoundedNativeEventPump.Drain(Process, 1);
        await Assert.That(processed).IsEqualTo(TwoEvents);
    }

    /// <summary>A nested dialog temporarily replaces the outer stop condition and restores it afterward.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedScopeRestoresOuterCondition()
    {
        var processed = 0;
        bool Process()
        {
            processed++;
            return true;
        }

        using (BoundedNativeEventPump.EnterStopScope(static () => true))
        {
            BoundedNativeEventPump.Drain(Process, 1);
            using (BoundedNativeEventPump.EnterStopScope(static () => false))
            {
                BoundedNativeEventPump.Drain(Process, 1);
            }

            BoundedNativeEventPump.Drain(Process, 1);
        }

        await Assert.That(processed).IsEqualTo(1);
        BoundedNativeEventPump.Drain(Process, 1);
        await Assert.That(processed).IsEqualTo(TwoEvents);
    }

    /// <summary>A stop scope does not suppress a different thread's event pump.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StopScopeIsThreadLocal()
    {
        var processed = 0;
        using (BoundedNativeEventPump.EnterStopScope(static () => true))
        {
            bool Process()
            {
                processed++;
                return true;
            }

            var thread = new Thread(() => BoundedNativeEventPump.Drain(Process, 1));
            thread.Start();
            thread.Join();
        }

        await Assert.That(processed).IsEqualTo(1);
    }

    /// <summary>A failing stop condition propagates and its scope is still restored.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailureUnwindsStopScope()
    {
        var expected = new InvalidOperationException("callback failure");
        Exception? observed = null;
        var processed = 0;
        bool Process()
        {
            processed++;
            return true;
        }

        try
        {
            using var scope = BoundedNativeEventPump.EnterStopScope(() => throw expected);
            BoundedNativeEventPump.Drain(Process, 1);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        BoundedNativeEventPump.Drain(Process, 1);
        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(processed).IsEqualTo(1);
    }

    /// <summary>Continuous input yields after the limit and resumes on the next pass.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContinuousInputYieldsBetweenPasses()
    {
        const int Limit = 64;
        var processed = 0;
        bool Process()
        {
            processed++;
            return true;
        }

        BoundedNativeEventPump.Drain(Process, Limit);
        await Assert.That(processed).IsEqualTo(Limit);
        BoundedNativeEventPump.Drain(Process, Limit);
        await Assert.That(processed).IsEqualTo(Limit + Limit);
    }

    /// <summary>An empty queue ends a pass without consuming its remaining budget.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyQueueEndsPass()
    {
        const int Available = 3;
        const int Limit = 64;
        var calls = 0;
        bool Process()
        {
            calls++;
            return calls <= Available;
        }

        BoundedNativeEventPump.Drain(Process, Limit);
        await Assert.That(calls).IsEqualTo(Available + 1);
    }
}
