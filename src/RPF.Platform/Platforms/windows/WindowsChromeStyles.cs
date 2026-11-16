// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (CreateAllStyle, CreateWindowStyle, CreateResizibility, SetTaskbarStatus).
namespace RPF.Platform.Windows;

/// <summary>Maps the chrome of a window to Win32 window styles, as WPF does.</summary>
internal static class WindowsChromeStyles
{
    /// <summary>The WS_CAPTION style, which is WS_BORDER and WS_DLGFRAME.</summary>
    internal const uint Caption = 0x00C00000;

    /// <summary>The WS_THICKFRAME style, which gives the window a sizing border.</summary>
    internal const uint ThickFrame = 0x00040000;

    /// <summary>The WS_MAXIMIZEBOX style.</summary>
    internal const uint MaximizeBox = 0x00010000;

    /// <summary>The WS_MINIMIZEBOX style.</summary>
    internal const uint MinimizeBox = 0x00020000;

    /// <summary>The WS_SYSMENU style, which every WPF window has.</summary>
    internal const uint SystemMenu = 0x00080000;

    /// <summary>The WS_CLIPCHILDREN style.</summary>
    internal const uint ClipChildren = 0x02000000;

    /// <summary>The WS_EX_CLIENTEDGE extended style, which draws a three-dimensional border.</summary>
    internal const uint ExClientEdge = 0x00000200;

    /// <summary>The WS_EX_APPWINDOW extended style, which forces a taskbar button.</summary>
    internal const uint ExAppWindow = 0x00040000;

    /// <summary>The WS_EX_LAYERED extended style, which gives the window per-pixel alpha.</summary>
    internal const uint ExLayered = 0x00080000;

    /// <summary>The style bits that the chrome of a window controls.</summary>
    internal const uint ManagedStyle = Caption | ThickFrame | MaximizeBox | MinimizeBox;

    /// <summary>The extended style bits that the chrome of a window controls after creation.</summary>
    internal const uint ManagedExtendedStyle = ExClientEdge | Interop.Win32.ExToolWindow | ExAppWindow;

    /// <summary>Computes the window styles of a chrome.</summary>
    /// <param name="chrome">The chrome.</param>
    /// <returns>The window style and the extended window style.</returns>
    internal static (uint Style, uint ExtendedStyle) Compute(in NativeWindowChrome chrome)
    {
        var (border, extended) = chrome.Style switch
        {
            WindowStyle.SingleBorderWindow => (Caption, 0U),
            WindowStyle.ThreeDBorderWindow => (Caption, ExClientEdge),
            WindowStyle.ToolWindow => (Caption, Interop.Win32.ExToolWindow),
            _ => (0U, 0U),
        };
        var style = ClipChildren | SystemMenu | border;
        style |= chrome.ResizeMode switch
        {
            ResizeMode.CanMinimize => MinimizeBox,
            ResizeMode.CanResize or ResizeMode.CanResizeWithGrip => ThickFrame | MaximizeBox | MinimizeBox,
            _ => 0U,
        };
        if (chrome.AllowsTransparency)
        {
            // A per-pixel alpha window has no non-client area that the system could draw, so it has no sizing border either.
            style &= ~ThickFrame;
            extended |= ExLayered;
        }

        if (chrome.ShowInTaskbar)
        {
            extended |= ExAppWindow;
        }

        return (style, extended);
    }
}
