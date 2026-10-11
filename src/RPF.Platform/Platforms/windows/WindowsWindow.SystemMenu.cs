// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (_HandleSize, _HandleNCRButtonUp).
namespace RPF.Platform.Windows;

/// <summary>Keeps the system menu of a window with a <c>WindowChrome</c> in step with its state and opens it from the caption.</summary>
internal sealed partial class WindowsWindow
{
    /// <summary>Enables and disables the items of the system menu of this window.</summary>
    private readonly WindowsSystemMenuUpdater _systemMenu = new(Win32SystemMenuApi.Instance);

    /// <summary>Handles <c>WM_SIZE</c>: a maximize is known to the system before the window knows it, so the menu is updated for it at once.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The kind of the size change.</param>
    /// <param name="longParameter">The new client size.</param>
    /// <returns>The default result.</returns>
    private nint SizeChanged(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        WindowState? assumed = wordParameter == WindowsSystemMenuTable.SizeMaximized ? WindowState.Maximized : null;
        _systemMenu.Update(window, assumed);
        return Default(window, message, wordParameter, longParameter);
    }

    /// <summary>Handles <c>WM_NCRBUTTONUP</c>: a right click on the caption opens the system menu, as the system does for a window with a standard frame.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The hit test code.</param>
    /// <param name="longParameter">The screen position of the pointer in device pixels.</param>
    /// <returns>The default result.</returns>
    private nint NonClientRightButtonUp(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        if (wordParameter == WindowsSystemMenuTable.HitCaption)
        {
            var (x, y) = WindowsChromeFrame.ScreenPoint(longParameter);
            _systemMenu.Show(window, x, y);
        }

        return Default(window, message, wordParameter, longParameter);
    }
}
