// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides observable real canonical, legacy and ownership callback boundaries.</summary>
public sealed partial class VisualParentHookTests
{
    /// <summary>Creates an actual joint or ordinary retained owner.</summary>
    /// <param name="joint">Whether logical and physical pointers commit together.</param>
    /// <param name="context">The independently distinguishable context.</param>
    /// <returns>The real owner.</returns>
    private static FrameworkElement CreateOwner(bool joint, object context) => joint ? new Decorator { DataContext = context } : new VisualOnlyOwner { DataContext = context };

    /// <summary>Admits a child through the owner's actual public collection or slot.</summary>
    /// <param name="owner">The actual owner.</param>
    /// <param name="child">The proposed child.</param>
    private static void Attach(FrameworkElement owner, FrameworkElement child)
    {
        if (owner is Decorator decorator)
        {
            decorator.Child = child;
            return;
        }

        ((VisualOnlyOwner)owner).Attach(child);
    }

    /// <summary>Removes the actual public membership.</summary>
    /// <param name="owner">The current owner.</param>
    /// <param name="child">Its actual child.</param>
    private static void Detach(FrameworkElement owner, FrameworkElement child)
    {
        if (owner is Decorator decorator)
        {
            decorator.Child = null;
            return;
        }

        ((VisualOnlyOwner)owner).Detach(child);
    }

    /// <summary>Observes the original canonical attachment predicate without changing its read order.</summary>
    /// <param name="child">The actual callback receiver.</param>
    /// <param name="owner">The committed physical owner.</param>
    /// <param name="context">The expected inherited context.</param>
    /// <returns>Whether the attachment observations match.</returns>
    private static bool HasCanonicalAttachment(CanonicalChild child, FrameworkElement owner, object context) =>
        child.OldParents.Count == 1 && child.OldParents[0] is null && ReferenceEquals(child.ActualParents[0], owner) &&
        ReferenceEquals(child.DataContext, context) && child.CompletedBaseCalls == 1;

    /// <summary>Observes captured replacement parents before the final removal.</summary>
    /// <param name="first">The removed receiver.</param>
    /// <param name="second">The attached receiver.</param>
    /// <param name="owner">The actual owner.</param>
    /// <returns>Whether both transition histories match.</returns>
    private static bool HasReplacementParents(BothChild first, BothChild second, Decorator owner) =>
        first.OldParents.Count == TransitionPairCount && first.OldParents[0] is null && ReferenceEquals(first.OldParents[1], owner) &&
        first.ActualParents[1] is null && second.OldParents.Count == 1 && second.OldParents[0] is null && ReferenceEquals(second.ActualParents[0], owner);

    /// <summary>Observes the newest nested owner and deliberate repeated base calls in their original order.</summary>
    /// <param name="child">The reentrant receiver.</param>
    /// <param name="first">The original owner.</param>
    /// <param name="second">The newest owner.</param>
    /// <param name="context">The newest inherited context.</param>
    /// <param name="sameOwner">Whether both owners are the same object.</param>
    /// <returns>Whether the latest committed transition remains authoritative.</returns>
    private static bool HasNewestReentrantOwner(BothChild child, Decorator first, Decorator second, object context, bool sameOwner) =>
        ReferenceEquals(second.Child, child) && ReferenceEquals(child.Parent, second) && ReferenceEquals(child.VisualParent, second) &&
        ReferenceEquals(child.DataContext, context) && child.LegacyCalls == NestedCompletedBaseCalls && child.CompletedBaseCalls == NestedCompletedBaseCalls &&
        (sameOwner || first.Child is null);

    /// <summary>Observes the original successful transition after an independently captured earlier failure.</summary>
    /// <param name="child">The reused receiver.</param>
    /// <param name="owner">The removed failing owner.</param>
    /// <param name="next">The later owner.</param>
    /// <param name="context">The later inherited context.</param>
    /// <returns>Whether the later callback and base work completed.</returns>
    private static bool HasFailureRecoveryTransition(BothChild child, Decorator owner, Decorator next, object context) =>
        child.OldParents.Count == 3 && ReferenceEquals(child.OldParents[1], owner) && child.OldParents[2] is null &&
        child.LegacyCalls == TransitionPairCount && child.CompletedBaseCalls == TransitionPairCount && ReferenceEquals(child.Parent, next) &&
        ReferenceEquals(child.VisualParent, next) && ReferenceEquals(child.DataContext, context);

    /// <summary>Retains the first actual application error for identity assertions.</summary>
    /// <param name="operation">The real mutation.</param>
    /// <returns>The actual exception or null.</returns>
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

    /// <summary>Creates an independently named real user callback throw site.</summary>
    /// <param name="failure">The original error.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void ThrowFailure(Exception failure) => throw failure;

    /// <summary>Publishes ordinary visual-only transitions independently of logical ownership.</summary>
    private sealed class VisualOnlyOwner : FrameworkElement
    {
        /// <summary>The actual visual slot.</summary>
        private Visual? _child;

        /// <inheritdoc/>
        protected override int VisualChildrenCount => _child is null ? 0 : 1;

        /// <summary>Attaches a child through the protected visual ownership API.</summary>
        /// <param name="child">The new child.</param>
        internal void Attach(Visual child)
        {
            _child = child;
            AddVisualChild(child);
        }

        /// <summary>Detaches a child through the protected visual ownership API.</summary>
        /// <param name="child">The old child.</param>
        internal void Detach(Visual child)
        {
            _child = null;
            RemoveVisualChild(child);
        }

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => index == 0 && _child is not null ? _child : throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>Overrides only the canonical hook and records state at actual callback entry.</summary>
    private class CanonicalChild : FrameworkElement
    {
        /// <summary>Gets the actual captured old-parent arguments.</summary>
        internal List<DependencyObject?> OldParents { get; } = new();

        /// <summary>Gets current physical parents observed before any application base call.</summary>
        internal List<DependencyObject?> ActualParents { get; } = new();

        /// <summary>Gets the actual nested hook order.</summary>
        internal List<string> Trace { get; } = new();

        /// <summary>Gets or sets a one-shot reentrant or throwing user callback.</summary>
        internal Action? BeforeBase { get; set; }

        /// <summary>Gets or sets whether the application deliberately omits the base.</summary>
        internal bool OmitBase { get; set; }

        /// <summary>Gets or sets whether the application deliberately calls its base twice.</summary>
        internal bool RepeatBase { get; set; }

        /// <summary>Gets completed actual canonical base calls.</summary>
        internal int CompletedBaseCalls { get; private set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            OldParents.Add(oldParent);
            ActualParents.Add(VisualTreeHelper.GetParent(this));
            Trace.Add("canonical.before");
            var callback = BeforeBase;
            BeforeBase = null;
            callback?.Invoke();
            if (OmitBase)
            {
                return;
            }

            base.OnVisualParentChanged(oldParent);
            CompletedBaseCalls++;
            if (RepeatBase)
            {
                base.OnVisualParentChanged(oldParent);
                CompletedBaseCalls++;
            }

            Trace.Add("canonical.after");
        }
    }

    /// <summary>Retains an unchanged no-argument-only application override.</summary>
    private sealed class LegacyChild : FrameworkElement
    {
        /// <summary>Gets the actual current physical parent at each legacy callback.</summary>
        internal List<DependencyObject?> Parents { get; } = new();

        /// <inheritdoc/>
        protected override void OnVisualParentChanged()
        {
            Parents.Add(VisualTreeHelper.GetParent(this));
            base.OnVisualParentChanged();
        }
    }

    /// <summary>Observes both virtual slots and the real inherited coercion boundary.</summary>
    private sealed class BothChild : CanonicalChild
    {
        /// <summary>Identifies the materialized property whose inheritance performs real lower work.</summary>
        internal static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached(
            "VisualParentHookProbe",
            typeof(int),
            typeof(BothChild),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits) { CoerceValueCallback = Coerce });

        /// <summary>Gets actual legacy entries, including deliberate repeated application base calls.</summary>
        internal int LegacyCalls { get; private set; }

        /// <summary>Gets actual inherited coercion callbacks after explicit test materialization.</summary>
        internal int Coercions { get; private set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged()
        {
            Trace.Add("legacy.before");
            LegacyCalls++;
            base.OnVisualParentChanged();
            Trace.Add("legacy.after");
        }

        /// <summary>Records a real property-system callback without returning a substitute value.</summary>
        /// <param name="target">The actual dependency object.</param>
        /// <param name="value">Its proposed inherited value.</param>
        /// <returns>The same value.</returns>
        private static object? Coerce(DependencyObject target, object? value)
        {
            if (target is BothChild child)
            {
                child.Coercions++;
            }

            return value;
        }
    }

    /// <summary>Fails in the existing owner phase after the canonical callback has already failed.</summary>
    private sealed class FailureOwner : Decorator
    {
        /// <summary>Gets or sets an independently configured owner callback.</summary>
        internal Action? Notification { get; set; }

        /// <summary>Gets real owner collection notifications.</summary>
        internal int Notifications { get; private set; }

        /// <inheritdoc/>
        protected override void OnVisualChildrenChanged()
        {
            Notifications++;
            Notification?.Invoke();
            base.OnVisualChildrenChanged();
        }
    }
}
