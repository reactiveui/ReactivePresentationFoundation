// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises physical-thread ownership without promising unsynchronized shared writes.</summary>
public sealed partial class CurrentChangingEventArgsTests
{
    /// <summary>The finite background-worker deadline.</summary>
    private const int JoinSeconds = 10;

    /// <summary>The number of independent cancellation transitions.</summary>
    private const int CancellationIterations = 1_000;

    /// <summary>Independent events work on two actual threads without dispatcher affinity or shared state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IndependentThreadsUseIndependentCancellationState()
    {
        List<(bool Condition, string Message)> observations = [];
        List<(bool Condition, string Message)> firstObservations = [];
        List<(bool Condition, string Message)> secondObservations = [];
        Exception? firstFailure = null;
        Exception? secondFailure = null;
        var firstId = 0;
        var secondId = 0;
        var first = new Thread(() =>
        {
            try
            {
                firstId = Environment.CurrentManagedThreadId;
                ExerciseThreadLocalArguments(firstObservations);
            }
            catch (Exception error)
            {
                firstFailure = error;
            }
        }) { IsBackground = true };
        var second = new Thread(() =>
        {
            try
            {
                secondId = Environment.CurrentManagedThreadId;
                ExerciseThreadLocalArguments(secondObservations);
            }
            catch (Exception error)
            {
                secondFailure = error;
            }
        }) { IsBackground = true };
        first.Start();
        second.Start();
        var firstJoined = first.Join(TimeSpan.FromSeconds(JoinSeconds));
        var secondJoined = second.Join(TimeSpan.FromSeconds(JoinSeconds));
        observations.Add((firstJoined && secondJoined, "Both background workers finish within their deadlines."));
        observations.Add((firstFailure is null && secondFailure is null, "Independent event state has no dispatcher requirement."));
        observations.Add((
            firstId != secondId && firstId != Environment.CurrentManagedThreadId && secondId != Environment.CurrentManagedThreadId,
            "Two distinct physical workers exercised the contract."));
        if (firstJoined)
        {
            observations.AddRange(firstObservations);
        }

        if (secondJoined)
        {
            observations.AddRange(secondObservations);
        }

        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Join provides an explicit synchronization boundary for handing mutable state between threads.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SynchronizedThreadHandoffRetainsCancellation()
    {
        List<(bool Condition, string Message)> observations = [];
        var value = new CurrentChangingEventArgs();
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                value.Cancel = true;
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        worker.Start();
        observations.Add((worker.Join(TimeSpan.FromSeconds(JoinSeconds)), "The handoff worker must finish within its deadline."));
        observations.Add((failure is null && value.Cancel && value.IsCancelable, "The joined write is visible without dispatcher ownership."));
        value.Cancel = false;
        observations.Add((!value.Cancel, "The receiving thread may clear cancellation after the synchronized handoff."));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Uses only instances owned by the calling worker.</summary>
    /// <param name="observations">The synchronous worker observations.</param>
    private static void ExerciseThreadLocalArguments(List<(bool Condition, string Message)> observations)
    {
        var mutable = new CurrentChangingEventArgs();
        var fixedValue = new CurrentChangingEventArgs(false);
        for (var index = 0; index < CancellationIterations; index++)
        {
            mutable.Cancel = true;
            observations.Add((mutable.Cancel, "A local cancellation is retained."));
            mutable.Cancel = false;
            fixedValue.Cancel = false;
            observations.Add((!mutable.Cancel && mutable.IsCancelable && !fixedValue.Cancel && !fixedValue.IsCancelable, "Independent instances preserve separate capability and state."));
        }
    }
}
