// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland;

namespace RPF.Platform.Linux.Tests;

/// <summary>Verifies how the window of a <c>WS_CHILD</c> source maps to the subsurface that stands for it on Wayland.</summary>
public sealed class WaylandChildSourceTests
{
    /// <summary>The horizontal position of the child in device pixels of its parent.</summary>
    private const int PixelX = 30;

    /// <summary>The vertical position of the child in device pixels of its parent.</summary>
    private const int PixelY = 51;

    /// <summary>The width of the child in device pixels.</summary>
    private const int PixelWidth = 200;

    /// <summary>The height of the child in device pixels.</summary>
    private const int PixelHeight = 101;

    /// <summary>The scale of the parent in the scaled tests.</summary>
    private const double TwiceScale = 2;

    /// <summary>The horizontal position of the child in logical units at the scale of the parent.</summary>
    private const int LogicalX = 15;

    /// <summary>The vertical position of the child in logical units: 51 over 2 rounds half away from zero.</summary>
    private const int LogicalY = 26;

    /// <summary>The width of the child in logical units.</summary>
    private const int LogicalWidth = 100;

    /// <summary>The height of the child in logical units: 101 over 2 rounds half away from zero.</summary>
    private const int LogicalHeight = 51;

    /// <summary>The fractional scale of the parent in the fraction test.</summary>
    private const double FractionalScale = 1.5;

    /// <summary>The horizontal position at the fractional scale: 30 over 1.5.</summary>
    private const int FractionalX = 20;

    /// <summary>The vertical position at the fractional scale: 51 over 1.5.</summary>
    private const int FractionalY = 34;

    /// <summary>The width at the fractional scale: 200 over 1.5 is 133.3.</summary>
    private const int FractionalWidth = 133;

    /// <summary>The height at the fractional scale: 101 over 1.5 is 67.3.</summary>
    private const int FractionalHeight = 67;

    /// <summary>The window style bits of a visible child window.</summary>
    private const uint ChildStyle = NativeHwndSourceCreation.ChildStyle | NativeHwndSourceCreation.VisibleStyle;

    /// <summary>The handle of the parent in the tests.</summary>
    private const long ParentHandle = 7;

    /// <summary>The position and the size convert from pixels of the parent to its logical units, rounding half away from zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BoundsConvertToLogicalUnits()
    {
        var bounds = WaylandChildSource.ToBounds(Creation(PixelX, PixelY, PixelWidth, PixelHeight), TwiceScale);

        await Assert.That(bounds).IsEqualTo(new(LogicalX, LogicalY, LogicalWidth, LogicalHeight));
    }

    /// <summary>The scale of one leaves the pixels as they are.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScaleOneKeepsThePixels()
    {
        var bounds = WaylandChildSource.ToBounds(Creation(PixelX, PixelY, PixelWidth, PixelHeight), 1);

        await Assert.That(bounds).IsEqualTo(new(PixelX, PixelY, PixelWidth, PixelHeight));
    }

    /// <summary>A fractional scale of the parent converts the pixels with the fraction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FractionalScaleConvertsWithTheFraction()
    {
        var bounds = WaylandChildSource.ToBounds(Creation(PixelX, PixelY, PixelWidth, PixelHeight), FractionalScale);

        await Assert.That(bounds).IsEqualTo(new(FractionalX, FractionalY, FractionalWidth, FractionalHeight));
    }

    /// <summary>A position that the parameters leave to the system is the origin, and a size without a value is one unit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsGiveTheOriginAndOneUnit()
    {
        var bounds = WaylandChildSource.ToBounds(
            Creation(NativeHwndSourceCreation.UseDefault, NativeHwndSourceCreation.UseDefault, NativeHwndSourceCreation.UseDefault, 0),
            TwiceScale);

        await Assert.That(bounds).IsEqualTo(new(0, 0, 1, 1));
    }

    /// <summary>A handle that is not the id of a surface names no window.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0L)]
    [Arguments(-1L)]
    [Arguments((long)uint.MaxValue + 1)]
    public async Task AHandleThatIsNoSurfaceIdFindsNoWindow(long handle)
    {
        await Assert.That(WaylandChildSource.FindBySurface(new Dictionary<ulong, WaylandWindow>().Values, handle)).IsNull();
    }

    /// <summary>A child style with a parent makes a child source, and the parent alone or the style alone does not.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OnlyAChildStyleWithAParentIsAChildSource()
    {
        var child = Creation(0, 0, PixelWidth, PixelHeight);
        var withoutParent = child with { Parent = 0 };
        var withoutStyle = child with { Style = NativeHwndSourceCreation.VisibleStyle };

        await Assert.That(child.IsChild).IsTrue();
        await Assert.That(withoutParent.IsChild).IsFalse();
        await Assert.That(withoutStyle.IsChild).IsFalse();
    }

    /// <summary>Creates the creation of a visible child source.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The creation.</returns>
    private static NativeHwndSourceCreation Creation(int x, int y, int width, int height) =>
        new(0, ChildStyle, 0, x, y, width, height, "child", ParentHandle, false, false);
}
