// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation;

/// <summary>Tells the mouse device what the native window of a window reports about the pointer. This class is an RPF addition to WPF.</summary>
public static class WindowPointerRouter
{
    /// <summary>Ends the mouse over state of the elements of a window when the pointer left the window, and raises mouse leave on them.</summary>
    /// <param name="root">The root visual of the window the pointer left.</param>
    public static void PointerLeft(Visual root)
    {
        ArgumentNullException.ThrowIfNull(root);
        Mouse.PrimaryDevice.PointerLeft(root);
    }
}
