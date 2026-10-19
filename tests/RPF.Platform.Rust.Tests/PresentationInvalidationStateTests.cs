// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies native presentation work is coalesced without losing redraw requests.</summary>
public sealed class PresentationInvalidationStateTests
{
    /// <summary>The stable framebuffer width.</summary>
    private const uint FrameWidth = 800;

    /// <summary>The stable framebuffer height.</summary>
    private const uint FrameHeight = 600;

    /// <summary>The resized framebuffer width.</summary>
    private const uint ResizedWidth = 1024;

    /// <summary>The resized framebuffer height.</summary>
    private const uint ResizedHeight = 768;

    /// <summary>The first frame is rendered once and stable pumps remain idle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StableFramebufferPresentsOnlyOnce()
    {
        var state = new PresentationInvalidationState();

        var first = state.TryBegin(FrameWidth, FrameHeight);
        state.Complete(FrameWidth, FrameHeight);
        var second = state.TryBegin(FrameWidth, FrameHeight);

        await Assert.That(first).IsTrue();
        await Assert.That(second).IsFalse();
    }

    /// <summary>Visual invalidation schedules exactly one additional stable-size frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidationSchedulesOneAdditionalFrame()
    {
        var state = PresentedState();

        state.Invalidate();
        var invalidated = state.TryBegin(FrameWidth, FrameHeight);
        state.Complete(FrameWidth, FrameHeight);
        var settled = state.TryBegin(FrameWidth, FrameHeight);

        await Assert.That(invalidated).IsTrue();
        await Assert.That(settled).IsFalse();
    }

    /// <summary>A framebuffer resize schedules a frame even without a visual invalidation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FramebufferResizeSchedulesPresentation()
    {
        var state = PresentedState();

        var resized = state.TryBegin(ResizedWidth, ResizedHeight);

        await Assert.That(resized).IsTrue();
    }

    /// <summary>An invalidation raised while rendering is retained for the next pump.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidationDuringPresentationIsNotLost()
    {
        var state = PresentedState();

        state.Invalidate();
        _ = state.TryBegin(FrameWidth, FrameHeight);
        state.Invalidate();
        state.Complete(FrameWidth, FrameHeight);

        await Assert.That(state.TryBegin(FrameWidth, FrameHeight)).IsTrue();
    }

    /// <summary>Creates a state with one successful reference presentation.</summary>
    /// <returns>The settled state.</returns>
    private static PresentationInvalidationState PresentedState()
    {
        var state = new PresentationInvalidationState();
        _ = state.TryBegin(FrameWidth, FrameHeight);
        state.Complete(FrameWidth, FrameHeight);
        return state;
    }
}
