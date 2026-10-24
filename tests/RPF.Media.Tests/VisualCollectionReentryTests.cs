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

    /// <summary>Clear commits the entire selected range before callbacks add new entries.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ClearPreservesReentrantAttachmentAndFinishesOldNotifications()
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

            sawCleared = owner.Children.Count == 0 && second.VisualParent is null;
            _ = owner.Children.Add(replacement);
        };
        second.ParentChanged = previous => secondRemoved = previous is not null;

        owner.Children.Clear();
        await Assert.That(sawCleared).IsTrue();
        await Assert.That(secondRemoved).IsTrue();
        await Assert.That(owner.Children.Count).IsEqualTo(1);
        await Assert.That(owner.Children[0]).IsSameReferenceAs(replacement);
        await Assert.That(replacement.Parent).IsSameReferenceAs(owner);
        await Assert.That(owner.VisualChildren[0]).IsSameReferenceAs(replacement);
    }

    /// <summary>A callback failure cannot strand removed children or skip later committed notifications.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RangeRemovalPreservesFirstFailureAndNotifiesRemainingChildren()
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
        await Assert.That(secondRemoved).IsTrue();
        await Assert.That(owner.Children.Count).IsEqualTo(0);
        await Assert.That(owner.VisualChildren.Count).IsEqualTo(0);
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(second.VisualParent).IsNull();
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
