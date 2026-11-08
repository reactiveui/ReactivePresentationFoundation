// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that Escape cancels the visible chooser while its initial resolver is blocked.</summary>
    /// <param name="root">The initial directory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyInitialHintEscape(string root)
    {
        var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
        var model = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        Func<string, string?> resolver = gate.Resolve;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, resolver, null], null)!;
        var observation = new InitialHintEscapeObservation(gate);
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, observation.Step);
            var returnedWhileBlocked = !gate.Released && !gate.Finished;
            gate.Release();
            var workerFinished = gate.WaitForFinish();
            await Assert.That(accepted).IsFalse();
            await Assert.That(observation.Injected).IsTrue();
            await Assert.That(returnedWhileBlocked).IsTrue();
            await Assert.That(workerFinished).IsTrue();
            await Assert.That(gate.TimedOut).IsFalse();
        }
        finally
        {
            backend.Dispose();
            gate.Release();
            _ = gate.WaitForFinish();
        }
    }

    /// <summary>Sends Escape to the isolated chooser.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <returns>Whether both XTest requests were accepted.</returns>
    private static bool SendEscape(nint window) => SendChooserKey(window, 0xff1b);

    /// <summary>Sends Return to the isolated chooser.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <returns>Whether both XTest requests were accepted.</returns>
    private static bool SendReturn(nint window) => SendChooserKey(window, 0xff0d);

    /// <summary>Targets the isolated chooser and sends a key.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="symbol">The X11 key symbol.</param>
    /// <returns>Whether both XTest requests were accepted.</returns>
    private static bool SendChooserKey(nint window, nuint symbol)
    {
        var gdkWindow = NativeMethods.EscapeGdkWindow(window);
        if (gdkWindow == 0)
        {
            throw new InvalidOperationException("The isolated GTK chooser does not have a GDK window.");
        }

        var display = NativeMethods.EscapeXDisplay(NativeMethods.EscapeGdkDisplay(gdkWindow));
        if (display == 0)
        {
            throw new InvalidOperationException("The isolated GTK chooser does not have an X11 display.");
        }

        var xid = NativeMethods.EscapeXid(gdkWindow);
        var key = NativeMethods.EscapeKeycode(display, symbol);
        if (xid == 0 || key == 0)
        {
            throw new InvalidOperationException("The isolated GTK chooser does not have an X11 keyboard target.");
        }

        _ = NativeMethods.EscapeSetFocus(display, xid, 1, 0);
        var down = NativeMethods.EscapeKeyEvent(display, key, 1, 0);
        var up = NativeMethods.EscapeKeyEvent(display, key, 0, 0);
        _ = NativeMethods.EscapeFlush(display);
        return down != 0 && up != 0;
    }

    /// <summary>Declares the X11 test-only keyboard operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the chooser's borrowed GDK window.</summary>
        /// <param name="widget">The GTK widget.</param>
        /// <returns>The GDK window.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_window")]
        internal static partial nint EscapeGdkWindow(nint widget);

        /// <summary>Moves focus to a widget for a keyboard interaction test.</summary>
        /// <param name="widget">The target widget.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_grab_focus")]
        internal static partial void EscapeGrabFocus(nint widget);

        /// <summary>Gets the GDK window's borrowed display.</summary>
        /// <param name="window">The GDK window.</param>
        /// <returns>The GDK display.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_window_get_display")]
        internal static partial nint EscapeGdkDisplay(nint window);

        /// <summary>Gets the X11 connection.</summary>
        /// <param name="display">The GDK display.</param>
        /// <returns>The X11 connection.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_x11_display_get_xdisplay")]
        internal static partial nint EscapeXDisplay(nint display);

        /// <summary>Gets the X11 window identifier.</summary>
        /// <param name="window">The GDK window.</param>
        /// <returns>The X11 identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_x11_window_get_xid")]
        internal static partial nuint EscapeXid(nint window);

        /// <summary>Gets the X11 keycode for a key symbol.</summary>
        /// <param name="display">The X11 connection.</param>
        /// <param name="keysym">The X11 key symbol.</param>
        /// <returns>The keycode.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XKeysymToKeycode")]
        internal static partial byte EscapeKeycode(nint display, nuint keysym);

        /// <summary>Focuses the isolated X11 chooser.</summary>
        /// <param name="display">The X11 connection.</param>
        /// <param name="window">The chooser's X11 identifier.</param>
        /// <param name="revert">The focus reversion policy.</param>
        /// <param name="time">The X11 timestamp.</param>
        /// <returns>The Xlib status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XSetInputFocus")]
        internal static partial int EscapeSetFocus(nint display, nuint window, int revert, nuint time);

        /// <summary>Sends an XTest keyboard event.</summary>
        /// <param name="display">The X11 connection.</param>
        /// <param name="key">The X11 keycode.</param>
        /// <param name="pressed">Whether the key is pressed.</param>
        /// <param name="delay">The XTest delay.</param>
        /// <returns>Nonzero if the request was accepted.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libXtst.so.6", EntryPoint = "XTestFakeKeyEvent")]
        internal static partial int EscapeKeyEvent(nint display, uint key, int pressed, nuint delay);

        /// <summary>Flushes pending X11 requests.</summary>
        /// <param name="display">The X11 connection.</param>
        /// <returns>The Xlib status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XFlush")]
        internal static partial int EscapeFlush(nint display);
    }

    /// <summary>Injects one Escape key into an isolated X11 chooser.</summary>
    /// <param name="gate">The blocked initial-directory resolver.</param>
    private sealed class InitialHintEscapeObservation(InitialHintGate gate)
    {
        /// <summary>Gets whether both key events were sent.</summary>
        internal bool Injected { get; private set; }

        /// <summary>Waits for the blocked chooser before sending Escape.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="message">Whether the window is a message.</param>
        /// <param name="tick">The dispatcher tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (Injected || message || !gate.Started || gate.Released || tick < BlockedResponsiveTicks)
            {
                return;
            }

            Injected = SendEscape(window);
        }
    }
}
