// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks that native event floods cannot monopolize a pump pass.</summary>
public sealed class BoundedNativeEventPumpTests
{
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
