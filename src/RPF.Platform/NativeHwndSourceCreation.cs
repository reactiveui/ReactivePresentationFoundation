// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Describes the native window that a window source asks for.</summary>
/// <param name="ClassStyle">The window class style, as the window class of Windows takes it.</param>
/// <param name="Style">The window style.</param>
/// <param name="ExtendedStyle">The extended window style.</param>
/// <param name="X">The horizontal position, or <see cref="UseDefault"/>.</param>
/// <param name="Y">The vertical position, or <see cref="UseDefault"/>.</param>
/// <param name="Width">The width in device pixels.</param>
/// <param name="Height">The height in device pixels.</param>
/// <param name="Name">The window name, which is the title of a top-level window.</param>
/// <param name="Parent">The parent window in the handle space of the platform, or zero for a top-level window.</param>
/// <param name="AdjustSizingForNonClientArea">Whether the size is the size of the client area.</param>
/// <param name="UsesPerPixelOpacity">Whether the window blends per pixel with what is behind it.</param>
internal sealed record NativeHwndSourceCreation(
    uint ClassStyle,
    uint Style,
    uint ExtendedStyle,
    int X,
    int Y,
    int Width,
    int Height,
    string Name,
    long Parent,
    bool AdjustSizingForNonClientArea,
    bool UsesPerPixelOpacity)
{
    /// <summary>The position value that leaves the placement to the system.</summary>
    internal const int UseDefault = int.MinValue;

    /// <summary>The window style bit WS_CHILD.</summary>
    internal const uint ChildStyle = 0x40000000;

    /// <summary>The window style bit WS_VISIBLE.</summary>
    internal const uint VisibleStyle = 0x10000000;

    /// <summary>The window style bit WS_CAPTION.</summary>
    internal const uint CaptionStyle = 0x00C00000;

    /// <summary>The window style bit WS_THICKFRAME.</summary>
    internal const uint ThickFrameStyle = 0x00040000;

    /// <summary>The window style bit WS_MINIMIZEBOX.</summary>
    internal const uint MinimizeBoxStyle = 0x00020000;

    /// <summary>The window style bit WS_MAXIMIZEBOX.</summary>
    internal const uint MaximizeBoxStyle = 0x00010000;

    /// <summary>The window style bit WS_SYSMENU.</summary>
    internal const uint SystemMenuStyle = 0x00080000;

    /// <summary>The extended window style bit WS_EX_TOOLWINDOW.</summary>
    internal const uint ToolWindowExtendedStyle = 0x00000080;

    /// <summary>The extended window style bit WS_EX_TOPMOST.</summary>
    internal const uint TopmostExtendedStyle = 0x00000008;

    /// <summary>Gets whether the window is a child of another window.</summary>
    internal bool IsChild => (Style & ChildStyle) != 0 && Parent != 0;

    /// <summary>Gets whether the window is created visible.</summary>
    internal bool IsVisible => (Style & VisibleStyle) != 0;

    /// <summary>Gets whether the window has a title bar.</summary>
    internal bool HasCaption => (Style & CaptionStyle) == CaptionStyle;

    /// <summary>Gets whether the user can change the size of the window.</summary>
    internal bool IsResizable => (Style & ThickFrameStyle) != 0;

    /// <summary>Gets whether the window stays above other windows.</summary>
    internal bool IsTopmost => (ExtendedStyle & TopmostExtendedStyle) != 0;

    /// <summary>Gets whether the window has no taskbar button.</summary>
    internal bool IsToolWindow => (ExtendedStyle & ToolWindowExtendedStyle) != 0;
}
