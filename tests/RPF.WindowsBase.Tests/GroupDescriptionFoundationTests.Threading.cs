// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises independent physical workers and synchronized transfer without promising concurrent shared mutation.</summary>
public sealed partial class GroupDescriptionFoundationTests
{
    /// <summary>Independent instances and their event routes do not acquire dispatcher affinity.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task IndependentPhysicalWorkersKeepTheirOwnGroupingState()
    {
        var firstState = new PhysicalState("First");
        var secondState = new PhysicalState("Second");
        var first = new Thread(() => ExerciseWorker(firstState)) { IsBackground = true };
        var second = new Thread(() => ExerciseWorker(secondState)) { IsBackground = true };
        first.Start();
        second.Start();
        var firstJoined = first.Join(TimeSpan.FromSeconds(WorkerSeconds));
        var secondJoined = second.Join(TimeSpan.FromSeconds(WorkerSeconds));
        Require(
            firstJoined && secondJoined && firstState.Failure is null && secondState.Failure is null,
            "Both real background workers complete within their bounds without product affinity errors.");
        Require(
            firstState.Id != secondState.Id && firstState.Id != Environment.CurrentManagedThreadId && secondState.Id != Environment.CurrentManagedThreadId,
            "Distinct physical threads exercised independent instances.");
        Require(firstState.Valid && secondState.Valid, "Each owner retains only its own accepted name/criteria and synchronous event thread.");
        return Task.CompletedTask;
    }

    /// <summary>A real Join establishes visibility before another thread continues ordinary description changes.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task JoinedDescriptionHandoffContinuesWithoutDispatcherRestriction()
    {
        Probe? description = null;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                description = new();
                description.GroupNames.Add("Worker");
                description.SortDescriptions.Add(new("Worker", ListSortDirection.Ascending));
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        worker.Start();
        Require(worker.Join(TimeSpan.FromSeconds(WorkerSeconds)), "The producing physical worker reaches a finite synchronization boundary.");
        Require(failure is null && description is not null, "The original setup succeeded and published its owner.");
        var transferred = description!;
        transferred.GroupNames.Add("Receiver");
        transferred.SortDescriptions.Add(new("Receiver", ListSortDirection.Descending));
        Require(transferred.GroupNames.Count == 2 && transferred.SortDescriptions.Count == 2, "The joined receiver continues both real mutable collections.");
        Require(transferred.ShouldSerializeGroupNames() && transferred.ShouldSerializeSortDescriptions(), "The transferred accepted state remains serializable.");
        return Task.CompletedTask;
    }

    /// <summary>Mutates a description owned by exactly one worker.</summary>
    /// <param name="state">The synchronized scalar result channel.</param>
    private static void ExerciseWorker(PhysicalState state)
    {
        try
        {
            state.Id = Environment.CurrentManagedThreadId;
            var probe = new Probe();
            var callbackThread = true;
            ((INotifyPropertyChanged)probe).PropertyChanged += (_, _) => callbackThread &= Environment.CurrentManagedThreadId == state.Id;
            probe.GroupNames.Add(state.Name);
            probe.CustomSort = new ForbiddenComparer();
            probe.SortDescriptions.Add(new(state.Name, ListSortDirection.Ascending));
            state.Valid = callbackThread && probe.GroupNames.Count == 1 &&
                probe.SortDescriptions[0] is { IsSealed: true } value && value.PropertyName == state.Name && probe.CustomSort is null;
        }
        catch (Exception error)
        {
            state.Failure = error;
        }
    }

    /// <summary>Contains only one worker's result values read after Join.</summary>
    /// <param name="name">Its independently accepted criteria.</param>
    private sealed class PhysicalState(string name)
    {
        /// <summary>Gets the worker's own input.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the actual physical managed thread ID.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets whether actual accepted state and callback affinity matched this worker.</summary>
        public bool Valid { get; set; }

        /// <summary>Gets or sets its original setup/runtime error.</summary>
        public Exception? Failure { get; set; }
    }
}
