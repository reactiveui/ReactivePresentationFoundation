// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using RPF.Core;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks owner identity, initialization and effective publication through production dependency objects.</summary>
public sealed partial class AcceptedStorageHookTests
{
    /// <summary>A production local binding preserves expression identity while every accepted transfer crosses the owner fence.</summary>
    [Test]
    public void ActualLocalBindingTransfersUseTheAcceptedFence()
    {
        var owner = new Owner();
        _ = owner.ObserveChanges(Owner.ValueProperty);
        owner.Accepted.Clear();
        var source = new BindingSource();
        var delivered = new List<int>();
        using var subscription = owner.ObserveChanges(Owner.ValueProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(change =>
        {
            Check(Equals(owner.Accepted[^1].Current, change.NewValue), "Local expression delivery must follow acceptance.");
            delivered.Add((int)change.NewValue!);
        }));
        var expression = System.Windows.Data.BindingOperations.SetBinding(
            owner,
            Owner.ValueProperty,
            new System.Windows.Data.Binding(nameof(BindingSource.Number)) { Source = source, Mode = System.Windows.Data.BindingMode.OneWay });
        Check(ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), expression), "The fixture must exercise a real raw local expression.");
        source.Number = 6;
        owner.SetCurrentValue(Owner.ValueProperty, 8);
        Check(ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), expression), "Current values preserve the actual expression owner.");
        source.Number = 9;
        System.Windows.Data.BindingOperations.ClearBinding(owner, Owner.ValueProperty);
        Check(delivered.SequenceEqual([5, 6, 8, 9, 0]), "Real binding/current/clear observer history changed.");
        Check(owner.Accepted.Select(item => item.Current).SequenceEqual(new object?[] { 5, 6, 8, 9, 0 }), "All real local expression storage acceptances must precede delivery.");
    }

    /// <summary>Initialization is certified once before initial replay and construction alone never calls the hook.</summary>
    [Test]
    public void InitializationAndConstructorWritesReachTheActualOwner()
    {
        var owner = new Owner();
        Check(owner.Accepted.Count == 0, "Constructing an owner must not fabricate a storage write.");
        var replays = 0;
        using var subscription = owner.ObserveValue(Owner.ValueProperty).Subscribe(new Observer<object?>(value =>
        {
            replays++;
            Check(owner.Accepted.Count == 1 && Equals(value, 0), "Initialization acceptance must precede initial replay.");
        }));
        _ = owner.ObserveChanges(Owner.ValueProperty);
        Check(replays == 1 && owner.Accepted.Count == 1, "Repeated observation cannot fabricate another initialization.");
        Check(ReferenceEquals(owner.Accepted[0].Storage, Owner.ValueProperty.Storage), "The certificate must carry the exact Core key.");
        Check(Equals(owner.Accepted[0].Previous, 0) && Equals(owner.Accepted[0].Current, 0), "Equal initialization must report storage, not claim a logical content change.");
        var constructed = new Owner(true);
        Check(Equals(constructed.Accepted[^1].Current, 7) && Equals(constructed.GetValue(Owner.ValueProperty), 7), "A derived constructor body must already have its owner callback installed.");
        var ordinary = new DependencyObject();
        var ordinaryProperty = DependencyProperty.Register("AcceptedStorageBaseOwnerProbe", typeof(int), typeof(DependencyObject), new System.Windows.PropertyMetadata(0));
        ordinary.SetValue(ordinaryProperty, 1);
        Check(Equals(ordinary.GetValue(ordinaryProperty), 1), "The default internal hook must preserve ordinary dependency-object behavior.");
    }

    /// <summary>Clearing an absent local value neither initializes nor writes effective storage.</summary>
    [Test]
    public void AbsentDependencyObjectClearHasNoCertificate()
    {
        var owner = new Owner();
        owner.ClearValue(Owner.ValueProperty);
        Check(owner.Accepted.Count == 0, "An absent clear on an uninitialized owner must not create a certificate.");
        Check(ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue), "Absent clear must preserve the absent local value.");
        var notifications = 0;
        using var subscription = owner.ObserveChanges(Owner.ValueProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ => notifications++));
        Check(owner.Accepted.Count == 1, "Observation must independently initialize effective storage once.");
        owner.Accepted.Clear();
        owner.ClearValue(Owner.ValueProperty);
        owner.ClearValue(Owner.ValueProperty);
        Check(owner.Accepted.Count == 0 && notifications == 0, "Repeated absent clears on an initialized owner must neither certify nor notify.");
        Check(ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue) && Equals(owner.GetValue(Owner.ValueProperty), 0), "Absent clears must retain local absence and the effective default.");
        Check(owner.Accepted.Count == 0, "Reading the initialized value after absent clears must not fabricate acceptance.");
    }

    /// <summary>The same store fence serves normal writes, coercion, current values, expressions and clear.</summary>
    [Test]
    public void AllEffectivePublicationRoutesReachTheSameFence()
    {
        var owner = new Owner();
        _ = owner.ObserveChanges(Owner.ValueProperty);
        owner.Accepted.Clear();
        var delivered = new List<int>();
        using var subscription = owner.ObserveChanges(Owner.ValueProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(change =>
        {
            Check(Equals(owner.Accepted[^1].Current, change.NewValue), "A publication route delivered before certification.");
            Check(Equals(owner.GetValue(Owner.ValueProperty), change.NewValue), "Observer must read the accepted effective value.");
            delivered.Add((int)change.NewValue!);
        }));
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Coercing = static _ => 2;
        owner.CoerceValue(Owner.ValueProperty);
        owner.SetCurrentValue(Owner.ValueProperty, 3);
        var expression = new Expression(owner);
        owner.SetExpressionValue(Owner.ValueProperty, 4, expression, expression.BeginValueRequest(), false);
        owner.ClearValue(Owner.ValueProperty);
        Check(delivered.SequenceEqual([1, 2, 3, 4, 0]), "The real effective routes must retain their public value history.");
        Check(owner.Accepted.Select(item => item.Current).SequenceEqual(new object?[] { 1, 2, 3, 4, 0 }), "Every actual effective write needs one preobserver certificate.");
    }

    /// <summary>Equal distinct identities are certified even when no reactive or metadata notification occurs.</summary>
    [Test]
    public void EqualWritesCertifyStorageWithoutInventingChangeNotifications()
    {
        var owner = new Owner();
        var first = new Payload { Equal = true };
        var second = new Payload { Equal = true };
        owner.SetValue(Owner.PayloadProperty, first);
        owner.Accepted.Clear();
        var notifications = 0;
        using var subscription = owner.ObserveChanges(Owner.PayloadProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ => notifications++));
        owner.SetValue(Owner.PayloadProperty, second);
        Check(owner.Accepted.Count == 1 && ReferenceEquals(owner.Accepted[0].Previous, first) && ReferenceEquals(owner.Accepted[0].Current, second), "Equal distinct identity must certify its actual storage replacement.");
        Check(notifications == 0 && ReferenceEquals(owner.GetValue(Owner.PayloadProperty), second), "Accepted storage does not imply an observable effective change.");
    }

    /// <summary>Rejected, Unset, canceled and superseded publications cannot certify an unperformed write.</summary>
    [Test]
    public void AbandonedPublicationsHaveNoFalseCertificate()
    {
        var owner = new Owner();
        _ = owner.ObserveChanges(Owner.ValueProperty);
        owner.Accepted.Clear();
        Check(Capture(() => owner.SetValue(Owner.ValueProperty, -1)) is ArgumentException, "Invalid requested values must be rejected.");
        owner.Coercing = static _ => DependencyProperty.UnsetValue;
        owner.SetValue(Owner.ValueProperty, 1);
        Check(owner.Accepted.Count == 0, "Rejected and Unset candidates have no accepted effective storage.");
        var expression = new Expression(owner);
        var request = expression.BeginValueRequest();
        owner.Beginning = expression.InvalidateValueRequest;
        owner.SetExpressionValue(Owner.ValueProperty, 3, expression, request, false);
        Check(owner.Accepted.Count == 0, "An expression canceled by Begin cannot certify a pending value.");
        owner.Entering = () => owner.SetValue(Owner.ValueProperty, 2);
        owner.SetValue(Owner.ValueProperty, 4);
        Check(owner.Accepted.Count == 1 && Equals(owner.Accepted[0].Current, 2), "Entering the precommit hook is not acceptance; only the nested winner wrote storage.");
        Check(Equals(owner.GetValue(Owner.ValueProperty), 2), "The superseded outer candidate cannot overwrite the winner.");
    }

    /// <summary>Preparation exceptions create no certificate, whereas metadata exceptions follow acceptance.</summary>
    [Test]
    public void UserFailuresRetainTheTrueAcceptanceBoundary()
    {
        var owner = new Owner();
        _ = owner.ObserveChanges(Owner.ValueProperty);
        owner.Accepted.Clear();
        var before = new InvalidOperationException("before acceptance");
        owner.Beginning = () => throw before;
        Check(ReferenceEquals(Capture(() => owner.SetValue(Owner.ValueProperty, 1)), before) && owner.Accepted.Count == 0, "A failed Begin must leave no acceptance record.");
        var after = new InvalidOperationException("after acceptance");
        owner.Changing = () =>
        {
            Check(owner.Accepted.Count == 1 && Equals(owner.Accepted[0].Current, 2), "Metadata callback must follow the actual accepted fence.");
            throw after;
        };
        Check(ReferenceEquals(Capture(() => owner.SetValue(Owner.ValueProperty, 2)), after), "Metadata error identity must survive.");
        Check(owner.Accepted.Count == 1 && Equals(owner.GetValue(Owner.ValueProperty), 2), "Metadata failure cannot retract committed storage.");
    }

    /// <summary>Postwrite equality failure cannot prevent the owner's certificate from being observed.</summary>
    [Test]
    public void StoreEqualityFailureCannotSkipOwnerAcceptance()
    {
        var owner = new Owner();
        var previous = new Payload();
        var current = new Payload();
        owner.SetValue(Owner.PayloadProperty, previous);
        owner.Accepted.Clear();
        var failure = new InvalidOperationException("store comparison");
        owner.Entering = () => previous.Comparing = () =>
        {
            Check(owner.Accepted.Count == 1 && ReferenceEquals(owner.Accepted[0].Current, current), "Postwrite equality must observe the accepted owner certificate.");
            throw failure;
        };
        Check(ReferenceEquals(Capture(() => owner.SetValue(Owner.PayloadProperty, current)), failure), "The real Core equality failure must propagate unchanged.");
        Check(owner.Accepted.Count == 1 && ReferenceEquals(owner.GetValue(Owner.PayloadProperty), current), "The accepted new identity must survive equality failure.");
    }

    /// <summary>Shared property keys and observer reentry never redirect certification to another owner.</summary>
    [Test]
    public void NestedObserversKeepOwnerAndPropertyIdentity()
    {
        var first = new Owner();
        var second = new Owner();
        _ = first.ObserveChanges(Owner.ValueProperty);
        _ = second.ObserveChanges(Owner.ValueProperty);
        _ = first.ObserveChanges(Owner.OtherProperty);
        first.Accepted.Clear();
        second.Accepted.Clear();
        var failure = new InvalidOperationException("observer after nested writes");
        using var subscription = first.ObserveChanges(Owner.ValueProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(change =>
        {
            if (Equals(change.NewValue, 1))
            {
                Check(first.Accepted.Count == 1 && second.Accepted.Count == 0, "Owner one must be certified before an observer changes any other owner.");
                second.SetValue(Owner.ValueProperty, 9);
                first.SetValue(Owner.OtherProperty, 7);
                first.SetValue(Owner.ValueProperty, 2);
                throw failure;
            }

            Check(first.Accepted.Count == 3 && Equals(first.Accepted[^1].Current, 2), "The nested same-owner acceptance must precede its observer.");
        }));
        Check(ReferenceEquals(Capture(() => first.SetValue(Owner.ValueProperty, 1)), failure), "Original observer failure must survive nested owners.");
        Check(first.Accepted.Count == 3 && second.Accepted.Count == 1, "Each acceptance belongs to the owner whose storage actually changed.");
        Check(ReferenceEquals(first.Accepted[1].Storage, Owner.OtherProperty.Storage), "A different key on the same owner must retain its own identity.");
        Check(ReferenceEquals(second.Accepted[0].Storage, Owner.ValueProperty.Storage) && Equals(second.Accepted[0].Current, 9), "A shared key must not confuse owner identity.");
        Check(Equals(first.GetValue(Owner.ValueProperty), 2) && Equals(second.GetValue(Owner.ValueProperty), 9), "Throwing outer delivery cannot undo either owner.");
    }
}
