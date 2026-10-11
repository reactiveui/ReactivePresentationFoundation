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
    /// <summary>Waits without input while the runner has not published a verified RDP process.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WaylandRdpInputWaitsForVerifiedPidMarker()
    {
        var sync = Directory.CreateTempSubdirectory("rpf-seat-readiness-");
        try
        {
            await Assert.That(SeatRdpInput.IsRdpProcessReady(sync.FullName)).IsFalse();
        }
        finally
        {
            sync.Delete();
        }
    }

    /// <summary>Declares the private-X held-key control.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sets the focused child of a GTK chooser during explicit test setup.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="focus">The child, or zero to clear the current child.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_set_focus")]
        internal static partial void SeatSetFocus(nint window, nint focus);

        /// <summary>Gets the kind of a borrowed GDK event before key-specific handlers consume it.</summary>
        /// <param name="inputEvent">The borrowed event.</param>
        /// <returns>The native GdkEventType value.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_event_type")]
        internal static partial int SeatEventType(nint inputEvent);

        /// <summary>Disables X auto-repeat for the disposable private server.</summary>
        /// <param name="display">The authenticated private X connection.</param>
        /// <returns>The Xlib request status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XAutoRepeatOff")]
        internal static partial int SeatHoldAutoRepeatOff(nint display);
    }

    /// <summary>Sends a harmless key through the private RDP client and witnesses GTK delivery.</summary>
    private sealed partial class SeatRdpInput
    {
        /// <summary>The rooted native observer.</summary>
        private readonly RdpKeyHandler _handler;

        /// <summary>The rooted weak-finalization observer.</summary>
        private readonly RdpWeakHandler _weakHandler;

        /// <summary>The borrowed chooser window.</summary>
        private nint _window;

        /// <summary>The connected key signal, or zero after disposal.</summary>
        private nuint _signal;

        /// <summary>Initializes a new instance of the <see cref="SeatRdpInput"/> class.</summary>
        /// <param name="window">The GTK chooser to observe.</param>
        internal SeatRdpInput(nint window)
        {
            _window = window;
            _handler = ObserveKey;
            _weakHandler = ObserveFinalized;
            NativeMethods.RdpWeakRef(window, Marshal.GetFunctionPointerForDelegate(_weakHandler), 0);
            try
            {
                _signal = (nuint)Call(ConnectMethod, window, "key-press-event", Marshal.GetFunctionPointerForDelegate(_handler), (nint)0, (nint)0, 0)!;
                if (_signal == 0)
                {
                    throw new InvalidOperationException("Could not connect the GTK input observer.");
                }
            }
            catch
            {
                NativeMethods.RdpWeakUnref(window, Marshal.GetFunctionPointerForDelegate(_weakHandler), 0);
                throw;
            }

            GC.KeepAlive(_handler);
        }

        /// <summary>Receives a GTK key event.</summary>
        /// <param name="window">The signal source.</param>
        /// <param name="keyEvent">The borrowed native event.</param>
        /// <param name="data">The callback data.</param>
        /// <returns>Zero to continue dispatch.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int RdpKeyHandler(nint window, nint keyEvent, nint data);

        /// <summary>Receives notification that the borrowed object was finalized.</summary>
        /// <param name="data">The callback data.</param>
        /// <param name="instance">The finalized object identity.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void RdpWeakHandler(nint data, nint instance);

        /// <summary>Gets whether GTK received the requested F8 press.</summary>
        internal bool Observed { get; private set; }

        /// <summary>Gets an observer error for propagation outside the native callback.</summary>
        internal Exception? CallbackFailure { get; private set; }

        /// <summary>Checks the published RDP process, or waits while verification is pending.</summary>
        /// <param name="sync">The private synchronization directory.</param>
        /// <returns>False only while the verified process marker is absent.</returns>
        internal static bool IsRdpProcessReady(string sync)
        {
            var path = Path.Combine(sync, "rdp-pid");
            string marker;
            try
            {
                marker = File.ReadAllText(path);
            }
            catch (FileNotFoundException)
            {
                return false;
            }

            if (!int.TryParse(marker.Trim(), out var id) || id <= 0)
            {
                throw new InvalidOperationException("The private RDP client PID is invalid.");
            }

            try
            {
                using var process = Process.GetProcessById(id);
                if (!process.HasExited && string.Equals(process.ProcessName, "xfreerdp", StringComparison.Ordinal))
                {
                    return true;
                }
            }
            catch (ArgumentException) when (!File.Exists(path))
            {
                // The runner withdrew the old marker after our read and before
                // process lookup. Wait for the verified replacement publication.
                return false;
            }

            throw new InvalidOperationException("The private RDP client is not a live xfreerdp process.");
        }

        /// <summary>Focuses the validated private RDP client and submits F8 press and release.</summary>
        /// <returns>Whether both key transitions were submitted.</returns>
        internal bool TrySend()
            => TrySendTransition(null);

        /// <summary>Submits a single F8 press, leaving release to the isolated runner.</summary>
        /// <returns>Whether the press was submitted.</returns>
        internal bool TryHold() => TrySendTransition(true);

        /// <summary>Disconnects the observer while its borrowed chooser remains alive.</summary>
        internal void StopObserving()
        {
            try
            {
                if (_window != 0 && _signal != 0)
                {
                    _ = Call("Disconnect", _window, _signal);
                    NativeMethods.RdpWeakUnref(_window, Marshal.GetFunctionPointerForDelegate(_weakHandler), 0);
                    _signal = 0;
                    _window = 0;
                }
            }
            finally
            {
                GC.KeepAlive(_handler);
                GC.KeepAlive(_weakHandler);
            }
        }

        /// <summary>Checks isolation and waits for the runner's verified live RDP process.</summary>
        /// <returns>Whether the verified process marker is present and valid.</returns>
        private static bool IsEnvironmentReady()
        {
            var sync = Environment.GetEnvironmentVariable("RPF_SEAT_TEST_SYNC_DIR");
            var runtime = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
            if (!IsPrivateDirectory(sync, "rpf-seat-test-", requireTempParent: true) ||
                !IsPrivateDirectory(runtime, "rpf-seat-runtime.", requireTempParent: false))
            {
                throw new InvalidOperationException("RDP input requires the isolated seat runner directories.");
            }

            var authority = Path.Combine(runtime!, "Xauthority");
            if (!string.Equals(Environment.GetEnvironmentVariable("XAUTHORITY"), authority, StringComparison.Ordinal) || !File.Exists(authority))
            {
                throw new InvalidOperationException("RDP input requires the private Xvfb authorization file.");
            }

            return IsRdpProcessReady(sync!);
        }

        /// <summary>Checks an expected private runner directory.</summary>
        /// <param name="path">The directory path.</param>
        /// <param name="prefix">The expected name prefix.</param>
        /// <param name="requireTempParent">Whether the parent must be the temporary directory.</param>
        /// <returns>Whether the path is valid.</returns>
        private static bool IsPrivateDirectory(string? path, string prefix, bool requireTempParent)
        {
            if (path is null || !Path.IsPathFullyQualified(path))
            {
                return false;
            }

            var directory = Path.TrimEndingDirectorySeparator(path);
            return Path.GetFileName(directory).StartsWith(prefix, StringComparison.Ordinal) &&
                (!requireTempParent || string.Equals(Path.GetDirectoryName(directory), Path.TrimEndingDirectorySeparator(Path.GetTempPath()), StringComparison.Ordinal));
        }

        /// <summary>Finds the sole private loopback RDP client window.</summary>
        /// <param name="display">The borrowed X11 connection.</param>
        /// <returns>The verified client window.</returns>
        private static nuint FindHost(nint display)
        {
            if (NativeMethods.NestedQueryTree(display, NativeMethods.EscapeRootWindow(display), out _, out _, out var children, out var count) == 0)
            {
                throw new InvalidOperationException("Cannot enumerate the private Xvfb root.");
            }

            try
            {
                if (count != 1 || children == 0)
                {
                    throw new InvalidOperationException("The private Xvfb root must contain exactly one RDP client.");
                }

                var host = (nuint)Marshal.ReadIntPtr(children);
                if (ReadNestedWindowName(display, host)?.StartsWith("FreeRDP: 127.0.0.1:", StringComparison.Ordinal) != true)
                {
                    throw new InvalidOperationException("The private Xvfb window is not the loopback RDP client.");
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

        /// <summary>Submits the requested F8 transition to the validated private client.</summary>
        /// <param name="pressed">The edge, or null for a press and release.</param>
        /// <returns>Whether the transitions were submitted.</returns>
        private bool TrySendTransition(bool? pressed)
        {
            ObjectDisposedException.ThrowIf(_signal == 0, this);
            if (!IsEnvironmentReady())
            {
                return false;
            }

            var display = NativeMethods.NestedOpenDisplay(0);
            if (display == 0)
            {
                return false;
            }

            try
            {
                var host = FindHost(display);
                _ = NativeMethods.EscapeSetFocus(display, host, 1, 0);
                if (pressed == true)
                {
                    // This X server is private and disposed by the runner. Disable its
                    // auto-repeat so repeated GTK presses follow one RDP down edge.
                    _ = NativeMethods.SeatHoldAutoRepeatOff(display);
                }

                _ = NativeMethods.EscapeSync(display, 0);
                return SendNestedKey(display, HeldReturn ? SeatRemovalKey : 0xffc5, pressed);
            }
            finally
            {
                _ = NativeMethods.NestedCloseDisplay(display);
            }
        }

        /// <summary>Forgets the borrowed object before its storage is reclaimed.</summary>
        /// <param name="data">The callback data.</param>
        /// <param name="instance">The finalized identity.</param>
        private void ObserveFinalized(nint data, nint instance)
        {
            _window = 0;
            _signal = 0;
        }

        /// <summary>Records F8 delivery without allowing exceptions across the native boundary.</summary>
        /// <param name="window">The signal source.</param>
        /// <param name="keyEvent">The borrowed native event.</param>
        /// <param name="data">The callback data.</param>
        /// <returns>Zero to continue dispatch.</returns>
        private int ObserveKey(nint window, nint keyEvent, nint data)
        {
            try
            {
                Observed |= NativeMethods.HeldKeyValue(keyEvent, out var key) != 0 && key == 0xffc5;
            }
            catch (Exception exception)
            {
                CallbackFailure ??= exception;
            }

            return 0;
        }
    }
}
