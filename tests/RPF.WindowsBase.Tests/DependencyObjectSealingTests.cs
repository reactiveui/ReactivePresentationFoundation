// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that the public sealing query follows completed immutable publication.</summary>
[NotInParallel]
public sealed class DependencyObjectSealingTests
{
    /// <summary>Bounds a dedicated foreign-thread observation.</summary>
    private const int TimeoutSeconds = 5;

    /// <summary>Ordinary and mutable objects remain writable until freezing publishes read-only state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenStateAgreesWithAllPropertyWriterRules()
    {
        var ordinary = new DependencyObject();
        var owner = new Node();
        DependencyObject asBase = owner;
        var before = (ordinary.IsSealed, owner.IsSealed, asBase.IsSealed);
        owner.SetValue(Node.ValueProperty, 1);
        owner.Freeze();
        var failures = new[]
        {
            Capture(() => owner.SetValue(Node.ValueProperty, 1)),
            Capture(() => owner.SetCurrentValue(Node.ValueProperty, 1)),
            Capture(() => owner.ClearValue(Node.ValueProperty)),
            Capture(() => owner.CoerceValue(Node.ValueProperty)),
        };
        await Assert.That(before).IsEqualTo((false, false, false));
        await Assert.That(owner.IsSealed && asBase.IsSealed && owner.IsFrozen).IsTrue();
        foreach (var failure in failures)
        {
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        }
    }

    /// <summary>Mutable copies reset sealing while frozen copies report their own completed state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneVariantsReportTheirOwnPublication()
    {
        var source = new Node();
        source.Freeze();
        var clone = source.Clone();
        var current = source.CloneCurrentValue();
        var frozen = clone.GetAsFrozen();
        var frozenCurrent = current.GetCurrentValueAsFrozen();
        var states = (source.IsSealed, clone.IsSealed, current.IsSealed, frozen.IsSealed, frozenCurrent.IsSealed);
        await Assert.That(states).IsEqualTo((true, false, false, true, true));
    }

    /// <summary>A feasibility veto preserves mutable state and allows subsequent assignments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeVetoNeverSealsTheInstance()
    {
        var owner = new Node { AllowFreeze = false };
        var eligible = owner.CanFreeze;
        var failure = Capture(owner.Freeze);
        owner.SetValue(Node.ValueProperty, 1);
        var states = (owner.IsSealed, owner.IsFrozen, owner.GetValue(Node.ValueProperty));
        await Assert.That(eligible).IsFalse();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(states).IsEqualTo((false, false, (object)1));
    }

    /// <summary>Frozen state is safely visible on a distinct thread while mutable writes retain affinity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadReadsPublicationWithoutGrantingMutableWrites()
    {
        var mutable = new Node();
        var frozen = new Node();
        frozen.Freeze();
        var states = (Mutable: true, Frozen: false);
        Exception? writeFailure = null;
        RunForeign(() =>
        {
            states = (mutable.IsSealed, frozen.IsSealed);
            writeFailure = Capture(() => mutable.SetValue(Node.ValueProperty, 1));
        });
        await Assert.That(states).IsEqualTo((false, true));
        await Assert.That(writeFailure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Reentrant preparation cannot expose a sealed object before its outer freeze completes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantFreezeDoesNotPublishEarly()
    {
        var owner = new Node();
        var during = (Sealed: true, Frozen: true);
        Exception? reentrantFailure = null;
        owner.Preparing = () =>
        {
            during = (owner.IsSealed, owner.IsFrozen);
            reentrantFailure = Capture(owner.Freeze);
        };
        owner.Freeze();
        await Assert.That(during).IsEqualTo((false, false));
        await Assert.That(reentrantFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(owner.IsSealed && owner.IsFrozen).IsTrue();
    }

    /// <summary>Each graph node reports only its own completed phase, including foreign-thread readers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GraphPublicationDoesNotSealParentBeforePreparationCompletes()
    {
        var child = new Node();
        var parent = new Node();
        parent.SetValue(Node.ChildProperty, child);
        var during = (Parent: true, Child: false);
        parent.Preparing = () => RunForeign(() => during = (parent.IsSealed, child.IsSealed));
        parent.Freeze();
        await Assert.That(during).IsEqualTo((false, true));
        await Assert.That(parent.IsSealed && child.IsSealed).IsTrue();
    }

    /// <summary>Preparation failure leaves the parent mutable while already published children stay sealed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentFailurePreservesIndividualPublicationState()
    {
        var child = new Node();
        var parent = new Node();
        parent.SetValue(Node.ChildProperty, child);
        var expected = new InvalidOperationException("Preparation failed after the child published.");
        parent.Preparing = () => throw expected;
        var failure = Capture(parent.Freeze);
        parent.SetValue(Node.ValueProperty, 1);
        var childFailure = Capture(() => child.SetValue(Node.ValueProperty, 1));
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(parent.IsSealed || parent.IsFrozen).IsFalse();
        await Assert.That(child.IsSealed && child.IsFrozen).IsTrue();
        await Assert.That(childFailure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Captures a synchronous operation's failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The exception or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Runs a bounded action on an explicit distinct thread and propagates its failure.</summary>
    /// <param name="action">The foreign-thread operation.</param>
    private static void RunForeign(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => failure = Capture(action)) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("Foreign sealing observation did not finish.");
        }

        if (failure is null)
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Provides a real dependency-property graph and controllable freeze hooks.</summary>
    private sealed class Node : Freezable
    {
        /// <summary>Identifies a writable value used by the mutation checks.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Node));

        /// <summary>Identifies a child whose freeze publication precedes its parent.</summary>
        public static readonly DependencyProperty ChildProperty = DependencyProperty.Register("Child", typeof(Node), typeof(Node));

        /// <summary>Gets or sets whether the graph accepts freezing.</summary>
        public bool AllowFreeze { get; set; } = true;

        /// <summary>Gets or sets the callback invoked after children prepare but before this node publishes.</summary>
        public Action? Preparing { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Node();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (!AllowFreeze || !base.FreezeCore(isChecking))
            {
                return false;
            }

            if (isChecking)
            {
                return true;
            }

            Preparing?.Invoke();
            return true;
        }
    }
}
