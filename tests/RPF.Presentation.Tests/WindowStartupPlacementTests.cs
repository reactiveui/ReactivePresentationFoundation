// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the startup positions of windows against the calculations of WPF.</summary>
public sealed class WindowStartupPlacementTests
{
    /// <summary>The work area used by the tests.</summary>
    private static readonly Rect WorkArea = new(0, 40, 1000, 760);

    /// <summary>The size of the window that is placed.</summary>
    private static readonly Size WindowSize = new(300, 200);

    /// <summary>The position the calculation starts from.</summary>
    private static readonly Point Start = new(12, 34);

    /// <summary>The position of a window of <see cref="WindowSize"/> that is centered in <see cref="WorkArea"/>.</summary>
    private static readonly Point CenteredInWorkArea = new(350, 320);

    /// <summary>The bounds of an owner in the middle of the work area.</summary>
    private static readonly Rect MiddleOwner = new(100, 100, 600, 400);

    /// <summary>The position of a window of <see cref="WindowSize"/> that is centered over <see cref="MiddleOwner"/>.</summary>
    private static readonly Point CenteredOverOwner = new(250, 200);

    /// <summary>The bounds of an owner in the bottom right corner of the work area.</summary>
    private static readonly Rect OwnerAtBottomRight = new(900, 700, 100, 100);

    /// <summary>The position that keeps a window of <see cref="WindowSize"/> inside the bottom right corner of the work area.</summary>
    private static readonly Point ClampedToBottomRight = new(700, 600);

    /// <summary>The bounds of an owner in the top left corner of the work area.</summary>
    private static readonly Rect OwnerAtTopLeft = new(0, 40, 50, 50);

    /// <summary>The position that keeps a window of <see cref="WindowSize"/> inside the top left corner of the work area.</summary>
    private static readonly Point ClampedToTopLeft = new(0, 40);

    /// <summary>Verifies a manual startup location keeps the position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ManualKeepsThePosition()
    {
        var position = Start;
        var changed = WindowStartupPlacement.TryCalculate(WindowStartupLocation.Manual, WindowSize, Rect.Empty, Rect.Empty, WorkArea, ref position);
        await Assert.That(changed).IsFalse();
        await Assert.That(position).IsEqualTo(Start);
    }

    /// <summary>Verifies the window is centered in the work area of the screen, not in the whole screen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenterScreenCentersInTheWorkArea()
    {
        var position = Start;
        var changed = WindowStartupPlacement.TryCalculate(WindowStartupLocation.CenterScreen, WindowSize, Rect.Empty, Rect.Empty, WorkArea, ref position);
        await Assert.That(changed).IsTrue();
        await Assert.That(position).IsEqualTo(CenteredInWorkArea);
    }

    /// <summary>Verifies centering on a screen that is unknown changes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenterScreenWithoutWorkAreaChangesNothing()
    {
        var position = Start;
        var changed = WindowStartupPlacement.TryCalculate(WindowStartupLocation.CenterScreen, WindowSize, Rect.Empty, Rect.Empty, Rect.Empty, ref position);
        await Assert.That(changed).IsFalse();
        await Assert.That(position).IsEqualTo(Start);
    }

    /// <summary>Verifies the window is centered over the bounds of its owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenterOwnerCentersOverTheOwner()
    {
        var position = Start;
        _ = WindowStartupPlacement.TryCalculate(WindowStartupLocation.CenterOwner, WindowSize, MiddleOwner, WorkArea, WorkArea, ref position);
        await Assert.That(position).IsEqualTo(CenteredOverOwner);
    }

    /// <summary>Verifies the window is kept inside the work area when the owner is near an edge, as WinForms and WPF do.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenterOwnerStaysInsideTheWorkArea()
    {
        var bottomRight = Start;
        var topLeft = Start;
        _ = WindowStartupPlacement.TryCalculate(WindowStartupLocation.CenterOwner, WindowSize, OwnerAtBottomRight, WorkArea, WorkArea, ref bottomRight);
        _ = WindowStartupPlacement.TryCalculate(WindowStartupLocation.CenterOwner, WindowSize, OwnerAtTopLeft, WorkArea, WorkArea, ref topLeft);
        await Assert.That(bottomRight).IsEqualTo(ClampedToBottomRight);
        await Assert.That(topLeft).IsEqualTo(ClampedToTopLeft);
    }

    /// <summary>Verifies centering over an owner whose bounds are unknown changes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenterOwnerWithoutOwnerChangesNothing()
    {
        var position = Start;
        var changed = WindowStartupPlacement.TryCalculate(WindowStartupLocation.CenterOwner, WindowSize, Rect.Empty, Rect.Empty, WorkArea, ref position);
        await Assert.That(changed).IsFalse();
        await Assert.That(position).IsEqualTo(Start);
    }
}
