// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Describes which parts of the style mask of a Cocoa window a chrome asks for. It uses no AppKit type, so it is tested on every platform.</summary>
/// <param name="Titled">Whether the window has a title bar.</param>
/// <param name="Closable">Whether the window has a close button.</param>
/// <param name="Miniaturizable">Whether the window can be minimised.</param>
/// <param name="Resizable">Whether the user can resize the window at its edges.</param>
/// <param name="Utility">Whether the window has the narrow title bar of a tool window.</param>
internal readonly record struct MacWindowStyle(bool Titled, bool Closable, bool Miniaturizable, bool Resizable, bool Utility)
{
    /// <summary>Chooses the style mask parts for a border style and a resize mode.</summary>
    /// <param name="style">The border style.</param>
    /// <param name="resizeMode">How the user can resize the window.</param>
    /// <param name="tool">Whether the window is a panel that can have the utility look.</param>
    /// <returns>
    /// A window without a border has no title bar and no close button but is still resizable at its edges when the resize mode allows it, because
    /// AppKit resizes a borderless window with the resizable mask natively. <see cref="ResizeMode.NoResize"/> and <see cref="ResizeMode.CanMinimize"/>
    /// clear the resizable mask of every window.
    /// </returns>
    internal static MacWindowStyle Of(WindowStyle style, ResizeMode resizeMode, bool tool)
    {
        var resizable = resizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip;
        var miniaturizable = resizeMode != ResizeMode.NoResize;
        var titled = style != WindowStyle.None;
        return new(titled, titled, miniaturizable, resizable, titled && tool);
    }
}
