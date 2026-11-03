// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Imports an xdg-foreign handle as a GTK Wayland window's transient parent.</summary>
internal static class GtkWaylandParent
{
    /// <summary>Attempts to parent a GTK widget to the window identified by a raw exported handle.</summary>
    /// <param name="widget">The GTK top-level widget.</param>
    /// <param name="rawToken">The exported handle without the portal's backend prefix.</param>
    /// <returns>Whether GTK accepted the handle.</returns>
    internal static bool TrySetParent(nint widget, string rawToken)
    {
        if (widget == nint.Zero || string.IsNullOrEmpty(rawToken) || rawToken.Contains('\0'))
        {
            return false;
        }

        try
        {
            NativeMethods.RealizeWaylandParentWidget(widget);
            var window = NativeMethods.GetWaylandParentWindow(widget); // Borrowed from the widget; do not unref it.
            return window != nint.Zero &&
                NativeMethods.IsInstanceOf(window, NativeMethods.GetWaylandWindowType()) != 0 &&
                NativeMethods.SetTransientForExported(window, rawToken) != 0;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }
}
