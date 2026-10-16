// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Preserves observed subscriber and accepted-state authority between replacement notifications.</summary>
public sealed partial class SortDescriptionFoundationTests
{
    /// <summary>The first invocation keeps its delegate snapshot, while Add reads the changed subscriptions.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ReplacementAddUsesSubscriptionsChangedDuringRemove()
    {
        var collection = CreateReplacementCollection();
        var trace = new List<string>();
        NotifyCollectionChangedEventHandler second = (_, e) => trace.Add($"second:{e.Action}");
        NotifyCollectionChangedEventHandler added = (_, e) => trace.Add($"added:{e.Action}");
        NotifyCollectionChangedEventHandler? first = null;
        first = (_, e) =>
        {
            trace.Add($"first:{e.Action}");
            Require(e.Action == NotifyCollectionChangedAction.Remove, "The removed first handler receives only Remove.");
            ((INotifyCollectionChanged)collection).CollectionChanged -= first;
            ((INotifyCollectionChanged)collection).CollectionChanged -= second;
            ((INotifyCollectionChanged)collection).CollectionChanged += added;
        };
        ((INotifyCollectionChanged)collection).CollectionChanged += first;
        ((INotifyCollectionChanged)collection).CollectionChanged += second;
        collection[0] = new(ReplacementName, ListSortDirection.Descending);
        Require(
            trace.SequenceEqual(["first:Remove", "second:Remove", "added:Add"]),
            "The in-flight Remove reaches its original second subscriber; Add reaches only the new subscriber.");
        Require(
            collection[0] is { PropertyName: ReplacementName, IsSealed: true },
            "Subscription changes do not alter the accepted replacement.");
        return Task.CompletedTask;
    }

    /// <summary>A nested replacement wins storage while the outer Add still reports its captured accepted copy.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NestedReplacementRetainsWinnerAndOuterCapturedAdd()
    {
        var collection = CreateReplacementCollection();
        var entered = false;
        var trace = new List<string>();
        var states = new List<string?>();
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, e) =>
        {
            var payload = e.Action == NotifyCollectionChangedAction.Remove
                ? (SortDescription)e.OldItems![0]!
                : (SortDescription)e.NewItems![0]!;
            Require(payload.IsSealed && collection.Count == 2, "Every nested and outer payload is sealed without physical removal.");
            trace.Add($"{e.Action}:{payload.PropertyName}");
            states.Add(collection[0].PropertyName);
            if (entered || e.Action != NotifyCollectionChangedAction.Remove)
            {
                return;
            }

            entered = true;
            collection[0] = new(ThirdName, ListSortDirection.Ascending);
        };
        collection[0] = new(ReplacementName, ListSortDirection.Descending);
        Require(
            entered && trace.SequenceEqual([$"Remove:{CriteriaName}", $"Remove:{ReplacementName}", $"Add:{ThirdName}", $"Add:{ReplacementName}"]),
            "Nested notifications complete before the outer captured Add is published.");
        Require(
            states.SequenceEqual([ReplacementName, ThirdName, ThirdName, ThirdName]),
            "The outer Add reports its old acceptance while observing the newer nested stored value.");
        Require(
            collection[0] is { PropertyName: ThirdName, Direction: ListSortDirection.Ascending, IsSealed: true } &&
            collection[1] is { PropertyName: ThirdName, Direction: ListSortDirection.Descending, IsSealed: true },
            "The outer continuation overwrites neither the nested winner nor the unaffected item.");
        return Task.CompletedTask;
    }
}
