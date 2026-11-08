// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks immutable foreign feasibility independently of mutable effective-entry storage.</summary>
public sealed class FreezableForeignFreezeSnapshotTests
{
    /// <summary>Bounds worker coordination without relying on scheduler timing.</summary>
    private const int WaitSeconds = 10;

    /// <summary>Exercises repeated native-array growth, shifts, and empty transitions.</summary>
    private const int MutationCount = 2000;

    /// <summary>Scalar classification survives concurrent slot insertion and clearing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConcurrentScalarMutationNeverReadsMutableCursorStorage()
    {
        var node = new SnapshotNode();
        using var start = new ManualResetEventSlim();
        using var stop = new ManualResetEventSlim();
        Exception? failure = null;
        var checks = 0;
        var reader = new Thread(() =>
        {
            try
            {
                start.Set();
                do
                {
                    if (!node.CanFreeze)
                    {
                        throw new InvalidOperationException("A scalar-only publication vetoed freezing.");
                    }

                    checks++;
                }
                while (!stop.IsSet);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        reader.Start();
        var started = start.Wait(TimeSpan.FromSeconds(WaitSeconds));
        try
        {
            for (var index = 0; index < MutationCount; index++)
            {
                node.SetValue(SnapshotNode.FirstProperty, index);
                node.SetValue(SnapshotNode.LastProperty, index);
                node.SetValue(SnapshotNode.MiddleProperty, index);
                node.ClearValue(SnapshotNode.FirstProperty);
                node.ClearValue(SnapshotNode.MiddleProperty);
                node.ClearValue(SnapshotNode.LastProperty);
            }
        }
        finally
        {
            stop.Set();
        }

        var finished = reader.Join(TimeSpan.FromSeconds(WaitSeconds));
        await Assert.That(started && finished).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(checks).IsGreaterThan(0);
    }

    /// <summary>A query paused before the base hook sees the completed ClearValue publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignCheckAfterConcurrentClearUsesEmptyPublication()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var node = new SnapshotNode
        {
            BeforeCheck = () =>
            {
                entered.Set();
                if (release.Wait(TimeSpan.FromSeconds(WaitSeconds)))
                {
                    return;
                }

                throw new TimeoutException("The owner did not release the checking hook.");
            },
        };
        node.SetValue(SnapshotNode.ReferenceProperty, new());
        bool? result = null;
        Exception? failure = null;
        var reader = new Thread(() =>
        {
            try
            {
                result = node.CanFreeze;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        reader.Start();
        var started = entered.Wait(TimeSpan.FromSeconds(WaitSeconds));
        try
        {
            node.ClearValue(SnapshotNode.ReferenceProperty);
        }
        finally
        {
            release.Set();
        }

        var finished = reader.Join(TimeSpan.FromSeconds(WaitSeconds));
        await Assert.That(started && finished).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(result).IsTrue();
    }

    /// <summary>Field-child presence requires owner access until its final edge is removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FieldChildSummaryRequiresOwnerUntilRemoved()
    {
        var node = new SnapshotNode();
        var child = new SnapshotNode();
        node.SetFieldChild(null, child);
        var withChild = ObserveForeign(node);
        node.SetFieldChild(child, null);
        var withoutChild = ObserveForeign(node);

        await Assert.That(withChild.Failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(withoutChild.Failure).IsNull();
        await Assert.That(withoutChild.Result).IsTrue();
    }

    /// <summary>Expression vetoes and conservative reference access preserve native slot order.</summary>
    /// <param name="expressionFirst">Whether the expression precedes the reference slot.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ExpressionAndReferenceOrderUsesOnePublication(bool expressionFirst)
    {
        var node = new SnapshotNode();
        node.AttachLocalExpression(SnapshotNode.FirstProperty, new LocalExpression(node));
        node.SetValue(expressionFirst ? SnapshotNode.ReferenceProperty : SnapshotNode.EarlyReferenceProperty, new());
        var modifierHookCalls = node.ModifierHookCalls;

        var observed = ObserveForeign(node);

        if (expressionFirst)
        {
            await Assert.That(observed.Failure).IsNull();
            await Assert.That(observed.Result).IsFalse();
        }
        else
        {
            await Assert.That(observed.Failure).IsTypeOf<InvalidOperationException>();
        }

        await Assert.That(node.ModifierHookCalls).IsEqualTo(modifierHookCalls);
    }

    /// <summary>A field edge remains conservatively published after its context callback throws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingFieldContextCallbackRetainsPublishedSummary()
    {
        var node = new SnapshotNode();
        var child = new SnapshotNode();
        var expected = new InvalidOperationException("Context delivery failed.");
        child.InheritanceContextChanged += ThrowContext;

        Exception? contextFailure = null;
        try
        {
            node.SetFieldChild(null, child);
        }
        catch (InvalidOperationException exception)
        {
            contextFailure = exception;
        }

        var withChild = ObserveForeign(node);
        child.InheritanceContextChanged -= ThrowContext;
        node.SetFieldChild(child, null);
        var withoutChild = ObserveForeign(node);

        await Assert.That(contextFailure).IsSameReferenceAs(expected);
        await Assert.That(withChild.Failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(withoutChild.Failure).IsNull();
        await Assert.That(withoutChild.Result).IsTrue();

        void ThrowContext(object? sender, EventArgs args) => throw expected;
    }

    /// <summary>Checks feasibility from a worker while retaining any access failure.</summary>
    /// <param name="node">The owner-thread graph.</param>
    /// <returns>The worker result and any access failure.</returns>
    private static (bool? Result, Exception? Failure) ObserveForeign(SnapshotNode node)
    {
        bool? result = null;
        Exception? failure = null;
        var reader = new Thread(() =>
        {
            try
            {
                result = node.CanFreeze;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        reader.Start();
        if (!reader.Join(TimeSpan.FromSeconds(WaitSeconds)))
        {
            throw new TimeoutException("The foreign feasibility query did not finish.");
        }

        return (result, failure);
    }

    /// <summary>Installs a real expression identity without a callback-capable producer.</summary>
    /// <param name="owner">The target owning the scalar expression slot.</param>
    private sealed class LocalExpression(SnapshotNode owner) : Expression(owner)
    {
        /// <inheritdoc/>
        internal override bool UsesRawLocalStorage => true;

        /// <inheritdoc/>
        internal override object? LocalBaseValue => 0;

        /// <inheritdoc/>
        internal override bool OwnsLocalProperty(DependencyProperty property) => ReferenceEquals(property, SnapshotNode.FirstProperty);
    }

    /// <summary>Exposes stable scalar identities, a reference slot, and an observable extension hook.</summary>
    private sealed class SnapshotNode : Freezable
    {
        /// <summary>Identifies a reference slot preceding the expression identity.</summary>
        internal static readonly DependencyProperty EarlyReferenceProperty = DependencyProperty.Register("EarlyReference", typeof(object), typeof(SnapshotNode));

        /// <summary>Identifies the first scalar slot.</summary>
        internal static readonly DependencyProperty FirstProperty = DependencyProperty.Register("First", typeof(int), typeof(SnapshotNode));

        /// <summary>Identifies an inserted middle scalar slot.</summary>
        internal static readonly DependencyProperty MiddleProperty = DependencyProperty.Register("Middle", typeof(int), typeof(SnapshotNode));

        /// <summary>Identifies the final scalar slot.</summary>
        internal static readonly DependencyProperty LastProperty = DependencyProperty.Register("Last", typeof(int), typeof(SnapshotNode));

        /// <summary>Identifies a conservatively unclassified reference slot.</summary>
        internal static readonly DependencyProperty ReferenceProperty = DependencyProperty.Register("Reference", typeof(object), typeof(SnapshotNode));

        /// <summary>Gets or sets the worker synchronization hook.</summary>
        internal Action? BeforeCheck { get; set; }

        /// <summary>Gets how often the virtual modifier hook was invoked.</summary>
        internal int ModifierHookCalls { get; private set; }

        /// <summary>Changes one explicitly tracked field-child edge.</summary>
        /// <param name="oldValue">The previous edge.</param>
        /// <param name="newValue">The new edge.</param>
        internal void SetFieldChild(DependencyObject? oldValue, DependencyObject? newValue) => OnFreezablePropertyChanged(oldValue, newValue);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new SnapshotNode();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (isChecking)
            {
                BeforeCheck?.Invoke();
            }

            return base.FreezeCore(isChecking);
        }

        /// <inheritdoc/>
        protected override bool HasEffectiveValueModifier(DependencyProperty dependencyProperty)
        {
            ModifierHookCalls++;
            return base.HasEffectiveValueModifier(dependencyProperty);
        }
    }
}
