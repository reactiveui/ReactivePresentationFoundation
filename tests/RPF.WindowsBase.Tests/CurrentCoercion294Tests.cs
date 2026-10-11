// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks current-value acceptance against independently executed native WPF controls.</summary>
public sealed class CurrentCoercion294Tests
{
    /// <summary>The original raw local value.</summary>
    private const int InitialValue = 3;

    /// <summary>The accepted prior or nested proposal.</summary>
    private const int NestedValue = 7;

    /// <summary>The nested value accepted before a failed outer coercer.</summary>
    private const int NestedFailureValue = 9;

    /// <summary>The admitted outer proposal.</summary>
    private const int OuterValue = 8;

    /// <summary>The number of coercer calls without reentry.</summary>
    private const int SingleCall = 1;

    /// <summary>The number of coercer calls with one nested setter.</summary>
    private const int NestedCalls = 2;

    /// <summary>An admitted outer setter completes after coercion accepts a nested setter.</summary>
    /// <param name="outerCurrent">Whether the outer setter changes the current value.</param>
    /// <param name="innerCurrent">Whether the nested setter changes the current value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CoercionReentryCompletesAdmittedOuterSetter(bool outerCurrent, bool innerCurrent)
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, InitialValue);
        owner.Calls = 0;
        owner.Callback = value =>
        {
            owner.Callback = null;
            Write(owner, innerCurrent, NestedValue);
            return value;
        };
        Write(owner, outerCurrent, OuterValue);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(OuterValue);
        await Assert.That(owner.ReadLocalValue(Owner.ValueProperty)).IsEqualTo(OuterValue);
        await Assert.That(owner.Calls).IsEqualTo(NestedCalls);
        await Assert.That(owner.HasCurrentValueModifier(Owner.ValueProperty)).IsEqualTo(outerCurrent);
    }

    /// <summary>Thrown coercion preserves the latest accepted entry while UnsetValue uses the pre-operation effective value.</summary>
    /// <param name="priorCoerced">Whether the previous entry has distinct coercion.</param>
    /// <param name="nested">Whether coercion accepts a nested current value.</param>
    /// <param name="throwing">Whether coercion throws instead of returning UnsetValue.</param>
    /// <param name="outerCurrent">Whether the outer setter changes the current value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false, false, false)]
    [Arguments(false, false, false, true)]
    [Arguments(false, false, true, false)]
    [Arguments(false, false, true, true)]
    [Arguments(false, true, false, false)]
    [Arguments(false, true, false, true)]
    [Arguments(false, true, true, false)]
    [Arguments(false, true, true, true)]
    [Arguments(true, false, false, false)]
    [Arguments(true, false, false, true)]
    [Arguments(true, false, true, false)]
    [Arguments(true, false, true, true)]
    [Arguments(true, true, false, false)]
    [Arguments(true, true, false, true)]
    [Arguments(true, true, true, false)]
    [Arguments(true, true, true, true)]
    public async Task FailedCoercionUsesNativeAcceptanceSemantics(bool priorCoerced, bool nested, bool throwing, bool outerCurrent)
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, InitialValue);
        owner.Transform = priorCoerced;
        owner.SetCurrentValue(Owner.ValueProperty, NestedValue);
        owner.Transform = false;
        owner.Calls = 0;
        owner.Callback = value =>
        {
            owner.Callback = null;
            if (nested)
            {
                owner.SetCurrentValue(Owner.ValueProperty, NestedFailureValue);
            }

            return throwing ? throw new InvalidOperationException("Native control failure.") : DependencyProperty.UnsetValue;
        };
        if (throwing)
        {
            await Assert.That(() => Write(owner, outerCurrent, OuterValue)).Throws<InvalidOperationException>();
        }
        else
        {
            Write(owner, outerCurrent, OuterValue);
        }

        var expected = ExpectedFailureValues(priorCoerced, nested, throwing, outerCurrent);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(expected.Effective);
        await Assert.That(owner.ReadLocalValue(Owner.ValueProperty)).IsEqualTo(expected.Local);
        await Assert.That(owner.Calls).IsEqualTo(nested ? NestedCalls : SingleCall);
        await Assert.That(owner.HasCurrentValueModifier(Owner.ValueProperty)).IsEqualTo(expected.Current);
    }

    /// <summary>Freezing during preparation freezes the old graph but permits completion with a mutable child.</summary>
    /// <param name="current">Whether the admitted setter changes the current value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CoercionFreezeCompletesWithReturnedMutableChild(bool current)
    {
        var raw = new Node();
        var accepted = new Node();
        var requested = new Node();
        var owner = new Node();
        owner.SetValue(Node.ChildProperty, raw);
        owner.SetCurrentValue(Node.ChildProperty, accepted);
        owner.Callback = () =>
        {
            owner.Callback = null;
            owner.Freeze();
        };
        if (current)
        {
            owner.SetCurrentValue(Node.ChildProperty, requested);
        }
        else
        {
            owner.SetValue(Node.ChildProperty, requested);
        }

        await Assert.That(owner.IsFrozen).IsTrue();
        await Assert.That(raw.IsFrozen).IsFalse();
        await Assert.That(accepted.IsFrozen).IsTrue();
        await Assert.That(requested.IsFrozen).IsFalse();
        await Assert.That(ReferenceEquals(owner.GetValue(Node.ChildProperty), requested)).IsTrue();
        await Assert.That(ReferenceEquals(owner.ReadLocalValue(Node.ChildProperty), requested)).IsTrue();
        await Assert.That(() => owner.SetValue(Node.ChildProperty, new Node())).Throws<InvalidOperationException>();
        await Assert.That(() => owner.SetCurrentValue(Node.ChildProperty, new Node())).Throws<InvalidOperationException>();
        var mutableGrandchild = new Node();
        requested.SetValue(Node.ChildProperty, mutableGrandchild);
        await Assert.That(ReferenceEquals(requested.GetValue(Node.ChildProperty), mutableGrandchild)).IsTrue();
    }

    /// <summary>Returns the independently observed native acceptance state.</summary>
    /// <param name="priorCoerced">Whether the previous entry was distinctly coerced.</param>
    /// <param name="nested">Whether the coercer accepts a nested setter.</param>
    /// <param name="throwing">Whether the coercer throws.</param>
    /// <param name="outerCurrent">Whether the outer setter changes the current value.</param>
    /// <returns>The native effective value, current ownership and local projection.</returns>
    private static (int Effective, bool Current, int Local) ExpectedFailureValues(bool priorCoerced, bool nested, bool throwing, bool outerCurrent)
    {
        var effective = NestedValue;
        if (priorCoerced)
        {
            effective = OuterValue;
        }

        if (throwing && nested)
        {
            effective = NestedFailureValue;
        }

        var current = throwing && (nested || !priorCoerced);
        return (effective, current, ExpectedFailureLocal(priorCoerced, nested && throwing, throwing, outerCurrent));
    }

    /// <summary>Returns the native public local projection after coercion completes or throws.</summary>
    /// <param name="priorCoerced">Whether the old current proposal was consumed by distinct coercion.</param>
    /// <param name="nestedSurvives">Whether an accepted nested setter survives an outer exception.</param>
    /// <param name="throwing">Whether the coercer throws.</param>
    /// <param name="outerCurrent">Whether the outer setter preserves the raw local assignment.</param>
    /// <returns>The native local projection.</returns>
    private static int ExpectedFailureLocal(bool priorCoerced, bool nestedSurvives, bool throwing, bool outerCurrent)
    {
        if (nestedSurvives)
        {
            return NestedFailureValue;
        }

        if (throwing)
        {
            return priorCoerced ? InitialValue : NestedValue;
        }

        return outerCurrent ? InitialValue : OuterValue;
    }

    /// <summary>Invokes the selected native setter.</summary>
    /// <param name="owner">The property owner.</param>
    /// <param name="current">Whether to set the current value.</param>
    /// <param name="value">The candidate.</param>
    private static void Write(Owner owner, bool current, int value)
    {
        if (current)
        {
            owner.SetCurrentValue(Owner.ValueProperty, value);
        }
        else
        {
            owner.SetValue(Owner.ValueProperty, value);
        }
    }

    /// <summary>Provides observable metadata coercion without emulated value-source state.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The coerced integer property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Owner), new(0, null, static (dependencyObject, value) =>
        {
            var owner = (Owner)dependencyObject;
            owner.Calls++;
            return owner.Callback?.Invoke(value) ?? (owner.Transform ? (int)value + 1 : value);
        }));

        /// <summary>Gets or sets the coercion count.</summary>
        internal int Calls { get; set; }

        /// <summary>Gets or sets whether coercion returns a distinct integer.</summary>
        internal bool Transform { get; set; }

        /// <summary>Gets or sets a one-shot preparation callback.</summary>
        internal Func<object, object>? Callback { get; set; }
    }

    /// <summary>A graph node whose coercer can freeze its owner.</summary>
    private sealed class Node : Freezable
    {
        /// <summary>The selected child property.</summary>
        internal static readonly DependencyProperty ChildProperty = DependencyProperty.Register("Child", typeof(Node), typeof(Node), new(null, null, static (owner, value) =>
        {
            ((Node)owner).Callback?.Invoke();
            return value;
        }));

        /// <summary>Gets or sets the one-shot coercion action.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Node();
    }
}
