// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Native event identity queries used by the Wayland focus witness.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads an input event's seat.</summary>
        /// <param name="inputEvent">The borrowed event.</param>
        /// <returns>The borrowed seat.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_seat")]
        internal static partial nint HeldEventSeat(nint inputEvent);

        /// <summary>Reads an input event's master device.</summary>
        /// <param name="inputEvent">The borrowed event.</param>
        /// <returns>The borrowed device.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_device")]
        internal static partial nint HeldEventDevice(nint inputEvent);

        /// <summary>Reads an input event's source device.</summary>
        /// <param name="inputEvent">The borrowed event.</param>
        /// <returns>The borrowed source device.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_source_device")]
        internal static partial nint HeldEventSourceDevice(nint inputEvent);
    }

    /// <summary>Observes a genuine Wayland seat focus loss following an actual Return press.</summary>
    private sealed class WaylandHeldFocusWitness
    {
        /// <summary>The observed chooser.</summary>
        private readonly nint _window;

        /// <summary>The rooted key observer.</summary>
        private readonly FocusWitnessHandler _key;

        /// <summary>The rooted focus observer.</summary>
        private readonly FocusWitnessHandler _focus;

        /// <summary>The connected key observer.</summary>
        private readonly nuint _keySignal;

        /// <summary>The connected focus observer.</summary>
        private readonly nuint _focusSignal;

        /// <summary>The seat delivering the original Return.</summary>
        private nint _seat;

        /// <summary>Initializes a new instance of the <see cref="WaylandHeldFocusWitness"/> class.</summary>
        /// <param name="window">The native chooser.</param>
        internal WaylandHeldFocusWitness(nint window)
        {
            _window = window;
            _key = ObserveKey;
            _focus = ObserveFocus;
            _keySignal = (nuint)Call(ConnectMethod, window, "key-press-event", Marshal.GetFunctionPointerForDelegate(_key), (nint)0, (nint)0, 0)!;
            _focusSignal = (nuint)Call(ConnectMethod, window, "focus-out-event", Marshal.GetFunctionPointerForDelegate(_focus), (nint)0, (nint)0, 0)!;
        }

        /// <summary>Receives a GTK input signal.</summary>
        /// <param name="window">The signal source.</param>
        /// <param name="inputEvent">The borrowed event.</param>
        /// <param name="data">The callback data.</param>
        /// <returns>Zero to continue dispatch.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FocusWitnessHandler(nint window, nint inputEvent, nint data);

        /// <summary>Gets whether the original seat genuinely lost native focus.</summary>
        internal bool NativeSeatFocusLost { get; private set; }

        /// <summary>Disconnects observers while the borrowed chooser remains alive.</summary>
        internal void Detach()
        {
            _ = Call("Disconnect", _window, _keySignal);
            _ = Call("Disconnect", _window, _focusSignal);
            GC.KeepAlive(_key);
            GC.KeepAlive(_focus);
        }

        /// <summary>Records the seat sending Return.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="inputEvent">The borrowed event.</param>
        /// <param name="data">The callback data.</param>
        /// <returns>Zero to continue dispatch.</returns>
        private int ObserveKey(nint window, nint inputEvent, nint data)
        {
            if (_seat == 0 && NativeMethods.HeldKeyValue(inputEvent, out var key) != 0 && key == 0xff0d)
            {
                _seat = NativeMethods.HeldEventSeat(inputEvent);
            }

            return 0;
        }

        /// <summary>Distinguishes native seat leave from GTK's emulated grab focus change.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="inputEvent">The borrowed event.</param>
        /// <param name="data">The callback data.</param>
        /// <returns>Zero to continue dispatch.</returns>
        private int ObserveFocus(nint window, nint inputEvent, nint data)
        {
            var device = NativeMethods.HeldEventDevice(inputEvent);
            var source = NativeMethods.HeldEventSourceDevice(inputEvent);
            NativeSeatFocusLost |= _seat != 0 && NativeMethods.HeldEventSeat(inputEvent) == _seat && device != 0 && source != 0 && source != device;
            return 0;
        }
    }
}
