// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks only the demonstrated prephase callbacks before computing the current header flag.</summary>
[NotInParallel]
public sealed partial class HeaderedContentComputedFlagTests
{
    /// <summary>Counts the original outer Header change and the accepted nested clearing change.</summary>
    private const int HeaderChangeCount = 2;

    /// <summary>The settled available extent used before and after reentry.</summary>
    private static readonly Size Available = new(100, 80);

    /// <summary>The independently requested nonzero allocated slot.</summary>
    private static readonly Rect Allocation = new(2, 3, 100, 80);

    /// <summary>The original nested and outer public callback delivery order.</summary>
    private static readonly string[] ExpectedTrace =
    [
        "outer-notify", "guard-enter", "nested-notify", "nested-hook-enter",
        "nested-hook-exit", "guard-exit", "outer-hook-enter", "outer-hook-exit",
    ];

    /// <summary>Computes after a real optional mutation verifier accepts a nested Header=null.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task MutationVerifierClearingHeaderPrecedesFlagComputation() => VerifyGuard(fromGetter: false);

    /// <summary>Computes after a real optional HasHeader getter accepts a nested Header=null.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task EffectiveGetterClearingHeaderPrecedesFlagComputation() => VerifyGuard(fromGetter: true);

    /// <summary>Preserves original hook arguments/order and the completed current flag through requested recovery.</summary>
    /// <param name="fromGetter">Whether the one-shot callback uses the getter rather than mutation verification.</param>
    /// <returns>The completed assertions.</returns>
    private static async Task VerifyGuard(bool fromGetter)
    {
        var owner = new GuardOwner(fromGetter);
        _ = owner.HasHeader;
        Layout(owner);
        await Assert.That(owner.Header is null && !owner.HasHeader).IsTrue();
        var outerHeader = new object();
        owner.Start(outerHeader);
        owner.Header = outerHeader;
        owner.Disarm();

        await Assert.That(owner.GuardCalls).IsEqualTo(1);
        await Assert.That(owner.NestedError).IsNull();
        await Assert.That(owner.NestedHeaderNull && !owner.NestedHasHeader).IsTrue();
        await Assert.That((owner.HeaderNotifications, owner.Hooks.Count, owner.HeaderBegins, owner.HeaderEnds))
            .IsEqualTo((HeaderChangeCount, HeaderChangeCount, HeaderChangeCount, HeaderChangeCount));
        await Assert.That((owner.FlagBegins, owner.FlagEnds)).IsEqualTo((0, 0));
        await Assert.That(owner.Hooks[0].OldValue).IsSameReferenceAs(outerHeader);
        await Assert.That(owner.Hooks[0].NewValue).IsNull();
        await Assert.That(owner.Hooks[1].OldValue).IsNull();
        await Assert.That(owner.Hooks[1].NewValue).IsSameReferenceAs(outerHeader);
        await Assert.That(owner.Trace.SequenceEqual(ExpectedTrace)).IsTrue();
        await Assert.That(IsCurrentNullFlag(owner)).IsTrue();

        Layout(owner);
        await Assert.That(IsCurrentNullFlag(owner) && owner.IsMeasureValid && owner.IsArrangeValid).IsTrue();
        await Assert.That((owner.GuardCalls, owner.Hooks.Count, owner.FlagBegins, owner.FlagEnds))
            .IsEqualTo((1, HeaderChangeCount, 0, 0));
    }

    /// <summary>Checks actual raw/effective Header and its effective computed flag without arming a new callback.</summary>
    /// <param name="owner">The real owner after the one-shot callback completed.</param>
    /// <returns>Whether all three current values agree.</returns>
    private static bool IsCurrentNullFlag(GuardOwner owner) =>
        owner.Header is null && owner.ReadLocalValue(HeaderedContentControl.HeaderProperty) is null && !owner.HasHeader;

    /// <summary>Separately requests ordinary measurement and arrangement without any repair retry.</summary>
    /// <param name="owner">The real current control.</param>
    private static void Layout(UIElement owner)
    {
        owner.Measure(Available);
        owner.Arrange(Allocation);
    }
}
