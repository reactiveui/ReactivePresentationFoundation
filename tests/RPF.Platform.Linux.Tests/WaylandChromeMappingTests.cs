// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Shell;

namespace RPF.Platform.Linux.Tests;

/// <summary>Verifies how the chrome of a window maps to the requests that a Wayland compositor receives.</summary>
public sealed class WaylandChromeMappingTests
{
    /// <summary>A window with a border is decorated by the compositor and a borderless window is not.</summary>
    /// <param name="style">The border style.</param>
    /// <param name="decorated">Whether the compositor draws the decorations.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(WindowStyle.None, false)]
    [Arguments(WindowStyle.SingleBorderWindow, true)]
    [Arguments(WindowStyle.ThreeDBorderWindow, true)]
    [Arguments(WindowStyle.ToolWindow, true)]
    public async Task OnlyBorderedWindowsAreDecorated(WindowStyle style, bool decorated)
    {
        var chrome = WaylandNativeWindowBackend.ToWaylandChrome(new(style, ResizeMode.CanResize, true, false));
        await Assert.That(chrome.Decorated).IsEqualTo(decorated);
    }

    /// <summary>A window that the user cannot resize gets a fixed size.</summary>
    /// <param name="mode">The resize mode.</param>
    /// <param name="fixedSize">Whether the size is fixed.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ResizeMode.NoResize, true)]
    [Arguments(ResizeMode.CanMinimize, true)]
    [Arguments(ResizeMode.CanResize, false)]
    [Arguments(ResizeMode.CanResizeWithGrip, false)]
    public async Task OnlyResizableWindowsKeepTheirLimits(ResizeMode mode, bool fixedSize)
    {
        var chrome = WaylandNativeWindowBackend.ToWaylandChrome(new(WindowStyle.SingleBorderWindow, mode, true, false));
        await Assert.That(chrome.FixedSize).IsEqualTo(fixedSize);
    }

    /// <summary>The resize directions map to the resize_edge values of xdg_toplevel.</summary>
    /// <param name="direction">The direction.</param>
    /// <param name="edge">The resize_edge value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ResizeGripDirection.None, 0U)]
    [Arguments(ResizeGripDirection.Top, 1U)]
    [Arguments(ResizeGripDirection.Bottom, 2U)]
    [Arguments(ResizeGripDirection.Left, 4U)]
    [Arguments(ResizeGripDirection.TopLeft, 5U)]
    [Arguments(ResizeGripDirection.BottomLeft, 6U)]
    [Arguments(ResizeGripDirection.Right, 8U)]
    [Arguments(ResizeGripDirection.TopRight, 9U)]
    [Arguments(ResizeGripDirection.BottomRight, 10U)]
    public async Task ResizeDirectionsMapToXdgEdges(ResizeGripDirection direction, uint edge) =>
        await Assert.That(WaylandNativeWindowBackend.ToResizeEdge(direction)).IsEqualTo(edge);

    /// <summary>Transparency maps to frames with an alpha channel.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TransparencyMapsToAlphaFrames()
    {
        var transparent = WaylandNativeWindowBackend.ToWaylandChrome(new(WindowStyle.None, ResizeMode.NoResize, false, true));
        var opaque = WaylandNativeWindowBackend.ToWaylandChrome(new(WindowStyle.None, ResizeMode.NoResize, false, false));
        await Assert.That(transparent.Transparent).IsTrue();
        await Assert.That(opaque.Transparent).IsFalse();
    }
}
