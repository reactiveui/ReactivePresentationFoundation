// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Retains the existing RPF after-callback subtree initialization guarantee.</summary>
public sealed partial class DecoratorRecoveryTests
{
    /// <summary>A still-owned new logical attachment must initialize descendants added by its physical callback.</summary>
    /// <returns>The asynchronous assertions captured before any layout or value read.</returns>
    [Test]
    public async Task FreshLogicalAttachmentInitializesRawDescendantAddedByPhysicalCallback()
    {
        var owner = new TestDecorator();
        var child = new LateDescendantChild();
        var descendant = new FrameworkElement();
        var fresh = !child.IsInitialized && !descendant.IsInitialized && child.Parent is null && child.VisualParent is null;
        var physical = new EventCount();
        child.AfterBase = () =>
        {
            physical.Value++;
            child.AddRaw(descendant);
        };
        owner.Child = child;
        var initializedBeforeAnyLayoutOrValueRead = descendant.IsInitialized;
        var committed = ReferenceEquals(owner.Child, child) && ReferenceEquals(child.Parent, owner) &&
            ReferenceEquals(child.VisualParent, owner) && ReferenceEquals(descendant.VisualParent, child);
        await Assert.That(fresh && physical.Value == 1 && committed && child.IsInitialized).IsTrue();
        await Assert.That(initializedBeforeAnyLayoutOrValueRead).IsTrue();
    }
}
