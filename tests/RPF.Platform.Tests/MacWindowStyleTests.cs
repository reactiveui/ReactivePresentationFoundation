// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the style mask parts of a Cocoa window that a border style and a resize mode ask for, which needs no Cocoa APIs.</summary>
public sealed class MacWindowStyleTests
{
    /// <summary>A resizable borderless window keeps the resizable mask, so AppKit resizes it at its edges.</summary>
    /// <param name="mode">The resize mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ResizeMode.CanResize)]
    [Arguments(ResizeMode.CanResizeWithGrip)]
    public async Task BorderlessWindowThatCanResizeIsResizable(ResizeMode mode)
    {
        var style = MacWindowStyle.Of(WindowStyle.None, mode, tool: false);

        using (Assert.Multiple())
        {
            await Assert.That(style.Resizable).IsTrue();
            await Assert.That(style.Titled).IsFalse();
            await Assert.That(style.Closable).IsFalse();
        }
    }

    /// <summary>A borderless window that cannot be resized by the user has no resizable mask.</summary>
    /// <param name="mode">The resize mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ResizeMode.NoResize)]
    [Arguments(ResizeMode.CanMinimize)]
    public async Task BorderlessWindowThatCannotResizeIsNotResizable(ResizeMode mode) =>
        await Assert.That(MacWindowStyle.Of(WindowStyle.None, mode, tool: false).Resizable).IsFalse();

    /// <summary>A titled window is resizable only for the resize modes that allow it.</summary>
    /// <param name="mode">The resize mode.</param>
    /// <param name="expected">Whether the resizable mask is set.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ResizeMode.CanResize, true)]
    [Arguments(ResizeMode.CanResizeWithGrip, true)]
    [Arguments(ResizeMode.CanMinimize, false)]
    [Arguments(ResizeMode.NoResize, false)]
    public async Task TitledWindowIsResizableOnlyWhenTheModeAllowsIt(ResizeMode mode, bool expected) =>
        await Assert.That(MacWindowStyle.Of(WindowStyle.SingleBorderWindow, mode, tool: false).Resizable).IsEqualTo(expected);

    /// <summary>Only a window with the no-resize mode loses the minimise button.</summary>
    /// <param name="mode">The resize mode.</param>
    /// <param name="expected">Whether the miniaturizable mask is set.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ResizeMode.CanResize, true)]
    [Arguments(ResizeMode.CanResizeWithGrip, true)]
    [Arguments(ResizeMode.CanMinimize, true)]
    [Arguments(ResizeMode.NoResize, false)]
    public async Task OnlyNoResizeClearsTheMiniaturizableMask(ResizeMode mode, bool expected) =>
        await Assert.That(MacWindowStyle.Of(WindowStyle.ThreeDBorderWindow, mode, tool: false).Miniaturizable).IsEqualTo(expected);

    /// <summary>A tool window gets the utility look and a titled window gets a close button.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToolWindowIsATitledUtilityWindow()
    {
        var style = MacWindowStyle.Of(WindowStyle.ToolWindow, ResizeMode.CanResize, tool: true);

        using (Assert.Multiple())
        {
            await Assert.That(style.Utility).IsTrue();
            await Assert.That(style.Titled).IsTrue();
            await Assert.That(style.Closable).IsTrue();
        }
    }
}
