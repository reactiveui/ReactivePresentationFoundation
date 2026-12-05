// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (_UpdateSystemMenu).
namespace RPF.Platform.Windows;

/// <summary>Decides which items of the system menu are enabled for a window state and style. Nothing here calls into the system.</summary>
internal static class WindowsSystemMenuTable
{
    /// <summary>The <c>WM_SYSCOMMAND</c> message.</summary>
    internal const uint SystemCommandMessage = 0x0112;

    /// <summary>The <c>SC_SIZE</c> command.</summary>
    internal const uint CommandSize = 0xF000;

    /// <summary>The <c>SC_MOVE</c> command.</summary>
    internal const uint CommandMove = 0xF010;

    /// <summary>The <c>SC_MINIMIZE</c> command.</summary>
    internal const uint CommandMinimize = 0xF020;

    /// <summary>The <c>SC_MAXIMIZE</c> command.</summary>
    internal const uint CommandMaximize = 0xF030;

    /// <summary>The <c>SC_RESTORE</c> command.</summary>
    internal const uint CommandRestore = 0xF120;

    /// <summary>The <c>SIZE_MAXIMIZED</c> value of the word parameter of <c>WM_SIZE</c>.</summary>
    internal const nuint SizeMaximized = 2;

    /// <summary>The <c>HTCAPTION</c> hit test code.</summary>
    internal const nuint HitCaption = 2;

    /// <summary>The <c>WS_VISIBLE</c> style.</summary>
    internal const uint VisibleStyle = 0x10000000;

    /// <summary>The <c>WS_THICKFRAME</c> style.</summary>
    internal const uint ThickFrameStyle = 0x00040000;

    /// <summary>The <c>WS_MAXIMIZEBOX</c> style.</summary>
    internal const uint MaximizeBoxStyle = 0x00010000;

    /// <summary>The <c>WS_MINIMIZEBOX</c> style.</summary>
    internal const uint MinimizeBoxStyle = 0x00020000;

    /// <summary>Decides which items are enabled.</summary>
    /// <param name="state">The state of the window.</param>
    /// <param name="style">The <c>WS_*</c> style bits of the window.</param>
    /// <returns>The states of the five items.</returns>
    internal static SystemMenuItems Decide(WindowState state, uint style)
    {
        var canMinimize = (style & MinimizeBoxStyle) != 0;
        var canMaximize = (style & MaximizeBoxStyle) != 0;
        var canSize = (style & ThickFrameStyle) != 0;
        return state switch
        {
            WindowState.Maximized => new(Restore: true, Move: false, Size: false, Minimize: canMinimize, Maximize: false),
            WindowState.Minimized => new(Restore: true, Move: false, Size: false, Minimize: false, Maximize: canMaximize),
            _ => new(Restore: false, Move: true, Size: canSize, Minimize: canMinimize, Maximize: canMaximize),
        };
    }
}
