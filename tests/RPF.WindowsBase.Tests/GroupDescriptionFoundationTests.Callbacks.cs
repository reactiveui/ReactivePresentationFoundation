// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises entered owner callback boundaries rather than stale detached collection controls.</summary>
public sealed partial class GroupDescriptionFoundationTests
{
    /// <summary>A failed reset notification preserves the new comparer/detached alias and stops subsequent publication.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task SortResetNotificationFailurePreservesAcceptanceAndOriginalError()
    {
        AssertComparerNotificationFailure(SortsProperty, [SortsProperty]);
        return Task.CompletedTask;
    }

    /// <summary>A failed comparer notification also leaves accepted storage intact.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ComparerNotificationFailurePreservesAcceptanceAndOriginalError()
    {
        AssertComparerNotificationFailure(ComparerProperty, [SortsProperty, ComparerProperty]);
        return Task.CompletedTask;
    }

    /// <summary>Nested comparer acceptance from the reset notification is never overwritten by outer continuation.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ResetNotificationReentryPreservesInnerComparer()
    {
        var probe = new Probe();
        var old = probe.SortDescriptions;
        old.Add(new("Old", ListSortDirection.Ascending));
        var outer = new ForbiddenComparer();
        var inner = new ForbiddenComparer();
        var entered = false;
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, e) =>
        {
            if (entered || e.PropertyName != SortsProperty)
            {
                return;
            }

            entered = true;
            probe.CustomSort = inner;
        };
        probe.Published.Clear();
        probe.CustomSort = outer;
        Require(entered && ReferenceEquals(probe.CustomSort, inner), "The intended boundary was entered and the nested comparer remains accepted.");
        Require(probe.Published.SequenceEqual([SortsProperty, ComparerProperty, ComparerProperty]), "Inner and outer comparer notifications both remain observable without stale writes.");
        Require(!probe.ShouldSerializeSortDescriptions() && old.Count == 1, "The reset field stays uninitialized while the detached old list retains its item.");
        return Task.CompletedTask;
    }

    /// <summary>Nested current criteria accepted during a comparer notification survive all outer continuations.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ComparerNotificationReentryPreservesNestedCurrentCriteria()
    {
        var probe = new Probe();
        var old = probe.SortDescriptions;
        old.Add(new("Old", ListSortDirection.Ascending));
        var entered = false;
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, e) =>
        {
            if (entered || e.PropertyName != ComparerProperty)
            {
                return;
            }

            entered = true;
            probe.CustomSort = new ForbiddenComparer();
            probe.SortDescriptions.Add(new("Nested", ListSortDirection.Descending));
        };
        probe.Published.Clear();
        probe.CustomSort = new ForbiddenComparer();
        Require(entered && probe.CustomSort is null && probe.ShouldSerializeSortDescriptions(), "Nested criteria were actually accepted and cleared the nested comparer.");
        Require(
            probe.Published.SequenceEqual([SortsProperty, ComparerProperty, ComparerProperty, SortsProperty, ComparerProperty, SortsProperty]),
            "The exact entered nested notification order is preserved.");
        var current = probe.SortDescriptions;
        Require(
            !ReferenceEquals(old, current) && current[0] is { PropertyName: "Nested", IsSealed: true } && old[0].PropertyName == "Old",
            "Both current winner and detached original values survive outer continuation.");
        return Task.CompletedTask;
    }

    /// <summary>The original owner error stops later handlers while a names insertion remains accepted.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NamesOwnerErrorStopsLaterCallbacksWithoutRollingBackStorage()
    {
        var probe = new Probe();
        var names = probe.GroupNames;
        var expected = new InvalidOperationException("names owner");
        var entered = false;
        var later = 0;
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, _) =>
        {
            entered = true;
            throw expected;
        };
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, _) => later++;
        names.CollectionChanged += (_, _) => later++;
        var payload = new object();
        var caught = Expect<InvalidOperationException>(() => names.Add(payload));
        Require(entered && ReferenceEquals(caught, expected) && later == 0, "The real owner callback entered and its original error stops later publication.");
        Require(names.Count == 1 && ReferenceEquals(names[0], payload) && probe.ShouldSerializeGroupNames(), "The accepted name remains stored and serializable.");
        return Task.CompletedTask;
    }

    /// <summary>Explicit removal reaches an overridable accessor whose nested accepted state remains authoritative.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Maintainability", "CA1508", Justification = "The virtual removal accessor reenters the event path before the captured count is asserted.")]
    public Task VirtualRemoveAccessorReentryDoesNotRestoreRemovedSubscriber()
    {
        var probe = new Probe();
        var comparer = new ForbiddenComparer();
        var calls = 0;
        PropertyChangedEventHandler handler = (_, _) => calls++;
        var route = (INotifyPropertyChanged)probe;
        route.PropertyChanged += handler;
        probe.AfterRemove = () => probe.CustomSort = comparer;
        route.PropertyChanged -= handler;
        Require(probe.RemoveCalls == 1 && calls == 0, "Removal happened before its accessor reentry and remains effective.");
        Require(ReferenceEquals(probe.CustomSort, comparer) && probe.Published.SequenceEqual([ComparerProperty]), "The nested accepted comparer survives the interface wrapper's return.");
        return Task.CompletedTask;
    }

    /// <summary>Checks both observed owner throwing boundaries without invoking the getter from inside the callback.</summary>
    /// <param name="target">The actual notification whose subscriber throws.</param>
    /// <param name="expectedNames">The expected prefix before the original error stops publication.</param>
    private static void AssertComparerNotificationFailure(string target, string[] expectedNames)
    {
        var probe = new Probe();
        var old = probe.SortDescriptions;
        old.Add(new("Old", ListSortDirection.Ascending));
        var comparer = new ForbiddenComparer();
        var expected = new InvalidOperationException(target);
        var entered = false;
        PropertyChangedEventHandler handler = (_, e) =>
        {
            Require(ReferenceEquals(probe.CustomSort, comparer) && !probe.ShouldSerializeSortDescriptions(), "Accepted comparer and reset state precede both notifications.");
            if (e.PropertyName != target)
            {
                return;
            }

            entered = true;
            throw expected;
        };
        ((INotifyPropertyChanged)probe).PropertyChanged += handler;
        probe.Published.Clear();
        var caught = Expect<InvalidOperationException>(() => probe.CustomSort = comparer);
        ((INotifyPropertyChanged)probe).PropertyChanged -= handler;
        Require(
            entered && ReferenceEquals(caught, expected) && probe.Published.SequenceEqual(expectedNames),
            "The intended owner boundary entered, preserving exact original error and notification prefix.");
        var current = probe.SortDescriptions;
        Require(
            !ReferenceEquals(old, current) && current.Count == 0 && old[0] is { PropertyName: "Old", IsSealed: true },
            "The failed callback does not restore the detached association or clear its old values.");
    }
}
