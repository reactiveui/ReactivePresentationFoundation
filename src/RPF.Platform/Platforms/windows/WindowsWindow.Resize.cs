// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (_GetHTFromResizeGripDirection).
using System.Windows.Shell;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Starts a resize of the window from one of its edges or corners.</summary>
internal sealed partial class WindowsWindow
{
    /// <summary>The WM_NCLBUTTONDOWN message, which starts the system loop of the edge it names.</summary>
    private const uint NonClientButtonDown = 0x00A1;

    /// <summary>The HTLEFT hit test code.</summary>
    private const nuint HitLeft = 10;

    /// <summary>The HTRIGHT hit test code.</summary>
    private const nuint HitRight = 11;

    /// <summary>The HTTOP hit test code.</summary>
    private const nuint HitTop = 12;

    /// <summary>The HTTOPLEFT hit test code.</summary>
    private const nuint HitTopLeft = 13;

    /// <summary>The HTTOPRIGHT hit test code.</summary>
    private const nuint HitTopRight = 14;

    /// <summary>The HTBOTTOM hit test code.</summary>
    private const nuint HitBottom = 15;

    /// <summary>The HTBOTTOMLEFT hit test code.</summary>
    private const nuint HitBottomLeft = 16;

    /// <summary>The HTBOTTOMRIGHT hit test code.</summary>
    private const nuint HitBottomRight = 17;

    /// <summary>Maps a resize direction to the hit test code (HTLEFT to HTBOTTOMRIGHT) of the edge.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The hit test code, or zero for no direction.</returns>
    internal static nuint ToHitTest(ResizeGripDirection direction) => direction switch
    {
        ResizeGripDirection.Left => HitLeft,
        ResizeGripDirection.Right => HitRight,
        ResizeGripDirection.Top => HitTop,
        ResizeGripDirection.TopLeft => HitTopLeft,
        ResizeGripDirection.TopRight => HitTopRight,
        ResizeGripDirection.Bottom => HitBottom,
        ResizeGripDirection.BottomLeft => HitBottomLeft,
        ResizeGripDirection.BottomRight => HitBottomRight,
        _ => 0,
    };

    /// <summary>Starts the system resize loop from the pointer press in progress, as a drag of the border does.</summary>
    /// <param name="direction">The edge or corner.</param>
    /// <returns>Whether the loop ran.</returns>
    internal bool BeginResize(ResizeGripDirection direction)
    {
        var hit = ToHitTest(direction);
        if (Handle == 0 || !LeftButtonDown || hit == 0)
        {
            return false;
        }

        _ = UnsafeNativeMethods.ReleaseCapture();
        _ = UnsafeNativeMethods.SendMessage(Handle, NonClientButtonDown, hit, 0);
        return true;
    }
}
