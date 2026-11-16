// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Shell;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Verifies the Win32 styles of each chrome against the styles that WPF creates its windows with.</summary>
public sealed class WindowsChromeStylesTests
{
    /// <summary>The styles of a window with a border, a sizing frame and both caption buttons, as WPF creates it.</summary>
    private const uint DefaultStyle = WindowsChromeStyles.ClipChildren | WindowsChromeStyles.SystemMenu | WindowsChromeStyles.Caption
        | WindowsChromeStyles.ThickFrame | WindowsChromeStyles.MaximizeBox | WindowsChromeStyles.MinimizeBox;

    /// <summary>The resize directions map to the hit test codes that start the system resize loop of the edge.</summary>
    /// <param name="direction">The direction.</param>
    /// <param name="code">The hit test code.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ResizeGripDirection.None, 0U)]
    [Arguments(ResizeGripDirection.Left, 10U)]
    [Arguments(ResizeGripDirection.Right, 11U)]
    [Arguments(ResizeGripDirection.Top, 12U)]
    [Arguments(ResizeGripDirection.TopLeft, 13U)]
    [Arguments(ResizeGripDirection.TopRight, 14U)]
    [Arguments(ResizeGripDirection.Bottom, 15U)]
    [Arguments(ResizeGripDirection.BottomLeft, 16U)]
    [Arguments(ResizeGripDirection.BottomRight, 17U)]
    public async Task ResizeDirectionsMapToHitTestCodes(ResizeGripDirection direction, uint code) =>
        await Assert.That((uint)WindowsWindow.ToHitTest(direction)).IsEqualTo(code);

    /// <summary>The default chrome has the style of an overlapped window and a taskbar button.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultChromeIsAnOverlappedWindowWithATaskbarButton()
    {
        var (style, extended) = WindowsChromeStyles.Compute(new(WindowStyle.SingleBorderWindow, ResizeMode.CanResize, true, false));
        await Assert.That(style).IsEqualTo(DefaultStyle);
        await Assert.That(extended).IsEqualTo(WindowsChromeStyles.ExAppWindow);
    }

    /// <summary>The window style decides the caption and the border styles of the extended style.</summary>
    /// <param name="style">The window style.</param>
    /// <param name="caption">Whether the window has a caption.</param>
    /// <param name="extra">The extended style bit the window style adds.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(WindowStyle.None, false, 0U)]
    [Arguments(WindowStyle.SingleBorderWindow, true, 0U)]
    [Arguments(WindowStyle.ThreeDBorderWindow, true, WindowsChromeStyles.ExClientEdge)]
    [Arguments(WindowStyle.ToolWindow, true, Win32.ExToolWindow)]
    public async Task WindowStyleSelectsCaptionAndBorder(WindowStyle style, bool caption, uint extra)
    {
        var (bits, extended) = WindowsChromeStyles.Compute(new(style, ResizeMode.NoResize, false, false));
        await Assert.That((bits & WindowsChromeStyles.Caption) == WindowsChromeStyles.Caption).IsEqualTo(caption);
        await Assert.That(extended).IsEqualTo(extra);
    }

    /// <summary>The resize mode decides the sizing frame and the caption buttons.</summary>
    /// <param name="mode">The resize mode.</param>
    /// <param name="expected">The style bits the mode adds.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ResizeMode.NoResize, 0U)]
    [Arguments(ResizeMode.CanMinimize, WindowsChromeStyles.MinimizeBox)]
    [Arguments(ResizeMode.CanResize, WindowsChromeStyles.ThickFrame | WindowsChromeStyles.MaximizeBox | WindowsChromeStyles.MinimizeBox)]
    [Arguments(ResizeMode.CanResizeWithGrip, WindowsChromeStyles.ThickFrame | WindowsChromeStyles.MaximizeBox | WindowsChromeStyles.MinimizeBox)]
    public async Task ResizeModeSelectsFrameAndButtons(ResizeMode mode, uint expected)
    {
        var (bits, _) = WindowsChromeStyles.Compute(new(WindowStyle.SingleBorderWindow, mode, true, false));
        await Assert.That(bits & (WindowsChromeStyles.ThickFrame | WindowsChromeStyles.MaximizeBox | WindowsChromeStyles.MinimizeBox)).IsEqualTo(expected);
    }

    /// <summary>A window without a taskbar button does not force one.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowWithoutTaskbarButtonHasNoAppWindowStyle()
    {
        var (_, extended) = WindowsChromeStyles.Compute(new(WindowStyle.SingleBorderWindow, ResizeMode.CanResize, false, false));
        await Assert.That(extended & WindowsChromeStyles.ExAppWindow).IsEqualTo(0U);
    }

    /// <summary>A window with per-pixel alpha is layered and has no sizing frame, because the system draws no frame for it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TransparentWindowIsLayeredWithoutSizingFrame()
    {
        var (style, extended) = WindowsChromeStyles.Compute(new(WindowStyle.None, ResizeMode.CanResize, true, true));
        await Assert.That(extended & WindowsChromeStyles.ExLayered).IsEqualTo(WindowsChromeStyles.ExLayered);
        await Assert.That(style & WindowsChromeStyles.ThickFrame).IsEqualTo(0U);
        await Assert.That(style & WindowsChromeStyles.Caption).IsEqualTo(0U);
    }
}
