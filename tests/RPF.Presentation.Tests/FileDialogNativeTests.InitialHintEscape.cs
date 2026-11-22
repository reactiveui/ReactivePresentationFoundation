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
    /// <summary>Checks keyboard cancellation while the initial resolver is blocked.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="cancelWithReturn">Whether Return activates the focused Cancel button.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyInitialHintCancellationKey(string root, bool cancelWithReturn)
    {
        var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
        var model = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        var folderOkCount = 0;
        model.FolderOk += (_, _) => folderOkCount++;
        Func<string, string?> resolver = gate.Resolve;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, resolver, null], null)!;
        var observation = new InitialHintEscapeObservation(gate, cancelWithReturn);
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, observation.Step);
            var returnedWhileBlocked = !gate.Released && !gate.Finished;
            gate.Release();
            var workerFinished = gate.WaitForFinish();
            await Assert.That(accepted).IsFalse();
            await Assert.That(folderOkCount).IsEqualTo(0);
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
    /// <returns>Whether both synthetic key requests were accepted.</returns>
    private static bool SendEscape(nint window) => SendChooserKey(window, 0xff1b);

    /// <summary>Sends Return to the isolated chooser.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <returns>Whether both XTest requests were accepted.</returns>
    private static bool SendReturn(nint window) => SendChooserKey(window, 0xff0d);

    /// <summary>Sends one Return key transition to the isolated chooser.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="pressed">Whether to press or release the key.</param>
    /// <param name="focusChooser">Whether to focus the chooser before sending the event.</param>
    /// <returns>Whether the XTest request was accepted.</returns>
    private static bool SendReturnEdge(nint window, bool pressed, bool focusChooser = true) => SendChooserKey(window, 0xff0d, pressed, focusChooser);

    /// <summary>Enables rapid auto-repeat on the isolated X11 display.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <returns>Whether the X server accepted the repeat rate.</returns>
    private static bool EnableChooserKeyRepeat(nint window)
    {
        const uint coreKeyboard = 0x0100;
        const uint delayMilliseconds = 200;
        const uint intervalMilliseconds = 50;
        var gdkWindow = NativeMethods.EscapeGdkWindow(window);
        var display = NativeMethods.EscapeXDisplay(NativeMethods.EscapeGdkDisplay(gdkWindow));
        _ = NativeMethods.EnableKeyRepeat(display);
        return NativeMethods.SetKeyRepeatRate(display, coreKeyboard, delayMilliseconds, intervalMilliseconds) != 0;
    }

    /// <summary>Moves X11 input focus to or from the isolated chooser.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="focusChooser">Whether to focus the chooser rather than the root window.</param>
    private static void SetChooserKeyboardFocus(nint window, bool focusChooser)
    {
        var gdkWindow = NativeMethods.EscapeGdkWindow(window);
        var display = NativeMethods.EscapeXDisplay(NativeMethods.EscapeGdkDisplay(gdkWindow));
        var target = focusChooser ? NativeMethods.EscapeXid(gdkWindow) : NativeMethods.EscapeRootWindow(display);
        _ = NativeMethods.EscapeSetFocus(display, target, 1, 0);
        _ = NativeMethods.EscapeFlush(display);
    }

    /// <summary>Creates a mapped X11 sibling window to receive focus in an isolated display.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <returns>The display and owned X11 window.</returns>
    private static (nint Display, nuint Window) CreateChooserFocusTarget(nint window)
    {
        const uint size = 20;
        var gdkWindow = NativeMethods.EscapeGdkWindow(window);
        var display = NativeMethods.EscapeXDisplay(NativeMethods.EscapeGdkDisplay(gdkWindow));
        var target = NativeMethods.EscapeCreateWindow(display, NativeMethods.EscapeRootWindow(display), 0, 0, size, size, 0, 0, 0);
        _ = NativeMethods.EscapeMapWindow(display, target);
        _ = NativeMethods.EscapeSync(display, 0);
        return (display, target);
    }

    /// <summary>Targets the isolated chooser and sends a key.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="symbol">The X11 key symbol.</param>
    /// <param name="pressed">A single key transition, or null for a complete press.</param>
    /// <param name="focusChooser">Whether to focus the chooser before sending the event.</param>
    /// <returns>Whether both XTest requests were accepted.</returns>
    private static bool SendChooserKey(nint window, nuint symbol, bool? pressed = null, bool focusChooser = true)
    {
        if (Environment.GetEnvironmentVariable("RPF_NESTED_WESTON_PID") is not null)
        {
            return SendNestedWestonKey(window, symbol, pressed, focusChooser);
        }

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

        if (focusChooser)
        {
            _ = NativeMethods.EscapeSetFocus(display, xid, 1, 0);
        }

        var down = pressed == false ? 1 : NativeMethods.EscapeKeyEvent(display, key, 1, 0);
        var up = pressed == true ? 1 : NativeMethods.EscapeKeyEvent(display, key, 0, 0);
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

        /// <summary>Enables keyboard auto-repeat on an X11 display.</summary>
        /// <param name="display">The X11 display.</param>
        /// <returns>The Xlib status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XAutoRepeatOn")]
        internal static partial int EnableKeyRepeat(nint display);

        /// <summary>Gets the root window of an isolated X11 display.</summary>
        /// <param name="display">The X11 display.</param>
        /// <returns>The X11 root window.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XDefaultRootWindow")]
        internal static partial nuint EscapeRootWindow(nint display);

        /// <summary>Creates a simple X11 window.</summary>
        /// <param name="display">The X11 display.</param>
        /// <param name="parent">The parent window.</param>
        /// <param name="x">The horizontal position.</param>
        /// <param name="y">The vertical position.</param>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        /// <param name="borderWidth">The border width.</param>
        /// <param name="border">The border pixel.</param>
        /// <param name="background">The background pixel.</param>
        /// <returns>The owned window identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XCreateSimpleWindow")]
        internal static partial nuint EscapeCreateWindow(nint display, nuint parent, int x, int y, uint width, uint height, uint borderWidth, nuint border, nuint background);

        /// <summary>Maps an X11 window.</summary>
        /// <param name="display">The X11 display.</param>
        /// <param name="window">The window.</param>
        /// <returns>The Xlib status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XMapWindow")]
        internal static partial int EscapeMapWindow(nint display, nuint window);

        /// <summary>Destroys an owned X11 test window.</summary>
        /// <param name="display">The X11 display.</param>
        /// <param name="window">The window.</param>
        /// <returns>The Xlib status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XDestroyWindow")]
        internal static partial int EscapeDestroyWindow(nint display, nuint window);

        /// <summary>Waits for queued X11 requests.</summary>
        /// <param name="display">The X11 display.</param>
        /// <param name="discard">Whether to discard pending events.</param>
        /// <returns>The Xlib status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XSync")]
        internal static partial int EscapeSync(nint display, int discard);

        /// <summary>Sets the repeat delay and interval for the isolated X11 keyboard.</summary>
        /// <param name="display">The X11 display.</param>
        /// <param name="device">The XKB keyboard identifier.</param>
        /// <param name="delay">The delay in milliseconds.</param>
        /// <param name="interval">The repeat interval in milliseconds.</param>
        /// <returns>Nonzero if accepted.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XkbSetAutoRepeatRate")]
        internal static partial int SetKeyRepeatRate(nint display, uint device, uint delay, uint interval);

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

    /// <summary>Injects a cancellation key into an isolated chooser.</summary>
    /// <param name="gate">The blocked initial-directory resolver.</param>
    /// <param name="cancelWithReturn">Whether to activate the Cancel button with Return.</param>
    private sealed class InitialHintEscapeObservation(InitialHintGate gate, bool cancelWithReturn)
    {
        /// <summary>Gets whether both key events were sent.</summary>
        internal bool Injected { get; private set; }

        /// <summary>Waits for the blocked chooser before sending the key.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="message">Whether the window is a message.</param>
        /// <param name="tick">The dispatcher tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (Injected || message || !gate.Started || gate.Released || tick < BlockedResponsiveTicks)
            {
                return;
            }

            if (cancelWithReturn)
            {
                NativeMethods.EscapeGrabFocus(NativeMethods.ResponseWidget(window, Cancel));
            }

            Injected = cancelWithReturn ? SendReturn(window) : SendEscape(window);
        }
    }
}
