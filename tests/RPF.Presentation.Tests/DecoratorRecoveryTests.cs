// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Reconstructs focused ownership regressions without reusing lost execution evidence.</summary>
[NotInParallel]
public sealed partial class DecoratorRecoveryTests
{
    /// <summary>Both parent routes and the public slot commit before either context callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextCallbacksSeeTheWholeCommittedReplacement()
    {
        var owner = new TestDecorator { DataContext = new() };
        var previous = new CallbackChild();
        var next = new CallbackChild();
        owner.Child = previous;
        var detached = 0;
        var attached = 0;
        var coherent = true;
        previous.DataContextChanged += (_, _) =>
        {
            detached++;
            coherent &= IsReplacement(owner, previous, next);
        };
        next.DataContextChanged += (_, _) =>
        {
            attached++;
            coherent &= IsReplacement(owner, previous, next);
        };
        owner.Child = next;
        var final = IsReplacement(owner, previous, next) && next.IsInitialized;
        await Assert.That(detached > 0 && attached > 0 && coherent && final).IsTrue();
    }

    /// <summary>Validation failure cannot remove the current child or steal another owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidAttachmentPreservesBothOwners()
    {
        var owner = new TestDecorator();
        var other = new TestDecorator();
        var previous = new FrameworkElement();
        var occupied = new FrameworkElement();
        owner.Child = previous;
        other.Child = occupied;
        var error = Capture(() => owner.Child = occupied);
        var retained = Owns(owner, previous) && Owns(other, occupied);
        await Assert.That(error is InvalidOperationException && retained).IsTrue();
    }

    /// <summary>A derived content model may establish the same logical owner before visual attachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreownedLogicalChildCanAcquireItsMatchingVisualSlot()
    {
        var context = new object();
        var owner = new PreownedDecorator { DataContext = context };
        var child = new CallbackChild();
        owner.AdoptLogically(child);
        var precondition = ReferenceEquals(child.Parent, owner) && child.VisualParent is null && owner.Child is null;
        var error = Capture(() => owner.Child = child);
        var attached = Owns(owner, child) && ReferenceEquals(child.DataContext, context);
        await Assert.That(precondition && error is null && attached && child.Attachments == 1).IsTrue();
    }

    /// <summary>A foreign logical parent rejects even when the proposed visual is still unparented.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignLogicalOwnerRejectionPreservesTheCurrentSlot()
    {
        var owner = new TestDecorator();
        var previous = new FrameworkElement();
        owner.Child = previous;
        var other = new PreownedDecorator();
        var foreign = new FrameworkElement();
        other.AdoptLogically(foreign);
        var error = Capture(() => owner.Child = foreign);
        var retained = Owns(owner, previous) && ReferenceEquals(foreign.Parent, other) && foreign.VisualParent is null && other.Child is null;
        await Assert.That(error is InvalidOperationException && retained).IsTrue();
    }

    /// <summary>Preflight follows a mixed logical and masked visual branch before replacing storage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedUnionCycleRejectsBeforeAnyOwnerChanges()
    {
        var owner = new TestDecorator();
        var previous = new FrameworkElement();
        owner.Child = previous;
        var bridge = new PreownedDecorator();
        bridge.AdoptLogically(owner);
        var candidate = new TestDecorator();
        candidate.AttachRaw(bridge);
        var mask = new PreownedDecorator();
        mask.AdoptLogically(bridge);
        var error = Capture(() => owner.Child = candidate);
        if (error is not InvalidOperationException)
        {
            throw new InvalidOperationException("The mixed cycle was admitted; do not traverse an unsafe context graph.");
        }

        var retained = Owns(owner, previous) && ReferenceEquals(owner.Parent, bridge) &&
            ReferenceEquals(bridge.Parent, mask) && ReferenceEquals(bridge.VisualParent, candidate) &&
            candidate.Parent is null && candidate.VisualParent is null;
        await Assert.That(retained).IsTrue();
    }

    /// <summary>Logical failure remains first while physical, initialization and layout phases progress.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstContextErrorDoesNotAbandonIndependentCommittedWork()
    {
        var owner = new TestDecorator { DataContext = new() };
        var previous = new CallbackChild();
        var next = new CallbackChild();
        owner.Child = previous;
        owner.Measure(Available);
        owner.Arrange(Bounds);
        var first = new InvalidOperationException("context-first");
        var second = new InvalidOperationException("physical-second");
        var physical = 0;
        var initialized = 0;
        previous.DataContextChanged += (_, _) => ThrowContextFailure(first);
        previous.ParentAction = () =>
        {
            physical++;
            throw second;
        };
        next.Initialized += (_, _) => initialized++;
        var observed = Capture(() => owner.Child = next);
        var committed = IsReplacement(owner, previous, next) && next.IsInitialized;
        var preservedStack = observed?.StackTrace?.Contains(nameof(ThrowContextFailure), StringComparison.Ordinal) == true;
        var invalidated = !owner.IsMeasureValid && !owner.IsArrangeValid;
        await Assert.That(ReferenceEquals(observed, first) && preservedStack).IsTrue();
        await Assert.That(physical == 1 && initialized == 1 && committed && invalidated).IsTrue();
    }

    /// <summary>A same-child detach/reattach invalidates the old notification token despite identity equality.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RawOwnershipAbaDoesNotReplayTheOldPhysicalAttachment()
    {
        var owner = new TestDecorator { DataContext = new() };
        var previous = new FrameworkElement();
        var next = new CallbackChild();
        owner.Child = previous;
        var armed = true;
        previous.DataContextChanged += (_, _) =>
        {
            if (!armed)
            {
                return;
            }

            armed = false;
            owner.Child = null;
            owner.Child = next;
        };
        owner.Child = next;
        var coherent = IsReplacement(owner, previous, next) && next.IsInitialized;
        await Assert.That(coherent && next.Attachments == 1 && next.Detachments == 1).IsTrue();
    }

    /// <summary>A replacement moved by a callback remains with its newest owner and inherited context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantNewOwnerWinsOverOuterInitializationAndContextWork()
    {
        var first = new TestDecorator { DataContext = new() };
        var secondContext = new object();
        var second = new TestDecorator { DataContext = secondContext };
        var previous = new FrameworkElement();
        var next = new CallbackChild();
        first.Child = previous;
        var armed = true;
        previous.DataContextChanged += (_, _) =>
        {
            if (!armed)
            {
                return;
            }

            armed = false;
            first.Child = null;
            second.Child = next;
        };
        first.Child = next;
        var winner = first.Child is null && Owns(second, next) && ReferenceEquals(next.DataContext, secondContext);
        await Assert.That(winner && next.Attachments == 1 && next.IsInitialized).IsTrue();
    }

    /// <summary>Ownership membership never consults application value equality.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostileValueEqualityCannotRemoveTheWrongVisual()
    {
        var owner = new TestDecorator();
        var first = new HostileChild();
        var second = new HostileChild();
        owner.Child = first;
        owner.Child = second;
        var replaced = IsReplacement(owner, first, second);
        owner.Child = null;
        var empty = owner.Child is null && owner.VisualChildren.Count == 0 && second.Parent is null;
        await Assert.That(replaced && empty && first.EqualityCalls == 0 && second.EqualityCalls == 0).IsTrue();
    }

    /// <summary>Clearing after raw visual removal still invalidates the owner's valid layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RawDetachThenSlotClearStillInvalidatesMeasure()
    {
        var owner = new TestDecorator();
        var child = new FrameworkElement();
        owner.Child = child;
        owner.Measure(Available);
        owner.Arrange(Bounds);
        owner.DetachRaw(child);
        var rawState = owner.IsMeasureValid && ReferenceEquals(owner.Child, child) && child.VisualParent is null;
        owner.Child = null;
        var cleared = child.Parent is null && owner.Child is null && !owner.IsMeasureValid && !owner.IsArrangeValid;
        await Assert.That(rawState && cleared).IsTrue();
    }

    /// <summary>Even a non-framework child and omitted owner hook require final owner invalidation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingBareUiElementInvalidatesWithoutDerivedOwnerBaseHook()
    {
        var owner = new TestDecorator { Child = new() };
        owner.Measure(Available);
        owner.Arrange(Bounds);
        var valid = owner.IsMeasureValid && owner.IsArrangeValid;
        owner.Child = null;
        var invalidated = !owner.IsMeasureValid && !owner.IsArrangeValid;
        await Assert.That(valid && invalidated).IsTrue();
    }

    /// <summary>Owned mutations reject before even equal/invalid/no-op branches.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignMutationsCannotChangeOwnedContent()
    {
        var owner = new TestDecorator();
        var child = new FrameworkElement();
        owner.Child = child;
        var operations = ForeignOperations(owner, child);
        var errors = new Exception?[operations.Length];
        Exception? expected = null;
        var foreign = new Thread(() =>
        {
            expected = Capture(owner.VerifyAccess);
            for (var index = 0; index < operations.Length; index++)
            {
                errors[index] = Capture(operations[index]);
            }
        }) { IsBackground = true };
        foreign.Start();
        if (!foreign.Join(TimeSpan.FromSeconds(OwnerTimeoutSeconds)))
        {
            throw new TimeoutException("The bounded foreign content calls did not finish.");
        }

        var rejected = AllRejectedWithExpectedError(expected, errors);
        var unchanged = Owns(owner, child);
        await Assert.That(rejected && unchanged).IsTrue();
    }

    /// <summary>Checks every actual worker result without a delegate or a performance-path LINQ call.</summary>
    /// <param name="expected">The creating dispatcher's actual rejection.</param>
    /// <param name="errors">The actual bounded mutation outcomes.</param>
    /// <returns>Whether every operation rejected with the original access contract.</returns>
    private static bool AllRejectedWithExpectedError(Exception? expected, Exception?[] errors)
    {
        if (expected is not InvalidOperationException)
        {
            return false;
        }

        foreach (var error in errors)
        {
            if (error is null || error.GetType() != expected.GetType() || error.Message != expected.Message)
            {
                return false;
            }
        }

        return true;
    }
}
