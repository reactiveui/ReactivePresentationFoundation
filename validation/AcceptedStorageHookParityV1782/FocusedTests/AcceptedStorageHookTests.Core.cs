// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Core;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the real Core storage boundary independently of dependency-property publication.</summary>
public sealed partial class AcceptedStorageHookTests
{
    /// <summary>Retains public unhooked equality, local-value and clear behavior.</summary>
    [Test]
    public void UnregisteredStorePreservesPublicSemantics()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("Value", 0);
        var changes = new List<(int Previous, int Current)>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(
            change => changes.Add((change.OldValue, change.NewValue))));
        store.ClearValue(property);
        store.SetValue(property, 0);
        Check(store.HasLocalValue(property), "An equal default assignment still creates local storage.");
        store.ClearValue(property);
        store.ClearValue(property);
        store.SetValue(property, 1);
        store.SetValue(property, 1);
        store.ClearValue(property);
        Check(changes.SequenceEqual([(0, 1), (1, 0)]), "Public equal-write and clear observer behavior changed.");
    }

    /// <summary>Certifies actual writes and removals before subscribers, including equal assignments.</summary>
    [Test]
    public void StoreCertifiesEveryAcceptedWriteBeforeDelivery()
    {
        var accepted = new List<Acceptance>();
        var store = CreateStore((key, oldValue, newValue) => accepted.Add(new(key, oldValue, newValue)));
        var property = new ReactiveProperty<int>("Value", 0);
        var notifications = 0;
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(change =>
        {
            notifications++;
            var last = accepted[^1];
            Check(ReferenceEquals(last.Storage, property) && Equals(last.Current, change.NewValue), "Delivery preceded acceptance.");
            Check(store.GetValue(property) == change.NewValue, "Accepted storage must already be readable.");
        }));
        Check(accepted.Count == 0, "Construction or subscription must not fabricate acceptance.");
        store.ClearValue(property);
        Check(accepted.Count == 0, "Absent clear must not certify a write.");
        store.SetValue(property, 0);
        store.SetValue(property, 1);
        store.SetValue(property, 1);
        store.ClearValue(property);
        store.ClearValue(property);
        Check(accepted.Count == 4 && notifications == 2, "Equal writes certify storage without creating public changes.");
        Check(accepted.Select(item => (item.Previous, item.Current)).SequenceEqual(new (object?, object?)[] { (0, 0), (0, 1), (1, 1), (1, 0) }), "Certificates must report actual replaced storage values.");
    }

    /// <summary>Removing an explicitly stored default certifies removal without an effective change.</summary>
    [Test]
    public void HookedEqualDefaultRemovalCertifiesStorageWithoutNotification()
    {
        var accepted = new List<Acceptance>();
        var store = CreateStore((key, oldValue, newValue) => accepted.Add(new(key, oldValue, newValue)));
        var property = new ReactiveProperty<int>("Value", 0);
        var notifications = 0;
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(_ => notifications++));
        store.SetValue(property, 0);
        Check(store.HasLocalValue(property) && accepted.Count == 1, "The default must be explicitly stored before testing removal.");
        accepted.Clear();
        store.ClearValue(property);
        Check(!store.HasLocalValue(property) && store.GetValue(property) == 0, "Clear must remove local storage while retaining the effective default.");
        Check(accepted.Count == 1 && ReferenceEquals(accepted[0].Storage, property), "Equal-default removal must certify exactly once with the exact key.");
        Check(Equals(accepted[0].Previous, 0) && Equals(accepted[0].Current, 0), "Equal-default removal must report the actual equal values.");
        Check(notifications == 0, "Equal-default assignment and removal must not invent effective changes.");
        store.ClearValue(property);
        Check(accepted.Count == 1 && notifications == 0, "A second absent clear must add neither a certificate nor a notification.");
    }

    /// <summary>Rejects failed validation and thread/null access without acceptance; committed remains false.</summary>
    [Test]
    public void RejectedStoreWritesHaveNoCertificate()
    {
        var accepted = new List<Acceptance>();
        var store = CreateStore((key, oldValue, newValue) => accepted.Add(new(key, oldValue, newValue)));
        var property = new ReactiveProperty<int>("Value", 0, static value => value >= 0);
        var write = BindWrite<int>(store);
        var committed = true;
        Check(Capture(() => write(property, -1, ref committed)) is ArgumentException && !committed, "Rejected validation cannot certify storage.");
        committed = true;
        Check(Capture(() => write(null!, 1, ref committed)) is ArgumentNullException && !committed, "Null keys cannot certify storage.");
        Exception? foreign = null;
        committed = true;
        var thread = new Thread(() => foreign = Capture(() => write(property, 1, ref committed)));
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(5)), "Foreign access check did not complete.");
        Check(foreign is InvalidOperationException && !committed && accepted.Count == 0, "Foreign access must precede acceptance.");
        write(property, 1, ref committed);
        Check(committed && accepted.Count == 1, "The first valid write must certify once.");
    }

    /// <summary>Reentrant validators cannot make the certificate report a stale previous value.</summary>
    [Test]
    public void ValidationReentryPreservesPublicHistoryAndCertifiesActualHistory()
    {
        var accepted = new List<Acceptance>();
        var store = CreateStore((key, oldValue, newValue) => accepted.Add(new(key, oldValue, newValue)));
        var reenter = false;
        ReactiveProperty<int>? property = null;
        property = new("Value", 0, value =>
        {
            if (reenter)
            {
                reenter = false;
                store.SetValue(property!, 1);
            }

            return value >= 0;
        });
        var notifications = new List<(int Previous, int Current)>();
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(
            change => notifications.Add((change.OldValue, change.NewValue))));
        reenter = true;
        store.SetValue(property, 2);
        Check(accepted.Count == 2 && Equals(accepted[0].Previous, 0) && Equals(accepted[1].Previous, 1), "Acceptance must follow actual nested storage, not the prevalidation snapshot.");
        Check(notifications.SequenceEqual([(0, 1), (0, 2)]), "The existing public prevalidation notification history must remain unchanged.");
    }

    /// <summary>The callback and certificate precede throwing ordinary application equality.</summary>
    [Test]
    public void EqualityFailureOccursAfterAcceptance()
    {
        var accepted = new List<Acceptance>();
        var store = CreateStore((key, oldValue, newValue) => accepted.Add(new(key, oldValue, newValue)));
        var previous = new Payload();
        var current = new Payload();
        var property = new ReactiveProperty<Payload>("Value", previous);
        var write = BindWrite<Payload>(store);
        var failure = new InvalidOperationException("comparison");
        previous.Comparing = () =>
        {
            Check(accepted.Count == 1 && ReferenceEquals(store.GetValue(property), current), "Equality must see the prior accepted certificate.");
            throw failure;
        };
        var committed = false;
        Check(ReferenceEquals(Capture(() => write(property, current, ref committed)), failure), "The original comparison exception must propagate.");
        Check(committed && ReferenceEquals(accepted[0].Current, current), "A comparison failure cannot undo or omit acceptance.");
    }

    /// <summary>Nested equality writes are separately certified before either delivery completes.</summary>
    [Test]
    public void EqualityReentryCertifiesBothActualWrites()
    {
        var accepted = new List<Acceptance>();
        var store = CreateStore((key, oldValue, newValue) => accepted.Add(new(key, oldValue, newValue)));
        var initial = new Payload();
        var outer = new Payload();
        var nested = new Payload();
        var property = new ReactiveProperty<Payload>("Value", initial);
        initial.Comparing = () =>
        {
            Check(accepted.Count == 1 && ReferenceEquals(accepted[0].Current, outer), "The outer write must precede reentrant equality.");
            store.SetValue(property, nested);
        };
        store.SetValue(property, outer);
        Check(accepted.Count == 2 && ReferenceEquals(accepted[1].Previous, outer) && ReferenceEquals(store.GetValue(property), nested), "Nested replacement must retain exact acceptance order.");
    }

    /// <summary>Observer replacement and failure cannot hide an already accepted outer write.</summary>
    [Test]
    public void ObserverReentryAndFailurePreserveAcceptedOrder()
    {
        var accepted = new List<Acceptance>();
        var store = CreateStore((key, oldValue, newValue) => accepted.Add(new(key, oldValue, newValue)));
        var property = new ReactiveProperty<int>("Value", 0);
        var failure = new InvalidOperationException("observer");
        var write = BindWrite<int>(store);
        using var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(change =>
        {
            if (change.NewValue == 1)
            {
                Check(accepted.Count == 1, "Outer acceptance must precede the observer.");
                store.SetValue(property, 2);
                throw failure;
            }

            Check(accepted.Count == 2, "Nested acceptance must precede the nested observer.");
        }));
        var committed = false;
        Check(ReferenceEquals(Capture(() => write(property, 1, ref committed)), failure), "Original observer exception identity must survive.");
        Check(committed && store.GetValue(property) == 2 && accepted.Count == 2, "Both accepted writes remain true after replacement and failure.");
        Check(Equals(accepted[1].Previous, 1), "Nested acceptance must identify the actual replaced value.");
    }
}
