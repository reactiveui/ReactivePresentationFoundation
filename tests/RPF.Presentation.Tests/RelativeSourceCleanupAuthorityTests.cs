// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks real add and remove accessors against nested relative-source ownership.</summary>
[NotInParallel]
public sealed class RelativeSourceCleanupAuthorityTests
{
    /// <summary>The former source value.</summary>
    private const double OriginalValue = 17;

    /// <summary>The nested winner value.</summary>
    private const double WinnerValue = 53;

    /// <summary>The later delivery value.</summary>
    private const double LaterValue = 61;

    /// <summary>The actual two-layer path whose layers both implement notification.</summary>
    private const string SourcePath = $"{nameof(SourceOwner.Node)}.{nameof(SourceNode.Value)}";

    /// <summary>The actual three-layer path with independent notified branch and leaf owners.</summary>
    private const string ThreeLayerPath = $"{nameof(SourceOwner.Node)}.{nameof(SourceNode.Next)}.{nameof(SourceNode.Value)}";

    /// <summary>Reparenting during cleanup retains the attached ancestor's replacement path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThreeLayerRemovalRetainsAttachedAncestorReplacementPath()
    {
        var target = new Border();
        var originalLeaf = new SourceNode { Value = OriginalValue };
        var originalBranch = new SourceNode { Next = originalLeaf };
        var winnerLeaf = new SourceNode { Value = WinnerValue };
        var winnerBranch = new SourceNode { Next = winnerLeaf };
        var first = new SourceOwner { Node = originalBranch, Child = target };
        var second = new SourceOwner { Node = winnerBranch };
        var expression = Attach(target, ThreeLayerPath);
        var replacementLeaf = new SourceNode { Value = LaterValue };
        var replacementBranch = new SourceNode { Next = replacementLeaf };
        first.Node = replacementBranch;
        originalBranch.OnRemove = () => Move(first, second, target);
        expression.UpdateTarget();
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        await Assert.That(originalBranch.SubscriberCount).IsEqualTo(0);
        await Assert.That(originalLeaf.SubscriberCount).IsEqualTo(0);
        await Assert.That(winnerBranch.SubscriberCount).IsEqualTo(0);
        await Assert.That(winnerLeaf.SubscriberCount).IsEqualTo(0);
        await Assert.That(replacementBranch.SubscriberCount).IsEqualTo(1);
        await Assert.That(replacementLeaf.SubscriberCount).IsEqualTo(1);
        replacementLeaf.Write(OriginalValue);
        await Assert.That(target.Height).IsEqualTo(OriginalValue);
        expression.Dispose();
        await Assert.That(winnerBranch.SubscriberCount).IsEqualTo(0);
        await Assert.That(winnerLeaf.SubscriberCount).IsEqualTo(0);
        await Assert.That(replacementBranch.SubscriberCount).IsEqualTo(0);
        await Assert.That(replacementLeaf.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>Removing a target retains its source until explicit clearing and reattachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootRemovalRetainsAttachedSourceUntilReattachment()
    {
        var target = new Border();
        var original = new SourceNode { Value = OriginalValue };
        var winner = new SourceNode { Value = WinnerValue };
        var first = new SourceOwner { Node = original, Child = target };
        var second = new SourceOwner { Node = winner };
        var expression = Attach(target);
        first.OnRemove = () => Move(first, second, target);
        first.Child = null;
        await Assert.That(target.Height).IsEqualTo(OriginalValue);
        await Assert.That(first.SubscriberCount).IsEqualTo(1);
        await Assert.That(original.SubscriberCount).IsEqualTo(1);
        await Assert.That(second.SubscriberCount).IsEqualTo(0);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
        expression = Attach(target);
        await Assert.That(target.Height).IsEqualTo(WinnerValue);
        await Assert.That(first.SubscriberCount).IsEqualTo(0);
        await Assert.That(original.SubscriberCount).IsEqualTo(0);
        await Assert.That(second.SubscriberCount).IsEqualTo(1);
        await Assert.That(winner.SubscriberCount).IsEqualTo(1);
        winner.Write(LaterValue);
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        expression.Dispose();
        await Assert.That(second.SubscriberCount).IsEqualTo(0);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>Preserves a removal error and recovers the attached ancestor's replacement path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovalErrorPreservesOriginalAndAttachedAncestor()
    {
        var target = new Border();
        var original = new SourceNode { Value = OriginalValue };
        var winner = new SourceNode { Value = WinnerValue };
        var first = new SourceOwner { Node = original, Child = target };
        var second = new SourceOwner { Node = winner };
        var expression = Attach(target);
        var replacement = new SourceNode { Value = LaterValue };
        first.Node = replacement;
        var expected = new InvalidOperationException("original removal failure");
        original.OnRemove = () =>
        {
            Move(first, second, target);
            throw expected;
        };
        var actual = await Assert.That(expression.UpdateTarget).Throws<InvalidOperationException>();
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        expression.UpdateTarget();
        await Assert.That(replacement.SubscriberCount).IsEqualTo(1);
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        replacement.Write(OriginalValue);
        await Assert.That(target.Height).IsEqualTo(OriginalValue);
        expression.Dispose();
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        await Assert.That(replacement.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>Reparenting in an add accessor keeps the attached ancestor's replacement subscription.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddAccessorReparentingRetainsAttachedAncestorSubscription()
    {
        var target = new Border();
        var original = new SourceNode { Value = OriginalValue };
        var rejected = new SourceNode { Value = LaterValue };
        var winner = new SourceNode { Value = WinnerValue };
        var first = new SourceOwner { Node = original, Child = target };
        var second = new SourceOwner { Node = winner };
        var expression = Attach(target);
        first.Node = rejected;
        rejected.OnAdd = () => Move(first, second, target);
        expression.UpdateTarget();
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        await Assert.That(rejected.SubscriberCount).IsEqualTo(1);
        await Assert.That(original.SubscriberCount).IsEqualTo(0);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        rejected.Write(OriginalValue);
        await Assert.That(target.Height).IsEqualTo(OriginalValue);
        expression.Dispose();
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        await Assert.That(rejected.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>Does not revive an expression replaced from its actual subscription add accessor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddAccessorDisposalKeepsReplacementBinding()
    {
        var target = new Border();
        var original = new SourceNode { Value = OriginalValue };
        var rejected = new SourceNode { Value = LaterValue };
        var winner = new SourceNode { Value = WinnerValue };
        var owner = new SourceOwner { Node = original, Child = target };
        var expression = Attach(target);
        owner.Node = rejected;
        rejected.OnAdd = () =>
        {
            expression.Dispose();
            _ = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(SourceNode.Value)) { Source = winner });
        };
        expression.UpdateTarget();
        await Assert.That(target.Height).IsEqualTo(WinnerValue);
        await Assert.That(rejected.SubscriberCount).IsEqualTo(0);
        await Assert.That(original.SubscriberCount).IsEqualTo(0);
        await Assert.That(winner.SubscriberCount).IsEqualTo(1);
        winner.Write(LaterValue);
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        target.GetBindingExpression(FrameworkElement.HeightProperty)?.Dispose();
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        GC.KeepAlive(owner);
    }

    /// <summary>Attaches a real relative source whose path has two notified layers.</summary>
    /// <param name="target">The target visual.</param>
    /// <param name="path">The actual notified property path.</param>
    /// <returns>The attached expression.</returns>
    private static BindingExpressionBase Attach(Border target, string path = SourcePath) => target.SetBinding(FrameworkElement.HeightProperty, new Binding(path)
    {
        RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(SourceOwner), 1),
    });

    /// <summary>Moves through real ownership commits.</summary>
    /// <param name="first">The former parent.</param>
    /// <param name="second">The new parent.</param>
    /// <param name="target">The child being moved.</param>
    private static void Move(SourceOwner first, SourceOwner second, Border target)
    {
        first.Child = null;
        second.Child = target;
    }

    /// <summary>Exposes root-layer subscription callbacks on the actual ancestor.</summary>
    private sealed class SourceOwner : Border, INotifyPropertyChanged
    {
        /// <summary>Stores the real source subscribers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _handlers += value;
            remove
            {
                _handlers -= value;
                var callback = OnRemove;
                OnRemove = null;
                callback?.Invoke();
            }
        }

        /// <summary>Gets or sets the observed leaf owner without notifying until explicitly refreshed.</summary>
        public SourceNode Node { get; set; } = new();

        /// <summary>Gets the real root subscriber count.</summary>
        internal int SubscriberCount => _handlers?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets the next real removal callback.</summary>
        internal Action? OnRemove { get; set; }
    }

    /// <summary>Exposes actual notified leaf values and application-controlled add/remove accessors.</summary>
    private sealed class SourceNode : INotifyPropertyChanged
    {
        /// <summary>Stores the real source subscribers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _handlers += value;
                var callback = OnAdd;
                OnAdd = null;
                callback?.Invoke();
            }

            remove
            {
                _handlers -= value;
                var callback = OnRemove;
                OnRemove = null;
                callback?.Invoke();
            }
        }

        /// <summary>Gets or sets the value without raising a synthetic notification.</summary>
        public double Value { get; set; }

        /// <summary>Gets or sets an optional third path layer without raising a notification.</summary>
        public SourceNode? Next { get; set; }

        /// <summary>Gets the real leaf subscriber count.</summary>
        internal int SubscriberCount => _handlers?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets the next actual registration callback.</summary>
        internal Action? OnAdd { get; set; }

        /// <summary>Gets or sets the next actual removal callback.</summary>
        internal Action? OnRemove { get; set; }

        /// <summary>Publishes a later value through the real INPC producer.</summary>
        /// <param name="value">The new value.</param>
        internal void Write(double value)
        {
            Value = value;
            _handlers?.Invoke(this, new(nameof(Value)));
        }
    }
}
