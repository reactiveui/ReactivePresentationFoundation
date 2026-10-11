// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the frames the host computes while the user drags an edge or a corner of a borderless window, which needs no Cocoa APIs.</summary>
public sealed class MacEdgeResizeTests
{
    /// <summary>The left edge of the frame the drags start from.</summary>
    private const double Left = 100;

    /// <summary>The bottom edge of the frame the drags start from.</summary>
    private const double Bottom = 200;

    /// <summary>The width of the frame the drags start from.</summary>
    private const double Wide = 400;

    /// <summary>The height of the frame the drags start from.</summary>
    private const double Tall = 300;

    /// <summary>The movement of the pointer in most drags.</summary>
    private const double Delta = 20;

    /// <summary>A movement that is far larger than any limit.</summary>
    private const double Overshoot = 1000;

    /// <summary>The smallest width of the window.</summary>
    private const double MinWide = 300;

    /// <summary>The smallest height of the window.</summary>
    private const double MinTall = 250;

    /// <summary>The largest width of the window.</summary>
    private const double MaxWide = 600;

    /// <summary>The largest height of the window.</summary>
    private const double MaxTall = 500;

    /// <summary>The frame the drags start from.</summary>
    private static readonly MacFrame Start = Frame(Left, Bottom, Wide, Tall);

    /// <summary>The limits the drags run into.</summary>
    private static readonly MacSizeLimits Limits = MacSizeLimits.From(MinWide, MinTall, MaxWide, MaxTall);

    /// <summary>Dragging the right edge widens the window and keeps its left edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightEdgeWidensTheWindow() =>
        await Assert.That(MacEdgeResize.Resize(Start, Delta, Overshoot, ResizeGripDirection.Right, Limits)).IsEqualTo(Frame(Left, Bottom, Wide + Delta, Tall));

    /// <summary>Dragging the left edge moves the origin and keeps the right edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeftEdgeKeepsTheRightEdge() =>
        await Assert.That(MacEdgeResize.Resize(Start, -Delta, 0, ResizeGripDirection.Left, Limits)).IsEqualTo(Frame(Left - Delta, Bottom, Wide + Delta, Tall));

    /// <summary>Dragging the top edge upward makes the window taller because y grows upward in Cocoa.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TopEdgeUpwardMakesTheWindowTaller() =>
        await Assert.That(MacEdgeResize.Resize(Start, 0, Delta, ResizeGripDirection.Top, Limits)).IsEqualTo(Frame(Left, Bottom, Wide, Tall + Delta));

    /// <summary>Dragging the bottom edge downward makes the window taller and moves the origin down.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BottomEdgeDownwardMovesTheOrigin() =>
        await Assert.That(MacEdgeResize.Resize(Start, 0, -Delta, ResizeGripDirection.Bottom, Limits)).IsEqualTo(Frame(Left, Bottom - Delta, Wide, Tall + Delta));

    /// <summary>Dragging a corner changes both axes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CornerChangesBothAxes() =>
        await Assert.That(MacEdgeResize.Resize(Start, -Delta, -Delta, ResizeGripDirection.BottomLeft, Limits))
            .IsEqualTo(Frame(Left - Delta, Bottom - Delta, Wide + Delta, Tall + Delta));

    /// <summary>A limit stops the size and the opposite edge stays where it is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LimitsStopTheSizeAndKeepTheOppositeEdge()
    {
        var shrunk = MacEdgeResize.Resize(Start, Wide, 0, ResizeGripDirection.Left, Limits);
        var grown = MacEdgeResize.Resize(Start, 0, Overshoot, ResizeGripDirection.Top, Limits);

        using (Assert.Multiple())
        {
            await Assert.That(shrunk).IsEqualTo(Frame(Left + Wide - MinWide, Bottom, MinWide, Tall));
            await Assert.That(grown).IsEqualTo(Frame(Left, Bottom, Wide, MaxTall));
        }
    }

    /// <summary>A direction that grabs no edge changes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoDirectionChangesNothing() =>
        await Assert.That(MacEdgeResize.Resize(Start, Delta, Delta, ResizeGripDirection.None, Limits)).IsEqualTo(Start);

    /// <summary>Creates a frame.</summary>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The bottom edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The frame.</returns>
    private static MacFrame Frame(double x, double y, double width, double height) => new(x, y, width, height);
}
