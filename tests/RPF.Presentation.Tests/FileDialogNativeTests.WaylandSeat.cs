// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Sends XTest keys to private nested Weston, which delivers Wayland seat input to GTK.</summary>
    /// <param name="window">The GTK Wayland chooser window.</param>
    /// <param name="symbol">The X11 keysym to send.</param>
    /// <param name="pressed">The requested key edge, or null for both edges.</param>
    /// <param name="focusChooser">Whether to focus the Weston host first.</param>
    /// <returns>Whether the chooser is active and the requested input was sent.</returns>
    private static bool SendNestedWestonKey(nint window, nuint symbol, bool? pressed, bool focusChooser)
    {
        CheckNestedInputEnvironment(window);
        var display = NativeMethods.NestedOpenDisplay(0);
        if (display == 0)
        {
            throw new InvalidOperationException("The private Xvfb display is unavailable.");
        }

        try
        {
            var host = FindNestedWestonHost(display);
            if (focusChooser)
            {
                _ = NativeMethods.EscapeSetFocus(display, host, 1, 0);
                _ = NativeMethods.EscapeSync(display, 0);
            }

            return NativeMethods.NestedWindowIsActive(window) != 0 && SendNestedKey(display, symbol, pressed);
        }
        finally
        {
            _ = NativeMethods.NestedCloseDisplay(display);
        }
    }

    /// <summary>Rejects input unless the private runner and a native GTK Wayland display are present.</summary>
    /// <param name="window">The GTK chooser window.</param>
    private static void CheckNestedInputEnvironment(nint window)
    {
        var runtime = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
        if (runtime is null || !Path.GetFileName(runtime).StartsWith("rpf-weston-", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Nested input requires the private Weston runner.");
        }

        var authority = Path.Combine(runtime, "Xauthority");
        if (!string.Equals(Environment.GetEnvironmentVariable("XAUTHORITY"), authority, StringComparison.Ordinal) || !File.Exists(authority))
        {
            throw new InvalidOperationException("Nested input requires the private Xvfb authorization file.");
        }

        CheckOwnedProcess("RPF_NESTED_XVFB_PID", "Xvfb");
        CheckOwnedProcess("RPF_NESTED_WESTON_PID", "weston");
        var gdk = NativeMethods.EscapeGdkWindow(window);
        var display = gdk == 0 ? 0 : NativeMethods.EscapeGdkDisplay(gdk);
        if (display != 0 && NativeMethods.IsInstance(display, NativeMethods.NestedWaylandDisplayType()) != 0)
        {
            return;
        }

        throw new InvalidOperationException("Nested input requires a native GDK Wayland display.");
    }

    /// <summary>Checks a runner-provided process remains alive with the expected executable name.</summary>
    /// <param name="variable">The environment variable containing the process identifier.</param>
    /// <param name="expected">The expected executable name.</param>
    private static void CheckOwnedProcess(string variable, string expected)
    {
        if (!int.TryParse(Environment.GetEnvironmentVariable(variable), out var id) || id <= 0)
        {
            throw new InvalidOperationException($"{variable} does not identify an owned process.");
        }

        using var process = Process.GetProcessById(id);
        if (!process.HasExited && string.Equals(process.ProcessName, expected, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw new InvalidOperationException($"{variable} is not the expected {expected} process.");
    }

    /// <summary>Finds the single Weston host window on the private X server.</summary>
    /// <param name="display">The borrowed X11 display connection.</param>
    /// <returns>The Weston host window identifier.</returns>
    private static nuint FindNestedWestonHost(nint display)
    {
        var root = NativeMethods.EscapeRootWindow(display);
        if (NativeMethods.NestedQueryTree(display, root, out _, out _, out var children, out var count) == 0)
        {
            throw new InvalidOperationException("Cannot enumerate the private Xvfb root.");
        }

        try
        {
            if (count != 1 || children == 0)
            {
                throw new InvalidOperationException("The private Xvfb root must contain exactly one Weston host.");
            }

            var host = (nuint)Marshal.ReadIntPtr(children);
            if (ReadNestedWindowName(display, host) != "Weston Compositor - screen0")
            {
                throw new InvalidOperationException("The private Xvfb window is not the expected Weston host.");
            }

            return host;
        }
        finally
        {
            if (children != 0)
            {
                _ = NativeMethods.NestedXFree(children);
            }
        }
    }

    /// <summary>Reads the UTF-8 window title exposed by the nested Weston host.</summary>
    /// <param name="display">The borrowed X11 display connection.</param>
    /// <param name="window">The Weston host window identifier.</param>
    /// <returns>The title, or null when the property cannot be read.</returns>
    private static string? ReadNestedWindowName(nint display, nuint window)
    {
        const int maximumPropertyLongs = 128;
        const int byteFormat = 8;
        var property = NativeMethods.NestedInternAtom(display, "_NET_WM_NAME", 1);
        if (property == 0)
        {
            return null;
        }

        var result = NativeMethods.NestedGetProperty(display, window, property, 0, maximumPropertyLongs, 0, 0, out _, out var format, out var count, out var remaining, out var data);
        try
        {
            return result == 0 && format == byteFormat && remaining == 0 && data != 0 ? Marshal.PtrToStringUTF8(data, checked((int)count)) : null;
        }
        finally
        {
            if (data != 0)
            {
                _ = NativeMethods.NestedXFree(data);
            }
        }
    }

    /// <summary>Submits one key or transition through the private X server.</summary>
    /// <param name="display">The borrowed X11 display connection.</param>
    /// <param name="symbol">The X11 keysym to send.</param>
    /// <param name="pressed">The requested key edge, or null for both edges.</param>
    /// <returns>Whether the requested key transitions were sent.</returns>
    private static bool SendNestedKey(nint display, nuint symbol, bool? pressed)
    {
        var key = NativeMethods.EscapeKeycode(display, symbol);
        if (key == 0)
        {
            throw new InvalidOperationException("The nested Weston host has no requested keycode.");
        }

        var down = pressed == false ? 1 : NativeMethods.EscapeKeyEvent(display, key, 1, 0);
        var up = pressed == true ? 1 : NativeMethods.EscapeKeyEvent(display, key, 0, 0);
        _ = NativeMethods.EscapeSync(display, 0);
        return down != 0 && up != 0;
    }

    /// <summary>Declares native calls used by the private Weston input harness.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the GTK Wayland display type.</summary>
        /// <returns>The GObject type identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_wayland_display_get_type")]
        internal static partial nint NestedWaylandDisplayType();

        /// <summary>Checks whether the GTK window is active.</summary>
        /// <param name="window">The GTK window.</param>
        /// <returns>Nonzero when active.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_is_active")]
        internal static partial int NestedWindowIsActive(nint window);

        /// <summary>Opens an X11 display connection.</summary>
        /// <param name="name">The display name, or zero for the environment default.</param>
        /// <returns>The connection, or zero on failure.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XOpenDisplay")]
        internal static partial nint NestedOpenDisplay(nint name);

        /// <summary>Queries the X11 window tree.</summary>
        /// <param name="display">The X11 display connection.</param>
        /// <param name="window">The window identifier.</param>
        /// <param name="root">The returned root window.</param>
        /// <param name="parent">The returned parent window.</param>
        /// <param name="children">The returned allocated child list.</param>
        /// <param name="count">The number of returned children.</param>
        /// <returns>Nonzero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XQueryTree")]
        internal static partial int NestedQueryTree(nint display, nuint window, out nuint root, out nuint parent, out nint children, out uint count);

        /// <summary>Finds an X11 atom.</summary>
        /// <param name="display">The X11 display connection.</param>
        /// <param name="name">The atom name.</param>
        /// <param name="onlyIfExists">Nonzero to avoid creating an atom.</param>
        /// <returns>The atom identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XInternAtom", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nuint NestedInternAtom(nint display, string name, int onlyIfExists);

        /// <summary>Reads an X11 window property.</summary>
        /// <param name="display">The X11 display connection.</param>
        /// <param name="window">The window identifier.</param>
        /// <param name="property">The property atom.</param>
        /// <param name="offset">The offset in 32-bit units.</param>
        /// <param name="length">The maximum length in 32-bit units.</param>
        /// <param name="delete">Whether to delete the property after reading.</param>
        /// <param name="requestedType">The requested property type, or zero for any.</param>
        /// <param name="actualType">The returned property type.</param>
        /// <param name="format">The returned item bit width.</param>
        /// <param name="count">The number of returned items.</param>
        /// <param name="remaining">The number of remaining bytes.</param>
        /// <param name="data">The allocated property contents.</param>
        /// <returns>The X11 status code.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XGetWindowProperty")]
        internal static partial int NestedGetProperty(
            nint display, nuint window, nuint property, nint offset, nint length, int delete, nuint requestedType,
            out nuint actualType, out int format, out nuint count, out nuint remaining, out nint data);

        /// <summary>Releases memory allocated by Xlib.</summary>
        /// <param name="data">The allocated address.</param>
        /// <returns>The Xlib result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XFree")]
        internal static partial int NestedXFree(nint data);

        /// <summary>Closes an X11 display connection.</summary>
        /// <param name="display">The display connection.</param>
        /// <returns>The Xlib result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XCloseDisplay")]
        internal static partial int NestedCloseDisplay(nint display);
    }
}
