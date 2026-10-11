// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Tests;

/// <summary>Verifies collection and physical ownership publication across parent callbacks.</summary>
public sealed class VisualCollectionReentryTests
{
    /// <summary>The selected child count removed by the range-removal case.</summary>
    private const int RemovedChildCount = 2;

    /// <summary>A parent callback can synchronously remove a just-added child.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task AttachmentCallbackSeesCommittedCollectionAndCanRemoveChild()
    {
        var owner = new ContainerVisual();
        var child = new CallbackVisual();
        var sawCommitted = false;
        child.ParentChanged = previous =>
        {
            if (previous is not null)
            {
                return;
            }

            sawCommitted = owner.Children.Count == 1 && ReferenceEquals(owner.Children[0], child) &&
                ReferenceEquals(VisualTreeHelper.GetParent(child), owner);
            owner.Children.Remove(child);
        };

        _ = owner.Children.Add(child);
        await Assert.That(sawCommitted).IsTrue();
        await Assert.That(owner.Children.Count).IsEqualTo(0);
        await Assert.That(owner.VisualChildren.Count).IsEqualTo(0);
        await Assert.That(child.VisualParent).IsNull();
    }

    /// <summary>Native Clear retains the old count during callbacks and also visits newly appended entries.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ClearVisitsReentrantAttachmentBeforeCompactingSlots()
    {
        var owner = new ContainerVisual();
        var replacement = new ContainerVisual();
        var first = new CallbackVisual();
        var second = new CallbackVisual();
        var sawCleared = false;
        var secondRemoved = false;
        _ = owner.Children.Add(first);
        _ = owner.Children.Add(second);
        first.ParentChanged = previous =>
        {
            if (previous is null)
            {
                return;
            }

            sawCleared = owner.Children.Count == RemovedChildCount && owner.Children[0] is null && ReferenceEquals(second.VisualParent, owner);
            _ = owner.Children.Add(replacement);
        };
        second.ParentChanged = previous => secondRemoved = previous is not null;

        owner.Children.Clear();
        await Assert.That(sawCleared).IsTrue();
        await Assert.That(secondRemoved).IsTrue();
        await Assert.That(owner.Children.Count).IsEqualTo(0);
        await Assert.That(replacement.Parent).IsNull();
        await Assert.That(owner.VisualChildren.Count).IsEqualTo(0);
    }

    /// <summary>A native callback failure preserves its identity and stops before later visual removals.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RangeRemovalPreservesFirstFailureAndNativePartialSlots()
    {
        var owner = new ContainerVisual();
        var first = new CallbackVisual();
        var second = new CallbackVisual();
        var failure = new InvalidOperationException("Expected callback failure.");
        var secondRemoved = false;
        _ = owner.Children.Add(first);
        _ = owner.Children.Add(second);
        first.ParentChanged = _ => throw failure;
        second.ParentChanged = previous => secondRemoved = previous is not null;

        var assertion = await Assert.That(() => owner.Children.RemoveRange(0, RemovedChildCount)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(assertion).IsSameReferenceAs(failure);
        await Assert.That(secondRemoved).IsFalse();
        await Assert.That(owner.Children.Count).IsEqualTo(RemovedChildCount);
        await Assert.That(owner.Children[0]).IsNull();
        await Assert.That(owner.Children[1]).IsSameReferenceAs(second);
        await Assert.That(owner.VisualChildren.Count).IsEqualTo(1);
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(second.VisualParent).IsSameReferenceAs(owner);
    }

    /// <summary>Retains the captured native clear/range callback, enumeration and partial-failure matrix.</summary>
    /// <param name="clear">Whether to clear rather than remove the original range.</param>
    /// <param name="append">Whether the first callback appends a new visual.</param>
    /// <param name="throwFirst">Whether the first callback throws.</param>
    /// <param name="throwSecond">Whether the second callback throws.</param>
    /// <param name="remaining">The native remaining slot count.</param>
    /// <param name="replacementRetained">Whether native retains the appended visual.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false, false, false, 0, false)]
    [Arguments(true, true, false, false, 0, false)]
    [Arguments(false, false, true, false, 2, false)]
    [Arguments(true, false, true, false, 2, false)]
    [Arguments(false, false, false, false, 0, false)]
    [Arguments(false, true, false, false, 1, true)]
    [Arguments(false, false, false, true, 2, false)]
    public async Task NativeClearAndRangeMatrix(bool clear, bool append, bool throwFirst, bool throwSecond, int remaining, bool replacementRetained)
    {
        var scenario = new NativeRemovalCase(append, throwFirst, throwSecond);
        scenario.Run(clear);
        var expectedSecond = append ? "3:True:True" : "2:True:True";
        if (throwFirst)
        {
            expectedSecond = null;
        }

        await Assert.That(scenario.FirstState).IsEqualTo("2:True:True");
        await Assert.That(scenario.SecondState).IsEqualTo(expectedSecond);
        await Assert.That(ReferenceEquals(scenario.Failure, scenario.Original)).IsEqualTo(throwFirst || throwSecond);
        await Assert.That(scenario.IteratorFailure is InvalidOperationException).IsTrue();
        await Assert.That(() => scenario.Advance()).ThrowsExactly<InvalidOperationException>();
        await Assert.That(scenario.Owner.Children.Count).IsEqualTo(remaining);
        await Assert.That(VisualTreeHelper.GetChildrenCount(scenario.Owner)).IsEqualTo(remaining);
        await Assert.That(scenario.First.VisualParent).IsNull();
        await Assert.That(scenario.Second.VisualParent is null).IsEqualTo(!throwFirst);
        await Assert.That(ReferenceEquals(scenario.Replacement.Parent, scenario.Owner)).IsEqualTo(replacementRetained);
    }

    /// <summary>Composes actual visual children and callback observations for the native matrix.</summary>
    private sealed class NativeRemovalCase
    {
        /// <summary>Whether the first observer appends a visual.</summary>
        private readonly bool _append;

        /// <summary>Whether the first observer throws.</summary>
        private readonly bool _throwFirst;

        /// <summary>Whether the second observer throws.</summary>
        private readonly bool _throwSecond;

        /// <summary>The original enumerator captured before mutation.</summary>
        private VisualCollection.Enumerator _iterator;

        /// <summary>Initializes a new instance of the <see cref="NativeRemovalCase"/> class.</summary>
        /// <param name="append">Whether to append.</param>
        /// <param name="throwFirst">Whether the first observer throws.</param>
        /// <param name="throwSecond">Whether the second observer throws.</param>
        internal NativeRemovalCase(bool append, bool throwFirst, bool throwSecond)
        {
            _append = append;
            _throwFirst = throwFirst;
            _throwSecond = throwSecond;
            _ = Owner.Children.Add(First);
            _ = Owner.Children.Add(Second);
            _iterator = Owner.Children.GetEnumerator();
            First.ParentChanged = OnFirstChanged;
            Second.ParentChanged = OnSecondChanged;
        }

        /// <summary>Gets the actual owner.</summary>
        internal ContainerVisual Owner { get; } = new();

        /// <summary>Gets the first visual.</summary>
        internal CallbackVisual First { get; } = new();

        /// <summary>Gets the second visual.</summary>
        internal CallbackVisual Second { get; } = new();

        /// <summary>Gets the appended visual.</summary>
        internal ContainerVisual Replacement { get; } = new();

        /// <summary>Gets the exact application exception.</summary>
        internal Exception Original { get; } = new InvalidOperationException("native failure");

        /// <summary>Gets the first callback observation.</summary>
        internal string? FirstState { get; private set; }

        /// <summary>Gets the second callback observation.</summary>
        internal string? SecondState { get; private set; }

        /// <summary>Gets the observed enumerator rejection.</summary>
        internal Exception? IteratorFailure { get; private set; }

        /// <summary>Gets the original operation failure.</summary>
        internal Exception? Failure { get; private set; }

        /// <summary>Advances the original enumerator.</summary>
        /// <returns>Whether an entry exists.</returns>
        internal bool Advance() => _iterator.MoveNext();

        /// <summary>Invokes the actual selected removal.</summary>
        /// <param name="clear">Whether to clear the collection.</param>
        internal void Run(bool clear)
        {
            try
            {
                if (clear)
                {
                    Owner.Children.Clear();
                }
                else
                {
                    Owner.Children.RemoveRange(0, RemovedChildCount);
                }
            }
            catch (Exception exception)
            {
                Failure = exception;
            }
        }

        /// <summary>Observes the first physical removal.</summary>
        /// <param name="previous">The previous parent.</param>
        private void OnFirstChanged(DependencyObject? previous)
        {
            if (previous is null)
            {
                return;
            }

            FirstState = $"{Owner.Children.Count}:{Owner.Children[0] is null}:{ReferenceEquals(Second.VisualParent, Owner)}";
            try
            {
                _ = Advance();
            }
            catch (Exception exception)
            {
                IteratorFailure = exception;
            }

            if (_append)
            {
                _ = Owner.Children.Add(Replacement);
            }

            if (!_throwFirst)
            {
                return;
            }

            throw Original;
        }

        /// <summary>Observes the second physical removal.</summary>
        /// <param name="previous">The previous parent.</param>
        private void OnSecondChanged(DependencyObject? previous)
        {
            if (previous is null)
            {
                return;
            }

            SecondState = $"{Owner.Children.Count}:{Owner.Children[0] is null}:{Owner.Children[1] is null}";
            if (!_throwSecond)
            {
                return;
            }

            throw Original;
        }
    }

    /// <summary>Exposes a callback at the canonical physical parent notification point.</summary>
    private sealed class CallbackVisual : Visual
    {
        /// <summary>Gets or sets the physical parent callback.</summary>
        internal Action<DependencyObject?>? ParentChanged { get; set; }

        /// <inheritdoc/>
#nullable disable annotations
        protected internal override void OnVisualParentChanged(DependencyObject oldParent)
#nullable restore annotations
        {
            base.OnVisualParentChanged(oldParent);
            ParentChanged?.Invoke(oldParent);
        }
    }
}
