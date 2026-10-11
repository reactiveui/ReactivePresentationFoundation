// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using RPF.Presentation;

namespace Microsoft.Win32;

/// <summary>Imports a foreign X11 window as the GTK chooser's transient parent.</summary>
internal static class GtkX11Parent
{
    /// <summary>Checks whether a realized chooser uses an X11 display.</summary>
    /// <param name="widget">The GTK top-level widget.</param>
    /// <returns>Whether the chooser's display is X11.</returns>
    internal static bool IsX11Display(nint widget)
    {
        if (!OperatingSystem.IsLinux() || widget == 0)
        {
            return false;
        }

        try
        {
            NativeMethods.RealizeWaylandParentWidget(widget);
            var window = NativeMethods.GetWaylandParentWindow(widget);
            var display = window == 0 ? 0 : NativeMethods.GetParentDisplay(window);
            return display != 0 && NativeMethods.IsInstanceOf(display, NativeMethods.GetX11DisplayType()) != 0;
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

    /// <summary>Applies the host's live X11 parent to the chooser.</summary>
    /// <param name="widget">The GTK top-level widget.</param>
    /// <param name="host">The host retaining the native owner.</param>
    internal static void Apply(nint widget, IX11DialogParentHost host)
    {
        var windowId = host.X11WindowId;
        var displayName = host.X11DisplayName;
        Apply(widget, windowId, displayName);
    }

    /// <summary>Applies a previously captured X11 owner identity to the chooser.</summary>
    /// <param name="widget">The GTK top-level widget.</param>
    /// <param name="windowId">The owner's X11 window ID.</param>
    /// <param name="displayName">The owner's canonical display name.</param>
    internal static void Apply(nint widget, ulong windowId, string? displayName)
    {
        if (!HasValidIdentity(widget, windowId, displayName))
        {
            throw new InvalidOperationException("The X11 dialog owner does not have a valid window ID and display name.");
        }

        if (!OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException("GTK X11 dialog parenting is available only on Linux.");
        }

        try
        {
            NativeMethods.RealizeWaylandParentWidget(widget);
            var window = NativeMethods.GetWaylandParentWindow(widget); // Borrowed from the widget.
            var display = window == 0 ? 0 : NativeMethods.GetParentDisplay(window); // Borrowed from the window.
            if (display == 0 || NativeMethods.IsInstanceOf(display, NativeMethods.GetX11DisplayType()) == 0)
            {
                throw new PlatformNotSupportedException("The GTK chooser is not using an X11 display.");
            }

            var actualName = Marshal.PtrToStringUTF8(NativeMethods.GetParentDisplayName(display));
            if (!string.Equals(displayName, actualName, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The X11 dialog owner and GTK chooser use different displays.");
            }

            SetParent(display, window, (nuint)windowId);
        }
        catch (DllNotFoundException exception)
        {
            throw new PlatformNotSupportedException("GTK X11 dialog parenting is unavailable.", exception);
        }
        catch (EntryPointNotFoundException exception)
        {
            throw new PlatformNotSupportedException("GTK X11 dialog parenting is unavailable.", exception);
        }
    }

    /// <summary>Traps X protocol errors while importing and applying the foreign parent.</summary>
    /// <param name="display">The borrowed GDK X11 display.</param>
    /// <param name="window">The borrowed chooser window.</param>
    /// <param name="windowId">The owner's X11 window ID.</param>
    private static void SetParent(nint display, nint window, nuint windowId)
    {
        nint foreign = 0;
        int error;
        NativeMethods.PushX11ErrorTrap(display);
        try
        {
            foreign = NativeMethods.CreateForeignX11Window(display, windowId);
            if (foreign != 0)
            {
                NativeMethods.SetTransientFor(window, foreign);
            }
        }
        finally
        {
            ReleaseForeign(foreign);
            error = NativeMethods.PopX11ErrorTrap(display);
        }

        if (foreign != 0 && error == 0)
        {
            return;
        }

        throw new InvalidOperationException("The X11 dialog owner could not be imported or used as a transient parent.");
    }

    /// <summary>Checks the owner's X11 identity before making native calls.</summary>
    /// <param name="widget">The GTK top-level widget.</param>
    /// <param name="windowId">The owner's XID.</param>
    /// <param name="displayName">The owner's canonical display name.</param>
    /// <returns>Whether the identity is valid.</returns>
    private static bool HasValidIdentity(nint widget, ulong windowId, string? displayName) =>
        widget != 0 && windowId is > 0 and <= uint.MaxValue && !string.IsNullOrEmpty(displayName) && !displayName.Contains('\0');

    /// <summary>Releases the wrapper without destroying its foreign window.</summary>
    /// <param name="foreign">The owned wrapper, or zero.</param>
    private static void ReleaseForeign(nint foreign)
    {
        if (foreign == 0)
        {
            return;
        }

        NativeMethods.UnrefParent(foreign);
    }
}
