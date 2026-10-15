// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Provides observable real ownership hooks for the reconstructed regressions.</summary>
public sealed partial class DecoratorRecoveryTests
{
    /// <summary>The finite worker completion bound.</summary>
    private const int OwnerTimeoutSeconds = 10;

    /// <summary>The actual public layout constraint.</summary>
    private static readonly Size Available = new(80, 60);

    /// <summary>The actual public layout slot.</summary>
    private static readonly Rect Bounds = new(0, 0, 80, 60);

    /// <summary>Checks identity and every actual owner route without invoking value equality.</summary>
    /// <param name="owner">The slot owner.</param>
    /// <param name="child">The actual content.</param>
    /// <returns>Whether all committed memberships agree.</returns>
    private static bool Owns(TestDecorator owner, FrameworkElement child) =>
        ReferenceEquals(owner.Child, child) && ReferenceEquals(child.Parent, owner) &&
        ReferenceEquals(VisualTreeHelper.GetParent(child), owner) && owner.ReadCount() == 1 &&
        ReferenceEquals(owner.ReadVisual(0), child) && ReferenceEquals(owner.ReadOnlyLogicalChild(), child);

    /// <summary>Observes complete old and new ownership after a replacement.</summary>
    /// <param name="owner">The current owner.</param>
    /// <param name="previous">The removed child.</param>
    /// <param name="next">The new child.</param>
    /// <returns>Whether no route exposes a partial commit.</returns>
    private static bool IsReplacement(TestDecorator owner, FrameworkElement previous, FrameworkElement next) =>
        previous.Parent is null && VisualTreeHelper.GetParent(previous) is null && Owns(owner, next);

    /// <summary>Captures the original callback exception without replacing its identity.</summary>
    /// <param name="operation">The actual operation.</param>
    /// <returns>The original error, or null.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Supplies a real throw site for first-exception stack preservation.</summary>
    /// <param name="failure">The specific primary error.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowContextFailure(Exception failure) => throw failure;

    /// <summary>Includes mutation checks before same-value, whitespace and bad-type exits.</summary>
    /// <param name="owner">The creating-thread owner.</param>
    /// <param name="child">Its existing child.</param>
    /// <returns>The bounded independent operations.</returns>
    private static Action[] ForeignOperations(TestDecorator owner, FrameworkElement child) =>
    [
        () => owner.Child = child,
        () => owner.Child = null,
        () => ((IAddChild)owner).AddText(" "),
        () => ((IAddChild)owner).AddText("not-content"),
        () => ((IAddChild)owner).AddChild(child),
        () => ((IAddChild)owner).AddChild(new()),
        () => owner.DetachRaw(child),
    ];

    /// <summary>Exposes genuine protected hooks and deliberately omits the owner layout base callback.</summary>
    private class TestDecorator : Decorator
    {
        /// <summary>Reads the actual protected child count.</summary>
        /// <returns>The declared count.</returns>
        internal int ReadCount() => VisualChildrenCount;

        /// <summary>Reads the actual protected visual lookup.</summary>
        /// <param name="index">The requested child index.</param>
        /// <returns>The actual visual.</returns>
        internal Visual ReadVisual(int index) => GetVisualChild(index);

        /// <summary>Reads exactly one actual logical child and disposes its iterator.</summary>
        /// <returns>The sole child, or null for another shape.</returns>
        internal object? ReadOnlyLogicalChild()
        {
            var iterator = LogicalChildren;
            try
            {
                if (iterator?.MoveNext() != true)
                {
                    return null;
                }

                var child = iterator.Current;
                return iterator.MoveNext() ? null : child;
            }
            finally
            {
                (iterator as IDisposable)?.Dispose();
            }
        }

        /// <summary>Exercises the existing raw visual removal without rewriting the content slot.</summary>
        /// <param name="child">The actual visual child.</param>
        internal void DetachRaw(Visual child) => DetachVisual(child);

        /// <summary>Adds an independently owned visual-only branch for a union-cycle check.</summary>
        /// <param name="child">The actual raw visual child.</param>
        internal void AttachRaw(Visual child) => AttachVisual(child);

        /// <inheritdoc/>
        protected override void OnVisualChildrenChanged()
        {
        }
    }

    /// <summary>Exposes ordinary derived logical storage before its matching visual slot is assigned.</summary>
    private sealed class PreownedDecorator : TestDecorator
    {
        /// <summary>Stores the authoritative logical member during visual-less preparation.</summary>
        private FrameworkElement? _pending;

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren => Child is null && _pending is not null
            ? new object[] { _pending }.GetEnumerator()
            : base.LogicalChildren;

        /// <summary>Publishes derived logical storage before invoking the canonical protected helper.</summary>
        /// <param name="child">The still visually unparented content.</param>
        internal void AdoptLogically(FrameworkElement child)
        {
            _pending = child;
            AddLogicalChild(child);
        }
    }

    /// <summary>Observes real physical callbacks independently of logical context notifications.</summary>
    private sealed class CallbackChild : FrameworkElement
    {
        /// <summary>Gets or sets a callback armed after setup.</summary>
        internal Action? ParentAction { get; set; }

        /// <summary>Gets the count of real attached callbacks.</summary>
        internal int Attachments { get; private set; }

        /// <summary>Gets the count of real detached callbacks.</summary>
        internal int Detachments { get; private set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged()
        {
            base.OnVisualParentChanged();
            if (VisualParent is null)
            {
                Detachments++;
            }
            else
            {
                Attachments++;
            }

            ParentAction?.Invoke();
        }
    }

    /// <summary>Returns colliding application equality while counting accidental ownership comparisons.</summary>
    private sealed class HostileChild : FrameworkElement
    {
        /// <summary>Gets the number of application equality calls.</summary>
        internal int EqualityCalls { get; private set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => CountEquality();

        /// <inheritdoc/>
        public override int GetHashCode() => 0;

        /// <summary>Separates the observable counter from the stable hash implementation.</summary>
        /// <returns>A deliberately colliding equality result.</returns>
        private bool CountEquality()
        {
            EqualityCalls++;
            return true;
        }
    }

    /// <summary>Retains real callback counts without treating callback execution as local constant flow.</summary>
    private sealed class EventCount
    {
        /// <summary>Gets or sets the actual event count.</summary>
        internal int Value { get; set; }
    }
}
