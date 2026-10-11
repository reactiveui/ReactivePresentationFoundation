// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies which mouse button a pen press is promoted to.</summary>
[NotInParallel]
public sealed class HostPointerPenPromotionTests
{
    /// <summary>The horizontal position of the pen.</summary>
    private const double PenX = 20;

    /// <summary>The vertical position of the pen.</summary>
    private const double PenY = 25;

    /// <summary>A pen that touches while its barrel button is held presses the right mouse button, and releases the same button.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ABarrelPressIsPromotedToTheRightButton()
    {
        var calls = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.Move, PenX, PenY, 0, HostPenState.Barrel);
            host.Pen(HostPointerAction.Down, PenX, PenY, PenTouchHarness.DefaultPressure, HostPenState.Barrel);
            host.Pen(HostPointerAction.Up, PenX, PenY, 0, HostPenState.Barrel);
            return string.Join(",", host.Promotion.Calls);
        });
        await Assert.That(calls.Contains("down-right", StringComparison.Ordinal)).IsTrue();
        await Assert.That(calls.Contains("up-right", StringComparison.Ordinal)).IsTrue();
        await Assert.That(calls.Contains("down,", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A pen that touches without the barrel button presses the left mouse button.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APlainPressIsPromotedToTheLeftButton()
    {
        var calls = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.Move, PenX, PenY, 0);
            host.Pen(HostPointerAction.Down, PenX, PenY);
            host.Pen(HostPointerAction.Up, PenX, PenY, 0);
            return string.Join(",", host.Promotion.Calls);
        });
        await Assert.That(calls.Contains("down", StringComparison.Ordinal)).IsTrue();
        await Assert.That(calls.Contains("-right", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A barrel button that is pressed after the pen touched does not change the button of the press that is going on.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheBarrelButtonPressedLaterKeepsTheLeftButton()
    {
        var calls = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.Move, PenX, PenY, 0);
            host.Pen(HostPointerAction.Down, PenX, PenY);
            host.Pen(HostPointerAction.Move, PenX + 1, PenY, PenTouchHarness.DefaultPressure, HostPenState.Barrel);
            host.Pen(HostPointerAction.Up, PenX + 1, PenY, 0, HostPenState.Barrel);
            return string.Join(",", host.Promotion.Calls);
        });
        await Assert.That(calls.Contains("-right", StringComparison.Ordinal)).IsFalse();
        await Assert.That(calls.Contains("up", StringComparison.Ordinal)).IsTrue();
    }
}
