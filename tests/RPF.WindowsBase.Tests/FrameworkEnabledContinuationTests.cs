// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Requires an exact, read-only, expiring continuation rather than an ambient mutation exemption.</summary>
[NotInParallel]
public sealed class FrameworkEnabledContinuationTests
{
    /// <summary>Checks acceptance, inline lifetime, disposal and unchanged public mutation guards.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task QueryIsFalseBeforeAcceptanceTrueInlineAndFalseAfterDisposalWithoutPublicPrivilege()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, true);
        owner.ForceFalse = true;
        owner.Block = true;
        var before = true;
        var accepted = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true, (query, _) =>
        {
            owner.Query = query;
            before = query();
        });
        var during = owner.During;
        var end = owner.AtEnd;
        var after = owner.Query!();
        var stored = (bool)owner.GetValue(Owner.ValueProperty)!;
        var setFailure = owner.SetFailure;
        var coerceFailure = owner.CoerceFailure;
        await Assert.That(before).IsFalse();
        await Assert.That(accepted).IsTrue();
        await Assert.That(during).IsTrue();
        await Assert.That(end).IsTrue();
        await Assert.That(after).IsFalse();
        await Assert.That(stored).IsFalse();
        await Assert.That(setFailure).IsSameReferenceAs(owner.Rejection);
        await Assert.That(coerceFailure).IsSameReferenceAs(owner.Rejection);
    }

    /// <summary>Keeps accepted storage and expires the continuation when inline metadata throws.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ThrowingInlineCallbackExpiresQueryAndKeepsAcceptedStorage()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, true);
        owner.ForceFalse = true;
        var failure = new InvalidOperationException("inline callback failed");
        owner.Callback = () => throw failure;
        var thrown = Capture(() => owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true, (query, _) => owner.Query = query));
        var after = owner.Query!();
        var stored = (bool)owner.GetValue(Owner.ValueProperty)!;
        await Assert.That(thrown).IsSameReferenceAs(failure);
        await Assert.That(after).IsFalse();
        await Assert.That(stored).IsFalse();
    }

    /// <summary>Permanently retires the exact continuation after its route rejects once.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task InlineRejectedRouteNeverRevivesTheExactLexicalQuery()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, true);
        owner.ForceFalse = true;
        var route = true;
        var rejected = true;
        var revived = true;
        owner.Callback = () =>
        {
            route = false;
            rejected = owner.Query!();
            route = true;
            revived = owner.Query!();
        };
        var result = owner.TryCoerceFrameworkValue(Owner.ValueProperty, () => route, (query, _) => owner.Query = query);
        var stored = (bool)owner.GetValue(Owner.ValueProperty)!;
        await Assert.That(result).IsFalse();
        await Assert.That(rejected).IsFalse();
        await Assert.That(revived).IsFalse();
        await Assert.That(stored).IsFalse();
    }

    /// <summary>Retires the previous continuation when a public equal write is accepted.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task NestedPublicEqualAcceptanceRetiresOldContinuation()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, true);
        owner.ForceFalse = true;
        var beforeNested = false;
        var afterNested = true;
        owner.Callback = () =>
        {
            beforeNested = owner.Query!();
            owner.SetValue(Owner.ValueProperty, true);
            afterNested = owner.Query!();
        };
        var result = owner.TryCoerceFrameworkValue(Owner.ValueProperty, static () => true, (query, _) => owner.Query = query);
        var afterDisposed = owner.Query!();
        await Assert.That(beforeNested).IsTrue();
        await Assert.That(afterNested).IsFalse();
        await Assert.That(result).IsFalse();
        await Assert.That(afterDisposed).IsFalse();
    }

    /// <summary>Captures the exact exception from the supplied synchronous operation.</summary>
    /// <param name="action">The operation to invoke.</param>
    /// <returns>The original exception, or null.</returns>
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

    /// <summary>Exercises actual coercion, metadata and public mutation verification.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the real Boolean target used for continuation checks.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(bool),
            typeof(Owner),
            new(true, static (owner, _) => ((Owner)owner).Changed(), static (owner, value) => value is true && !((Owner)owner).ForceFalse));

        /// <summary>Gets or sets whether coercion constrains the effective value to false.</summary>
        public bool ForceFalse { get; set; }

        /// <summary>Gets or sets whether ordinary mutation access is rejected.</summary>
        public bool Block { get; set; }

        /// <summary>Gets or sets the exact continuation supplied before acceptance.</summary>
        public Func<bool>? Query { get; set; }

        /// <summary>Gets or sets the callback invoked during actual metadata delivery.</summary>
        public Action? Callback { get; set; }

        /// <summary>Gets the continuation result observed during metadata delivery.</summary>
        public bool During { get; private set; }

        /// <summary>Gets the continuation result observed during completion.</summary>
        public bool AtEnd { get; private set; }

        /// <summary>Gets the failure raised by the ordinary setter.</summary>
        public Exception? SetFailure { get; private set; }

        /// <summary>Gets the failure raised by ordinary coercion.</summary>
        public Exception? CoerceFailure { get; private set; }

        /// <summary>Gets the original exception identifying denied public mutations.</summary>
        public InvalidOperationException Rejection { get; } = new("ordinary mutation denied");

        /// <inheritdoc/>
        protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
        {
            if (ReferenceEquals(args.Property, ValueProperty) && Query is not null)
            {
                AtEnd = Query();
            }

            base.EndPropertyChange(args, state);
        }

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
            if (Block)
            {
                throw Rejection;
            }

            base.VerifyMutationAccess();
        }

        /// <summary>Records inline authority and probes the unchanged public guards.</summary>
        private void Changed()
        {
            if (Query is not null)
            {
                During = Query();
                if (Block)
                {
                    SetFailure = Capture(() => SetValue(ValueProperty, true));
                    CoerceFailure = Capture(() => CoerceValue(ValueProperty));
                }
            }

            Callback?.Invoke();
        }
    }
}
