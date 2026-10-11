// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Checks that application equality and hash observations detect direct calls.</summary>
public sealed partial class DispatcherOperationPriorityTests
{
    /// <summary>The direct calls made to each observed override.</summary>
    private const int DirectObservationCalls = 2;

    /// <summary>Direct virtual calls preserve identity and increment the observation counters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EqualityTrackingRecordsDirectCallsAndPreservesReferenceIdentity()
    {
        var dispatcher = new Dispatcher();
        var tracked = new EqualityTrackingOperation(dispatcher);
        object same = tracked;
        var other = new EqualityTrackingOperation(dispatcher);
        var equalsSelf = tracked.Equals(same);
        var equalsOther = tracked.Equals(other);
        var firstHash = tracked.GetHashCode();
        var secondHash = tracked.GetHashCode();
        var identityHash = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(tracked);

        await Assert.That(equalsSelf).IsTrue();
        await Assert.That(equalsOther).IsFalse();
        await Assert.That(firstHash).IsEqualTo(identityHash);
        await Assert.That(secondHash).IsEqualTo(identityHash);
        await Assert.That(tracked.EqualityCalls).IsEqualTo(DirectObservationCalls);
        await Assert.That(tracked.HashCalls).IsEqualTo(DirectObservationCalls);
        await Assert.That(other.EqualityCalls).IsEqualTo(0);
        await Assert.That(other.HashCalls).IsEqualTo(0);
    }
}
