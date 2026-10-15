// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Exercises complete framework-context captures before callbacks change retained membership.</summary>
[NotInParallel]
public sealed class FrameworkContextSnapshotTests
{
    /// <summary>The newly inherited public probe value.</summary>
    private const int ExpectedValue = 42;

    /// <summary>The initially inherited public probe value.</summary>
    private const int InitialValue = 11;

    /// <summary>The resource-backed probe width.</summary>
    private const double ResourceWidth = 17D;

    /// <summary>The later inherited context.</summary>
    private const string SecondContext = "second";

    /// <summary>Refreshes actual values across ordinary and wider visual child groups.</summary>
    /// <param name="count">The number of independently owned child targets.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(4)]
    [Arguments(5)]
    [Arguments(8)]
    [Arguments(9)]
    [Arguments(32)]
    public async Task EveryCapturedChildReceivesAndClearsItsInheritedValue(int count)
    {
        var owner = new StackPanel();
        var children = CreateVisualChildren(owner, count);
        owner.SetValue(SnapshotElement.ProbeProperty, ExpectedValue);
        var inherited = Array.TrueForAll(children, static child => Equals(child.GetValue(SnapshotElement.ProbeProperty), ExpectedValue));
        owner.Children.Clear();
        var detached = Array.TrueForAll(children, static child => child.VisualParent is null && Equals(child.GetValue(SnapshotElement.ProbeProperty), 0));
        await Assert.That(inherited && detached).IsTrue();
    }

    /// <summary>Rejects old entries after a callback removes and reattaches the same last child.</summary>
    /// <param name="count">The group width during the captured callback phase.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(5)]
    [Arguments(9)]
    public async Task ReattachedOverflowChildDoesNotReceiveTheOlderCapturedRequest(int count)
    {
        var owner = new StackPanel();
        owner.SetValue(SnapshotElement.ProbeProperty, InitialValue);
        var children = CreateVisualChildren(owner, count);
        var victim = children[^1];
        var callsAfterAttachment = -1;
        children[0].OnExpectedProbe = () =>
        {
            owner.Children.RemoveAt(owner.Children.Count - 1);
            _ = owner.Children.Add(victim);
            callsAfterAttachment = victim.ExpectedProbeCoercions;
        };
        owner.SetValue(SnapshotElement.ProbeProperty, ExpectedValue);
        var coherent = callsAfterAttachment > 0 && victim.ExpectedProbeCoercions == callsAfterAttachment &&
            Array.TrueForAll(children, static child => Equals(child.GetValue(SnapshotElement.ProbeProperty), ExpectedValue));
        owner.Children.Clear();
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Captures membership again after the independent resource phase replaced the child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceCallbackReplacementIsIncludedInTheFreshInheritedCapture()
    {
        var owner = new StackPanel { DataContext = "first" };
        var key = new CallbackResourceKey();
        owner.Resources[key] = ResourceWidth;
        var original = new SnapshotElement();
        original.SetResourceReference(FrameworkElement.WidthProperty, key);
        _ = owner.Children.Add(original);
        var replacement = new SnapshotElement();
        _ = replacement.DataContext;
        var callsAfterAttachment = -1;
        key.BeforeHash = () =>
        {
            owner.Children.RemoveAt(0);
            _ = owner.Children.Add(replacement);
            callsAfterAttachment = replacement.SecondContextCoercions;
        };
        owner.DataContext = SecondContext;
        var coherent = callsAfterAttachment > 0 && replacement.SecondContextCoercions > callsAfterAttachment &&
            Equals(replacement.DataContext, SecondContext) && original.VisualParent is null &&
            ReferenceEquals(owner.Children[0], replacement);
        owner.Children.Clear();
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Preserves the enumeration failure while disposing and refreshing the captured prefix plus visual fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WiderLogicalPrefixAndVisualFallbackKeepTheOriginalIteratorError()
    {
        var owner = new IteratorOwner();
        var logical = new SnapshotElement[5];
        for (var index = 0; index < logical.Length; index++)
        {
            logical[index] = new();
            owner.AddLogical(logical[index]);
        }

        var visual = new SnapshotElement();
        owner.AddVisual(visual);
        var original = new InvalidOperationException("The original logical iterator failed after its real children.");
        var cleanup = new InvalidOperationException("The later iterator disposal also failed.");
        owner.MoveNextFailure = original;
        owner.DisposeAction = () => throw cleanup;
        Exception? caught = null;
        try
        {
            owner.SetValue(SnapshotElement.ProbeProperty, ExpectedValue);
        }
        catch (Exception failure)
        {
            caught = failure;
        }

        owner.MoveNextFailure = null;
        owner.DisposeAction = null;
        var refreshed = Array.TrueForAll(logical, static child => Equals(child.GetValue(SnapshotElement.ProbeProperty), ExpectedValue)) &&
            Equals(visual.GetValue(SnapshotElement.ProbeProperty), ExpectedValue);
        owner.ClearChildren();
        await Assert.That(ReferenceEquals(caught, original) && owner.FailingDisposals > 0 && refreshed).IsTrue();
    }

    /// <summary>Creates actual retained children without querying private capture state.</summary>
    /// <param name="owner">The actual visual owner.</param>
    /// <param name="count">The number of children.</param>
    /// <returns>The same public target identities.</returns>
    private static SnapshotElement[] CreateVisualChildren(StackPanel owner, int count)
    {
        var children = new SnapshotElement[count];
        for (var index = 0; index < children.Length; index++)
        {
            children[index] = new();
            _ = owner.Children.Add(children[index]);
        }

        return children;
    }

    /// <summary>Observes genuine public coercion callbacks without fixing their initialization count.</summary>
    private sealed class SnapshotElement : FrameworkElement
    {
        /// <summary>Identifies a real inheritable property used by independent child targets.</summary>
        internal static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached(
            "ContextSnapshotProbe",
            typeof(int),
            typeof(SnapshotElement),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits) { CoerceValueCallback = CoerceProbe });

        /// <summary>Installs real inherited context coercion for this derived target type.</summary>
        static SnapshotElement() => DataContextProperty.OverrideMetadata(
            typeof(SnapshotElement),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits) { CoerceValueCallback = CoerceContext });

        /// <summary>Gets the number of actual expected-value coercions.</summary>
        internal int ExpectedProbeCoercions { get; private set; }

        /// <summary>Gets the number of actual second-context coercions.</summary>
        internal int SecondContextCoercions { get; private set; }

        /// <summary>Gets or sets a one-shot supported property callback.</summary>
        internal Action? OnExpectedProbe { get; set; }

        /// <summary>Runs a one-shot callback after recording a real inherited property evaluation.</summary>
        /// <param name="target">The actual child target.</param>
        /// <param name="value">The real candidate inherited value.</param>
        /// <returns>The same candidate value after the callback.</returns>
        private static object? CoerceProbe(DependencyObject target, object? value)
        {
            if (target is SnapshotElement element && Equals(value, ExpectedValue))
            {
                element.ExpectedProbeCoercions++;
                var action = element.OnExpectedProbe;
                element.OnExpectedProbe = null;
                action?.Invoke();
            }

            return value;
        }

        /// <summary>Records a real second-context evaluation, permitting legitimate initialization callbacks.</summary>
        /// <param name="target">The actual child target.</param>
        /// <param name="value">The real candidate context.</param>
        /// <returns>The same context candidate.</returns>
        private static object? CoerceContext(DependencyObject target, object? value)
        {
            if (target is SnapshotElement element && Equals(value, SecondContext))
            {
                element.SecondContextCoercions++;
            }

            return value;
        }
    }

    /// <summary>Supplies one legitimate public resource-key callback during resource lookup.</summary>
    private sealed class CallbackResourceKey
    {
        /// <summary>Gets or sets the one-shot callback before the stable hash returns.</summary>
        internal Action? BeforeHash { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => ReferenceEquals(this, obj);

        /// <inheritdoc/>
        public override int GetHashCode() => ReadStableHash();

        /// <summary>Consumes the callback before reentrant resource lookup can encounter this key again.</summary>
        /// <returns>The same stable hash for every lookup.</returns>
        private int ReadStableHash()
        {
            var action = BeforeHash;
            BeforeHash = null;
            action?.Invoke();
            return 1;
        }
    }

    /// <summary>Owns authoritative custom logical storage and one independent visual fallback slot.</summary>
    private sealed class IteratorOwner : FrameworkElement
    {
        /// <summary>Stores the derived logical content model.</summary>
        private readonly List<SnapshotElement> _logical = [];

        /// <summary>Stores the actual custom visual slot.</summary>
        private SnapshotElement? _visual;

        /// <summary>Gets or sets the configured end-of-enumeration failure.</summary>
        internal Exception? MoveNextFailure { get; set; }

        /// <summary>Gets or sets the real user callback invoked during disposal.</summary>
        internal Action? DisposeAction { get; set; }

        /// <summary>Gets the actual failing disposal count.</summary>
        internal int FailingDisposals { get; private set; }

        /// <inheritdoc/>
        protected override int VisualChildrenCount => _visual is null ? 0 : 1;

        /// <inheritdoc/>
        protected override IEnumerator? LogicalChildren => new LogicalIterator(this);

        /// <summary>Commits the derived storage before publishing the real logical relationship.</summary>
        /// <param name="child">The actual logical child.</param>
        internal void AddLogical(SnapshotElement child)
        {
            _logical.Add(child);
            AddLogicalChild(child);
        }

        /// <summary>Commits the custom visual slot before publishing real visual ownership.</summary>
        /// <param name="child">The actual visual child.</param>
        internal void AddVisual(SnapshotElement child)
        {
            _visual = child;
            AddVisualChild(child);
        }

        /// <summary>Removes authoritative storage before notifying each real relationship.</summary>
        internal void ClearChildren()
        {
            while (_logical.Count > 0)
            {
                var child = _logical[^1];
                _logical.RemoveAt(_logical.Count - 1);
                RemoveLogicalChild(child);
            }

            var visual = _visual;
            _visual = null;
            RemoveVisualChild(visual);
        }

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => index == 0 && _visual is { } child
            ? child
            : throw new ArgumentOutOfRangeException(nameof(index));

        /// <summary>Exposes the ordinary derived iterator callback and disposal boundaries.</summary>
        /// <param name="owner">The actual logical iterator owner.</param>
        private sealed class LogicalIterator(IteratorOwner owner) : IEnumerator, IDisposable
        {
            /// <summary>Tracks the current authoritative logical slot.</summary>
            private int _index = -1;

            /// <inheritdoc/>
            public object Current => owner._logical[_index];

            /// <inheritdoc/>
            public bool MoveNext()
            {
                _index++;
                if (_index < owner._logical.Count)
                {
                    return true;
                }

                if (owner.MoveNextFailure is not { } failure)
                {
                    return false;
                }

                throw failure;
            }

            /// <inheritdoc/>
            public void Reset() => _index = -1;

            /// <inheritdoc/>
            public void Dispose()
            {
                if (owner.DisposeAction is not { } action)
                {
                    return;
                }

                owner.FailingDisposals++;
                action();
            }
        }
    }
}
