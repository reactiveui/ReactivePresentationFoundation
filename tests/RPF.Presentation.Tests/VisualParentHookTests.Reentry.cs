// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises canonical callback authority across nested transitions and failure cleanup.</summary>
public sealed partial class VisualParentHookTests
{
    /// <summary>The deliberate repeated base calls across three nested transitions.</summary>
    private const int NestedCompletedBaseCalls = 6;

    /// <summary>Delayed and repeated outer bases preserve nested reparenting and same-owner ABA.</summary>
    /// <param name="sameOwner">Whether the nested attachment returns to the exact original owner.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CanonicalBeforeBaseReentryKeepsTheNewestPhysicalTransition(bool sameOwner)
    {
        var firstContext = new object();
        var secondContext = new object();
        var first = new Decorator { DataContext = firstContext };
        var second = sameOwner ? first : new Decorator { DataContext = secondContext };
        var child = new BothChild { RepeatBase = true };
        child.BeforeBase = () =>
        {
            first.Child = null;
            second.Child = child;
        };
        first.Child = child;
        var expectedContext = sameOwner ? firstContext : secondContext;
        await Assert.That(child.OldParents.Count == 3 && child.OldParents[0] is null && ReferenceEquals(child.OldParents[1], first) && child.OldParents[2] is null).IsTrue();
        await Assert.That(ReferenceEquals(child.ActualParents[0], first) && child.ActualParents[1] is null && ReferenceEquals(child.ActualParents[2], second)).IsTrue();
        await Assert.That(HasNewestReentrantOwner(child, first, second, expectedContext, sameOwner)).IsTrue();
    }

    /// <summary>The first canonical failure survives owner cleanup and does not retain a joint frame for later transitions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanonicalFirstFailureRetainsIdentityAndRetiresItsFrame()
    {
        var first = new InvalidOperationException("canonical-first");
        var second = new InvalidOperationException("owner-second");
        var owner = new FailureOwner { Notification = () => ThrowFailure(second) };
        var child = new BothChild { BeforeBase = () => ThrowFailure(first) };
        var failure = Capture(() => owner.Child = child);
        var cleanupRan = owner.Notifications == 1 && ReferenceEquals(owner.Child, child) && ReferenceEquals(child.Parent, owner) && ReferenceEquals(child.VisualParent, owner);
        owner.Notification = null;
        owner.Child = null;
        var context = new object();
        var next = new Decorator { DataContext = context };
        next.Child = child;
        await Assert.That(ReferenceEquals(failure, first) && failure?.StackTrace?.Contains(nameof(ThrowFailure), StringComparison.Ordinal) == true && cleanupRan).IsTrue();
        await Assert.That(HasFailureRecoveryTransition(child, owner, next, context)).IsTrue();
    }
}
