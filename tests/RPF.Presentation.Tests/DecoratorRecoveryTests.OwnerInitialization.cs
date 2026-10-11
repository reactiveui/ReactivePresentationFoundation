// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the ordinary owner initialization boundary and reentrant ownership.</summary>
public sealed partial class DecoratorRecoveryTests
{
    /// <summary>The inherited value used to observe layer attachment changes.</summary>
    private const string OwnerContext = "owner";

    /// <summary>Exposes the proposed slot before its logical and visual parent links commit.</summary>
    /// <param name="useBulletDecorator">Whether the owner declares its own child enumeration.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FirstChildInitializesOwnerBeforeAttachingChild(bool useBulletDecorator)
    {
        Decorator owner = useBulletDecorator ? new BulletDecorator() : new Border();
        var child = new FrameworkElement();
        var order = new List<string>();
        var observedProposal = false;
        owner.Initialized += (_, _) =>
        {
            order.Add(nameof(owner));
            var logicalChildren = LogicalTreeHelper.GetChildren(owner).GetEnumerator();
            var hasProposedLogicalChild = logicalChildren.MoveNext() && ReferenceEquals(logicalChildren.Current, child) &&
                !logicalChildren.MoveNext();
            (logicalChildren as IDisposable)?.Dispose();
            observedProposal = owner.IsInitialized && ReferenceEquals(owner.Child, child) &&
                hasProposedLogicalChild &&
                VisualTreeHelper.GetChildrenCount(owner) == 1 && ReferenceEquals(VisualTreeHelper.GetChild(owner, 0), child) &&
                child.Parent is null && VisualTreeHelper.GetParent(child) is null && !child.IsInitialized;
        };
        child.Initialized += (_, _) => order.Add(nameof(child));

        owner.Child = child;
        var attached = ReferenceEquals(child.Parent, owner) && ReferenceEquals(VisualTreeHelper.GetParent(child), owner);
        owner.Child = null;
        owner.Child = new FrameworkElement();

        await Assert.That(string.Join(",", order)).IsEqualTo("owner,child");
        await Assert.That(observedProposal && attached).IsTrue();
    }

    /// <summary>Skips empty assignments and lets an explicit batch determine the owner event timing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptySlotAndExplicitBatchDeferOwnerInitialization()
    {
        var owner = new Border();
        var child = new FrameworkElement();
        var calls = new EventCount();
        var observedAttachment = false;
        owner.Initialized += (_, _) =>
        {
            calls.Value++;
            observedAttachment = ReferenceEquals(owner.Child, child) && ReferenceEquals(child.Parent, owner) &&
                ReferenceEquals(VisualTreeHelper.GetParent(child), owner);
        };

        owner.Child = null;
        var emptyWasUninitialized = !owner.IsInitialized && calls.Value == 0;
        owner.BeginInit();
        owner.Child = child;
        var batchedWasUninitialized = !owner.IsInitialized && calls.Value == 0;
        owner.EndInit();
        var initialized = owner.IsInitialized;

        await Assert.That(emptyWasUninitialized && batchedWasUninitialized && initialized && observedAttachment).IsTrue();
        await Assert.That(calls.Value).IsEqualTo(1);
    }

    /// <summary>Preserves the RPF reentrant assignment without leaving the superseded child linked.</summary>
    /// <param name="clear">Whether the callback clears or replaces the proposal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OwnerInitializedCallbackCanSupersedeFirstChild(bool clear)
    {
        var owner = new TestDecorator();
        var child = new FrameworkElement();
        var winner = new FrameworkElement();
        var observedProposal = false;
        owner.Initialized += (_, _) =>
        {
            observedProposal = ReferenceEquals(owner.Child, child);
            owner.Child = clear ? null : winner;
        };

        owner.Child = child;
        var coherent = clear ? owner.Child is null && owner.VisualChildren.Count == 0 : Owns(owner, winner) && owner.VisualChildren.Count == 1;
        var unattached = child.Parent is null && VisualTreeHelper.GetParent(child) is null && !child.IsInitialized;

        await Assert.That(observedProposal && coherent && unattached).IsTrue();
    }

    /// <summary>Preserves the original exception and allows the same child to be retried.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingOwnerCallbackLeavesFirstChildAvailableForRetry()
    {
        var owner = new TestDecorator();
        var child = new FrameworkElement();
        var failure = new InvalidOperationException("owner initialization");
        owner.Initialized += (_, _) => throw failure;

        var observed = Capture(() => owner.Child = child);
        var rejected = owner.IsInitialized && owner.Child is null && child.Parent is null && VisualTreeHelper.GetParent(child) is null;
        owner.Child = child;
        var attached = Owns(owner, child);

        await Assert.That(ReferenceEquals(observed, failure)).IsTrue();
        await Assert.That(rejected && attached).IsTrue();
    }

    /// <summary>Revalidates both parent links if a callback independently moved the proposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerInitializedCallbackCanMoveProposedChildToAnotherOwner()
    {
        var owner = new TestDecorator();
        var other = new TestDecorator();
        var child = new FrameworkElement();
        owner.Initialized += (_, _) => other.Child = child;

        var observed = Capture(() => owner.Child = child);
        var coherent = owner.IsInitialized && owner.Child is null && owner.VisualChildren.Count == 0 && Owns(other, child);

        await Assert.That(observed).IsTypeOf<InvalidOperationException>();
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Keeps one topmost adorner layer when a nested assignment has already restored it.</summary>
    /// <param name="initializeOwner">Whether reentry originates in the owner or the proposed child.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AdornerDecoratorReentryRetainsOneTopmostLayer(bool initializeOwner)
    {
        var owner = new AdornerDecorator();
        var child = new FrameworkElement();
        var replacement = new FrameworkElement();
        var eventSource = initializeOwner ? owner : child;
        eventSource.Initialized += (_, _) => owner.Child = replacement;

        var observed = Capture(() => owner.Child = child);
        var layer = owner.AdornerLayer;
        var retained = ReferenceEquals(owner.Child, replacement) && ReferenceEquals(replacement.Parent, owner) &&
            ReferenceEquals(VisualTreeHelper.GetParent(replacement), owner) && child.Parent is null &&
            VisualTreeHelper.GetParent(child) is null && ReferenceEquals(VisualTreeHelper.GetParent(layer), owner);
        var drawingOrder = owner.DrawingChildren.Count == 2 && ReferenceEquals(owner.DrawingChildren[0], replacement) &&
            ReferenceEquals(owner.DrawingChildren[1], layer);

        await Assert.That(observed).IsNull();
        await Assert.That(retained && drawingOrder).IsTrue();
    }

    /// <summary>Treats assignment of the same proposal as a no-op before the layer is attached.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdornerDecoratorSameChildReentryKeepsLayerOnTop()
    {
        var owner = new AdornerDecorator();
        var child = new FrameworkElement();
        var layer = owner.AdornerLayer;
        var layerWasDetached = false;
        owner.Initialized += (_, _) =>
        {
            owner.Child = child;
            layerWasDetached = VisualTreeHelper.GetParent(layer) is null;
        };

        owner.Child = child;
        var hasTopmostLayer = owner.DrawingChildren.Count == 2 && ReferenceEquals(owner.DrawingChildren[0], child) &&
            ReferenceEquals(owner.DrawingChildren[1], layer) && ReferenceEquals(VisualTreeHelper.GetParent(layer), owner);

        await Assert.That(layerWasDetached && hasTopmostLayer).IsTrue();
    }

    /// <summary>Retains the attachment failure if a callback transfers the layer to a different visual parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdornerDecoratorRejectsLayerTakenByAnotherOwner()
    {
        var owner = new AdornerDecorator();
        var other = new TestDecorator();
        var layer = owner.AdornerLayer;
        var child = new FrameworkElement();
        owner.Initialized += (_, _) => other.AttachRaw(layer);

        var observed = Capture(() => owner.Child = child);
        var retained = ReferenceEquals(owner.Child, child) && ReferenceEquals(child.Parent, owner) &&
            ReferenceEquals(VisualTreeHelper.GetParent(child), owner) && ReferenceEquals(VisualTreeHelper.GetParent(layer), other);

        await Assert.That(observed).IsTypeOf<InvalidOperationException>();
        await Assert.That(retained).IsTrue();
    }

    /// <summary>Retains the adorner layer when replacement is rejected before the old child changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdornerDecoratorInvalidReplacementKeepsLayerAttached()
    {
        var owner = new AdornerDecorator();
        var previous = new FrameworkElement();
        var occupied = new FrameworkElement();
        var other = new Border { Child = occupied };
        owner.Child = previous;

        var failure = Capture(() => owner.Child = occupied);
        var retained = ReferenceEquals(owner.Child, previous) && ReferenceEquals(previous.Parent, owner) &&
            ReferenceEquals(occupied.Parent, other) && ReferenceEquals(VisualTreeHelper.GetParent(owner.AdornerLayer), owner);
        owner.Child = previous;

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(retained && ReferenceEquals(VisualTreeHelper.GetParent(owner.AdornerLayer), owner)).IsTrue();
    }

    /// <summary>Retains the layer when a replacement commits but its initialization callback fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdornerDecoratorChildCallbackFailureKeepsLayerAttached()
    {
        var owner = new AdornerDecorator { Child = new FrameworkElement() };
        var replacement = new FrameworkElement();
        var expected = new InvalidOperationException("child initialization failure");
        replacement.Initialized += (_, _) => throw expected;

        var failure = Capture(() => owner.Child = replacement);
        var retained = ReferenceEquals(owner.Child, replacement) && ReferenceEquals(replacement.Parent, owner) &&
            ReferenceEquals(VisualTreeHelper.GetParent(owner.AdornerLayer), owner);
        owner.Child = replacement;

        await Assert.That(ReferenceEquals(failure, expected)).IsTrue();
        await Assert.That(retained && ReferenceEquals(VisualTreeHelper.GetParent(owner.AdornerLayer), owner)).IsTrue();
    }

    /// <summary>Keeps the declared layer attached when the first child assignment fails.</summary>
    /// <param name="failureKind">The failure source: occupied child, owner callback, or child callback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task AdornerDecoratorFirstChildFailureKeepsLayerAttached(int failureKind)
    {
        var owner = new AdornerDecorator();
        var child = new FrameworkElement();
        var failure = new InvalidOperationException("initialization failure");
        if (failureKind == 0)
        {
            _ = new Border { Child = child };
        }
        else if (failureKind == 1)
        {
            owner.Initialized += (_, _) => throw failure;
        }
        else
        {
            child.Initialized += (_, _) => throw failure;
        }

        var observed = Capture(() => owner.Child = child);
        var layer = owner.AdornerLayer;
        var included = false;
        foreach (var visual in owner.DrawingChildren)
        {
            included |= ReferenceEquals(visual, layer);
        }

        var consistent = ReferenceEquals(VisualTreeHelper.GetParent(layer), owner) && included;

        await Assert.That(observed).IsTypeOf<InvalidOperationException>();
        await Assert.That(consistent && ReferenceEquals(VisualTreeHelper.GetParent(layer), owner)).IsTrue();
    }

    /// <summary>Reports both the child failure and a failure while restoring the layer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdornerDecoratorReportsLayerRestorationFailure()
    {
        const int FailureCount = 2;
        var owner = new AdornerDecorator { DataContext = OwnerContext, Child = new FrameworkElement() };
        var replacement = new FrameworkElement();
        var childFailure = new InvalidOperationException("child initialization failure");
        var layerFailure = new InvalidOperationException("layer restoration failure");
        replacement.Initialized += (_, _) =>
        {
            owner.AdornerLayer.DataContextChanged += (_, _) => throw layerFailure;
            throw childFailure;
        };

        var observed = Capture(() => owner.Child = replacement);
        var aggregate = observed as AggregateException;

        await Assert.That(aggregate?.InnerExceptions.Count == FailureCount &&
            ReferenceEquals(aggregate.InnerExceptions[0], childFailure) && ReferenceEquals(aggregate.InnerExceptions[1], layerFailure)).IsTrue();
    }

    /// <summary>Restores the layer if its detachment notification fails before replacement starts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdornerDecoratorDetachFailureKeepsLayerAttached()
    {
        var previous = new FrameworkElement();
        var owner = new AdornerDecorator { DataContext = OwnerContext, Child = previous };
        var expected = new InvalidOperationException("layer detachment failure");
        owner.AdornerLayer.DataContextChanged += (_, args) =>
        {
            if (args.NewValue is not null)
            {
                return;
            }

            throw expected;
        };

        var observed = Capture(() => owner.Child = new FrameworkElement());
        var retained = ReferenceEquals(owner.Child, previous) && ReferenceEquals(previous.Parent, owner) &&
            ReferenceEquals(VisualTreeHelper.GetParent(owner.AdornerLayer), owner);

        await Assert.That(ReferenceEquals(observed, expected)).IsTrue();
        await Assert.That(retained).IsTrue();
    }

    /// <summary>Preserves a callback's replacement and keeps the layer topmost after detachment reentry.</summary>
    /// <param name="restoreOriginal">Whether the callback changes away and back to the original child.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AdornerDecoratorLayerDetachReentryKeepsWinnerOnTop(bool restoreOriginal)
    {
        var previous = new FrameworkElement();
        var nested = new FrameworkElement();
        var outer = new FrameworkElement();
        var owner = new AdornerDecorator { DataContext = OwnerContext, Child = previous };
        var reentered = false;
        owner.AdornerLayer.DataContextChanged += (_, args) =>
        {
            if (args.NewValue is not null || reentered)
            {
                return;
            }

            reentered = true;
            owner.Child = nested;
            if (!restoreOriginal)
            {
                return;
            }

            owner.Child = previous;
        };

        owner.Child = outer;
        var winner = restoreOriginal ? previous : nested;
        var retained = ReferenceEquals(owner.Child, winner) && ReferenceEquals(winner.Parent, owner) && outer.Parent is null &&
            owner.DrawingChildren.Count == 2 && ReferenceEquals(owner.DrawingChildren[0], winner) &&
            ReferenceEquals(owner.DrawingChildren[1], owner.AdornerLayer);

        await Assert.That(reentered && retained).IsTrue();
    }

    /// <summary>Does not let a caught invalid nested proposal disturb the enclosing assignment.</summary>
    /// <param name="duringDetach">Whether reentry occurs while detaching the layer instead of during initialization.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AdornerDecoratorCaughtInvalidReentryKeepsOuterChildOnTop(bool duringDetach)
    {
        var owner = new AdornerDecorator { DataContext = OwnerContext };
        var occupied = new FrameworkElement();
        _ = new Border { Child = occupied };
        var child = new FrameworkElement();
        var caught = false;
        void TryInvalid()
        {
            caught = Capture(() => owner.Child = occupied) is InvalidOperationException;
        }

        if (duringDetach)
        {
            owner.AdornerLayer.DataContextChanged += (_, args) =>
            {
                if (args.NewValue is not null)
                {
                    return;
                }

                TryInvalid();
            };
        }
        else
        {
            owner.Initialized += (_, _) => TryInvalid();
        }

        owner.Child = child;
        var retained = ReferenceEquals(owner.Child, child) && ReferenceEquals(child.Parent, owner) &&
            owner.DrawingChildren.Count == 2 && ReferenceEquals(owner.DrawingChildren[0], child) &&
            ReferenceEquals(owner.DrawingChildren[1], owner.AdornerLayer);

        await Assert.That(caught && retained).IsTrue();
    }
}
