// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Uses physical workers with explicit synchronization rather than promising concurrent shared mutation.</summary>
public sealed partial class SortDescriptionFoundationTests
{
    /// <summary>The finite deadline for background workers.</summary>
    private const int WorkerSeconds = 10;

    /// <summary>The bounded number of local collection transitions.</summary>
    private const int ThreadIterations = 32;

    /// <summary>Each iteration accepts one insertion and one clear.</summary>
    private const int MutationsPerIteration = 2;

    /// <summary>Independent collections do not acquire dispatcher affinity on their creating worker.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task IndependentPhysicalThreadsRetainIndependentCollectionState()
    {
        var firstState = new ThreadState("First");
        var secondState = new ThreadState("Second");
        var first = new Thread(() => ExerciseLocalCollection(firstState)) { IsBackground = true };
        var second = new Thread(() => ExerciseLocalCollection(secondState)) { IsBackground = true };
        first.Start();
        second.Start();
        var firstJoined = first.Join(TimeSpan.FromSeconds(WorkerSeconds));
        var secondJoined = second.Join(TimeSpan.FromSeconds(WorkerSeconds));
        Require(
            firstJoined && secondJoined,
            "Both independent physical workers finish within their deadlines.");
        Require(
            firstState.Failure is null && secondState.Failure is null,
            "Neither collection requires dispatcher ownership.");
        Require(
            firstState.Id != secondState.Id && firstState.Id != Environment.CurrentManagedThreadId && secondState.Id != Environment.CurrentManagedThreadId,
            "Distinct physical threads exercised both collections.");
        Require(
            firstState.Callbacks == ThreadIterations * MutationsPerIteration && secondState.Callbacks == ThreadIterations * MutationsPerIteration,
            "Each instance published only its own accepted mutations.");
        return Task.CompletedTask;
    }

    /// <summary>Join establishes visibility before a different thread continues ordinary mutation.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task JoinedCollectionHandoffHasNoDispatcherRestriction()
    {
        SortDescriptionCollection? collection = null;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                collection = new SortDescriptionCollection { new("Worker", ListSortDirection.Ascending) };
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        worker.Start();
        Require(
            worker.Join(TimeSpan.FromSeconds(WorkerSeconds)),
            "The producing worker reaches a finite synchronization boundary.");
        Require(
            failure is null && collection is { Count: 1 },
            "The collection and accepted first value survived the joined transfer.");
        collection!.Add(new("Receiver", ListSortDirection.Descending));
        Require(
            collection.Count == 2 && collection[0].IsSealed && collection[1].IsSealed,
            "The receiving thread may continue mutation after synchronization.");
        return Task.CompletedTask;
    }

    /// <summary>Exercises only state privately owned by one worker.</summary>
    /// <param name="state">The result channel read after Join.</param>
    private static void ExerciseLocalCollection(ThreadState state)
    {
        try
        {
            state.Id = Environment.CurrentManagedThreadId;
            var collection = new SortDescriptionCollection();
            ((INotifyCollectionChanged)collection).CollectionChanged += (_, _) => state.Callbacks++;
            for (var index = 0; index < ThreadIterations; index++)
            {
                collection.Add(new(state.Name, ListSortDirection.Ascending));
                Require(
                    collection[0].IsSealed && collection[0].PropertyName == state.Name,
                    "This worker's stored copy has only its own criteria.");
                collection.Clear();
            }
        }
        catch (Exception error)
        {
            state.Failure = error;
        }
    }

    /// <summary>Transfers scalar observations only across a Join boundary.</summary>
    /// <param name="name">The criteria owned by this worker.</param>
    private sealed class ThreadState(string name)
    {
        /// <summary>Gets the worker's independent criteria.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets its actual managed thread identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the callback count.</summary>
        public int Callbacks { get; set; }

        /// <summary>Gets or sets the original worker exception.</summary>
        public Exception? Failure { get; set; }
    }
}
