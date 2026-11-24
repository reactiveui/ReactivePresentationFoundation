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
    /// <summary>Sends a harmless key through the private RDP client and witnesses GTK delivery.</summary>
    private sealed class SeatRdpInput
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

        /// <summary>Focuses the validated private RDP client and submits F8 press and release.</summary>
        /// <returns>Whether both key transitions were submitted.</returns>
        internal bool TrySend()
        {
            ObjectDisposedException.ThrowIf(_signal == 0, this);
            ValidateEnvironment();
            var display = NativeMethods.NestedOpenDisplay(0);
            if (display == 0)
            {
                return false;
            }

            try
            {
                var host = FindHost(display);
                _ = NativeMethods.EscapeSetFocus(display, host, 1, 0);
                _ = NativeMethods.EscapeSync(display, 0);
                return SendNestedKey(display, 0xffc5, null);
            }
            finally
            {
                _ = NativeMethods.NestedCloseDisplay(display);
            }
        }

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

        /// <summary>Checks the private runner's directories and live RDP client.</summary>
        private static void ValidateEnvironment()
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

            ValidateRdpProcess(sync!);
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

        /// <summary>Checks the runner's second RDP process.</summary>
        /// <param name="sync">The private synchronization directory.</param>
        private static void ValidateRdpProcess(string sync)
        {
            if (!int.TryParse(File.ReadAllText(Path.Combine(sync, "rdp-pid")).Trim(), out var id) || id <= 0)
            {
                throw new InvalidOperationException("The private RDP client PID is invalid.");
            }

            using var process = Process.GetProcessById(id);
            if (!process.HasExited && string.Equals(process.ProcessName, "xfreerdp", StringComparison.Ordinal))
            {
                return;
            }

            throw new InvalidOperationException("The private RDP client is not a live xfreerdp process.");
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
