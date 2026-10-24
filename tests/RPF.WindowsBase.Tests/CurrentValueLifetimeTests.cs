// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks current modifiers participate in cloning, immutable graphs and ordinary collection.</summary>
[NotInParallel]
public sealed class CurrentValueLifetimeTests
{
    /// <summary>Bounds controlled collection passes without timing or heap-size assertions.</summary>
    private const int CollectionPasses = 5;

    /// <summary>Bounds a foreign-thread immutable observation.</summary>
    private const int WorkerTimeoutSeconds = 10;

    /// <summary>Only the actual effective child participates in freezing when coercion masks the source and requested current child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeIncludesOnlySelectedCoercedChild()
    {
        var raw = new Node();
        var modifier = new Node();
        var effective = new Node();
        var owner = new Node();
        owner.SetValue(Node.ChildProperty, raw);
        owner.Mask = effective;
        owner.SetCurrentValue(Node.ChildProperty, modifier);
        owner.Freeze();
        var states = (owner.IsFrozen, raw.IsFrozen, modifier.IsFrozen, effective.IsFrozen);
        var values = (ReferenceEquals(owner.ReadLocalValue(Node.ChildProperty), raw), ReferenceEquals(owner.GetValue(Node.ChildProperty), effective));
        await Assert.That(states).IsEqualTo((true, false, false, true));
        await Assert.That(values).IsEqualTo((true, true));
    }

    /// <summary>A default-equal current modifier remains an actual current-copy origin without becoming a base local.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentCopyIncludesDefaultEqualModifierWhileBaseCopyKeepsRawOrigin()
    {
        var owner = new Node();
        owner.SetCurrentValue(Node.ValueProperty, 0);
        var clone = owner.Clone();
        var current = owner.CloneCurrentValue();
        var frozenCurrent = owner.GetCurrentValueAsFrozen();
        var states = (
            ReferenceEquals(owner.ReadLocalValue(Node.ValueProperty), DependencyProperty.UnsetValue),
            ReferenceEquals(clone.ReadLocalValue(Node.ValueProperty), DependencyProperty.UnsetValue),
            current.ReadLocalValue(Node.ValueProperty),
            frozenCurrent.ReadLocalValue(Node.ValueProperty));
        await Assert.That(states).IsEqualTo((true, true, DependencyProperty.UnsetValue, DependencyProperty.UnsetValue));
    }

    /// <summary>Clearing the modifier and raw source releases both children while keeping the owner alive.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearedModifierDoesNotRetainItsChildren()
    {
        var fixture = CreateRetainedChildren();
        Collect();
        var control = IsAlive(fixture.Raw) && IsAlive(fixture.Modifier);
        fixture.Owner.ClearValue(Node.ChildProperty);
        Collect();
        var released = !IsAlive(fixture.Raw) && !IsAlive(fixture.Modifier);
        GC.KeepAlive(fixture.Owner);
        await Assert.That(control).IsTrue();
        await Assert.That(released).IsTrue();
    }

    /// <summary>Validation may publish an immutable snapshot while its unaccepted reservation is still pending.</summary>
    /// <param name="hasAcceptedModifier">Whether a previous accepted modifier must survive publication.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ValidationFreezeKeepsPublishedSnapshotAndPreviousAcceptedModifier(bool hasAcceptedModifier)
    {
        var raw = new Node();
        var accepted = new Node();
        var requested = new Node();
        var owner = new Node();
        owner.SetValue(Node.ChildProperty, raw);
        if (hasAcceptedModifier)
        {
            owner.SetCurrentValue(Node.ChildProperty, accepted);
        }

        requested.Validating = owner.Freeze;
        owner.SetCurrentValue(Node.ChildProperty, requested);
        var expected = hasAcceptedModifier ? accepted : raw;
        object? foreignValue = null;
        Exception? foreignFailure = null;
        var thread = new Thread(() =>
        {
            try
            {
                foreignValue = owner.GetValue(Node.ChildProperty);
            }
            catch (Exception exception)
            {
                foreignFailure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
        {
            throw new TimeoutException("The immutable current-value observation did not finish.");
        }

        var states = (owner.IsFrozen, raw.IsFrozen, accepted.IsFrozen, requested.IsFrozen);
        var values = (ReferenceEquals(owner.ReadLocalValue(Node.ChildProperty), expected), ReferenceEquals(foreignValue, expected));
        await Assert.That(states).IsEqualTo((true, !hasAcceptedModifier, hasAcceptedModifier, false));
        await Assert.That(values).IsEqualTo((true, true));
        await Assert.That(foreignFailure).IsNull();
    }

    /// <summary>Coercion may freeze the old effective snapshot while retaining the accepted current graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoercionFreezeRetainsRawSourceAndAcceptedModifierGraph()
    {
        var raw = new Node();
        var modifier = new Node();
        var owner = new Node();
        owner.SetValue(Node.ChildProperty, raw);
        owner.Coercing = owner.Freeze;
        owner.SetCurrentValue(Node.ChildProperty, modifier);
        var states = (owner.IsFrozen, raw.IsFrozen, modifier.IsFrozen);
        var values = (ReferenceEquals(owner.ReadLocalValue(Node.ChildProperty), modifier), ReferenceEquals(owner.GetValue(Node.ChildProperty), raw));
        await Assert.That(states).IsEqualTo((true, true, false));
        await Assert.That(values).IsEqualTo((true, true));
    }

    /// <summary>Publication during rejected validation cannot replace the callback's first failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidationFreezePreservesOriginalCallbackException()
    {
        var owner = new Node();
        var raw = new Node();
        var requested = new Node();
        var expected = new InvalidOperationException("The original validation failure.");
        owner.SetValue(Node.ChildProperty, raw);
        requested.Validating = () =>
        {
            owner.Freeze();
            throw expected;
        };
        Exception? actual = null;
        try
        {
            owner.SetCurrentValue(Node.ChildProperty, requested);
        }
        catch (InvalidOperationException exception)
        {
            actual = exception;
        }

        await Assert.That(ReferenceEquals(actual, expected)).IsTrue();
        await Assert.That((owner.IsFrozen, raw.IsFrozen, requested.IsFrozen)).IsEqualTo((true, true, false));
        await Assert.That(ReferenceEquals(owner.ReadLocalValue(Node.ChildProperty), raw)).IsTrue();
    }

    /// <summary>Returns only weak child identities after the real local/current assignments finish.</summary>
    /// <returns>The owner and weak child controls.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (Node Owner, WeakReference<Node> Raw, WeakReference<Node> Modifier) CreateRetainedChildren()
    {
        var owner = new Node();
        var raw = new Node();
        var modifier = new Node();
        owner.SetValue(Node.ChildProperty, raw);
        owner.SetCurrentValue(Node.ChildProperty, modifier);
        return (owner, new(raw), new(modifier));
    }

    /// <summary>Reads a weak control without retaining a target in the caller's stack frame.</summary>
    /// <param name="reference">The weak child identity.</param>
    /// <returns>Whether the child is alive.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive(WeakReference<Node> reference) => reference.TryGetTarget(out _);

    /// <summary>Performs bounded full collections for controlled positive and retired references.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "Controlled collection verifies retired modifiers release both children while the owner stays alive.")]
    private static void Collect()
    {
        for (var pass = 0; pass < CollectionPasses; pass++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    /// <summary>Provides current and hidden graph values through actual dependency properties.</summary>
    private sealed class Node : Freezable
    {
        /// <summary>Identifies an ordinary integer modifier, including its default value.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Node), new(0));

        /// <summary>Identifies the child whose coercion may hide raw and current descendants.</summary>
        public static readonly DependencyProperty ChildProperty = DependencyProperty.Register(
            "Child",
            typeof(Node),
            typeof(Node),
            new(null, null, static (owner, value) => ((Node)owner).CoerceChild(value)),
            static value =>
            {
                (value as Node)?.Validating?.Invoke();
                return true;
            });

        /// <summary>Stores the fixture's effective child mask.</summary>
        private Node? _mask;

        /// <summary>Gets or sets a validation callback on an actual requested child.</summary>
        public Action? Validating { get; set; }

        /// <summary>Gets or sets one-shot coercion reentry on an actual owner.</summary>
        public Action? Coercing { get; set; }

        /// <summary>Gets or sets a real CLR-child mask before immutable publication.</summary>
        public Node? Mask
        {
            get
            {
                ReadPreamble();
                return _mask;
            }

            set
            {
                WritePreamble();
                OnFreezablePropertyChanged(_mask, value);
                _mask = value;
                WritePostscript();
            }
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Node();

        /// <summary>Runs one coercion callback without recurring during immutable graph capture.</summary>
        /// <param name="value">The current base.</param>
        /// <returns>The fixture's effective value.</returns>
        private object? CoerceChild(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            callback?.Invoke();
            return _mask ?? value;
        }
    }
}
