// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks canonical parent notifications while retaining the legacy virtual extension.</summary>
public sealed partial class VisualParentHookTests
{
    /// <summary>The attach and detach transitions recorded for one complete membership.</summary>
    private const int TransitionPairCount = 2;

    /// <summary>The canonical hook receives captured parents and runs the real inherited-context base work.</summary>
    /// <param name="joint">Whether the owner commits logical and visual membership together.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CanonicalOnlyReceivesAttachAndDetachParents(bool joint)
    {
        var context = new object();
        var owner = CreateOwner(joint, context);
        var child = new CanonicalChild();
        Attach(owner, child);
        var attached = HasCanonicalAttachment(child, owner, context);
        Detach(owner, child);
        await Assert.That(attached && child.OldParents.Count == TransitionPairCount && ReferenceEquals(child.OldParents[1], owner) &&
            child.ActualParents[1] is null && child.CompletedBaseCalls == TransitionPairCount && child.DataContext is null && child.VisualParent is null).IsTrue();
    }

    /// <summary>The canonical default bridge preserves an application that overrides only the existing no-argument hook.</summary>
    /// <param name="joint">Whether the owner has a separately published logical transition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LegacyOnlyStillReceivesEachPhysicalTransition(bool joint)
    {
        var context = new object();
        var owner = CreateOwner(joint, context);
        var child = new LegacyChild();
        Attach(owner, child);
        var attached = child.Parents.Count == 1 && ReferenceEquals(child.Parents[0], owner) && ReferenceEquals(child.DataContext, context);
        Detach(owner, child);
        await Assert.That(attached && child.Parents.Count == 2 && child.Parents[1] is null && child.DataContext is null && child.VisualParent is null).IsTrue();
    }

    /// <summary>Both overrides run in actual base-call order during replacement and final removal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BothHooksKeepOrderAndCapturedReplacementParents()
    {
        var owner = new Decorator();
        var first = new BothChild();
        var second = new BothChild();
        owner.Child = first;
        owner.Child = second;
        var replaced = HasReplacementParents(first, second, owner);
        owner.Child = null;
        const string Expected = "canonical.before,legacy.before,legacy.after,canonical.after,canonical.before,legacy.before,legacy.after,canonical.after";
        await Assert.That(replaced && first.LegacyCalls == TransitionPairCount && second.LegacyCalls == TransitionPairCount &&
            second.OldParents.Count == TransitionPairCount && ReferenceEquals(second.OldParents[1], owner) && second.ActualParents[1] is null).IsTrue();
        await Assert.That(string.Join(',', first.Trace)).IsEqualTo(Expected);
        await Assert.That(string.Join(',', second.Trace)).IsEqualTo(Expected);
    }

    /// <summary>Omitting the canonical base deliberately omits the legacy hook without rolling back committed ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanonicalOmissionDoesNotDispatchTheLegacyHookSeparately()
    {
        var owner = new Decorator();
        var child = new BothChild { OmitBase = true };
        owner.Child = child;
        var attached = ReferenceEquals(owner.Child, child) && ReferenceEquals(child.Parent, owner) && ReferenceEquals(child.VisualParent, owner);
        owner.Child = null;
        await Assert.That(attached && child.OldParents.Count == 2 && child.LegacyCalls == 0 && child.CompletedBaseCalls == 0 &&
            ReferenceEquals(child.OldParents[1], owner) && child.Parent is null && child.VisualParent is null).IsTrue();
    }

    /// <summary>Repeated canonical base calls keep ordinary semantics while joint lower work remains claimed once.</summary>
    /// <param name="joint">Whether logical context has its own publication.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RepeatedCanonicalBaseRetainsTheExistingJointScope(bool joint)
    {
        const int Value = 42;
        const int OrdinaryCalls = 2;
        var owner = CreateOwner(joint, new());
        owner.SetValue(BothChild.ProbeProperty, Value);
        var child = new BothChild { RepeatBase = true };
        child.CoerceValue(BothChild.ProbeProperty);
        var before = child.Coercions;
        Attach(owner, child);
        await Assert.That(child.OldParents.Count == 1 && child.LegacyCalls == OrdinaryCalls && child.CompletedBaseCalls == OrdinaryCalls &&
            child.Coercions - before == (joint ? 1 : OrdinaryCalls) && Equals(child.GetValue(BothChild.ProbeProperty), Value)).IsTrue();
    }
}
