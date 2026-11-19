// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation;

/// <summary>Shows the cursor of the element under the pointer over the native window of a window. This class is an RPF addition to WPF.</summary>
public static class WindowCursorRouter
{
    /// <summary>Asks the element that captured the mouse, or else the deepest element under the pointer, for its cursor and shows it over the window.</summary>
    /// <param name="window">The window the pointer is over.</param>
    /// <param name="hit">The deepest visual under the pointer, or null when the pointer is over no visual.</param>
    /// <returns>Whether the native window of the window applied the cursor.</returns>
    public static bool UpdateCursor(Window window, Visual? hit)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (window.NativeHost is not ICursorWindowHost host)
        {
            return false;
        }

        IInputElement? target = Mouse.Captured;
        if (target is null)
        {
            for (var visual = hit; visual is not null && target is null; visual = visual.ParentVisual)
            {
                target = visual as UIElement;
            }
        }

        Mouse.PrimaryDevice.RecordCursorTarget(target);
        var cursor = Mouse.PrimaryDevice.ResolveCursor(target, out _);
        return host.SetCursor(cursor.GetCursorType(), cursor.GetData());
    }
}
