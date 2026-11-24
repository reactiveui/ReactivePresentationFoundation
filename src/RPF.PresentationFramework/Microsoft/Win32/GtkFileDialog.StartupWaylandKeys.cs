// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Scopes native Wayland startup gestures to their actual GDK seat.</summary>
internal sealed partial class GtkFileDialog
{
    /// <summary>The GDK device type for a physical slave device.</summary>
    private const int StartupSlaveDevice = 1;

    /// <summary>Native seat gestures, isolated from synthetic and unidentifiable events.</summary>
    private readonly GtkStartupSeatKeys _startupSeatKeys = new(
        static seat => _ = NativeMethods.RefStartupSeat(seat),
        NativeMethods.UnrefParent);

    /// <summary>Gets whether any native or fallback gesture still needs the guard.</summary>
    private bool HasStartupHeldKeys => _startupHeldKeys != 0 || _startupSeatKeys.Any;

    /// <summary>Gets an unmarked Wayland event's seat without substituting the default seat.</summary>
    /// <param name="dialog">The native chooser.</param>
    /// <param name="inputEvent">The borrowed event.</param>
    /// <param name="seat">The borrowed seat, when identified.</param>
    /// <returns>Whether this event belongs to native Wayland seat state.</returns>
    private static unsafe bool TryGetStartupWaylandSeat(nint dialog, nint inputEvent, out nint seat)
    {
        seat = 0;
        if (inputEvent == 0 || ((StartupEventAny*)inputEvent)->IsSynthetic)
        {
            return false;
        }

        // GdkEventAny starts with an enum, an aligned window pointer and send_event.
        // Events marked as sent stay in the conservative fallback even if they name a seat.
        try
        {
            var window = NativeMethods.GetWaylandParentWindow(dialog);
            if (window == 0 || NativeMethods.IsInstanceOf(window, NativeMethods.GetWaylandWindowType()) == 0)
            {
                return false;
            }

            seat = NativeMethods.GetStartupEventSeat(inputEvent);
            return seat != 0;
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

    /// <summary>Consumes only repeats from this seat's guarded gesture.</summary>
    /// <param name="dialog">The native chooser.</param>
    /// <param name="seat">The event seat.</param>
    /// <param name="bit">The key bit.</param>
    /// <returns>Nonzero when consumed.</returns>
    private int HandleStartupWaylandPress(nint dialog, nint seat, int bit)
    {
        if (_startupSeatKeys.IsHeld(seat, bit))
        {
            return 1;
        }

        if (!_startupPresentationActive)
        {
            ClearStartupKeyGuardIfEmpty();
            return 0;
        }

        var cancel = NativeMethods.GetResponseWidget(dialog, Cancel);
        if (cancel != 0 && NativeMethods.GetStartupFocus(dialog) == cancel)
        {
            return 0;
        }

        _startupSeatKeys.Press(seat, bit);
        return 1;
    }

    /// <summary>Retires a native release immediately; Wayland repeats are press-only.</summary>
    /// <param name="seat">The event seat.</param>
    /// <param name="bit">The key bit.</param>
    /// <returns>Nonzero when a held release was consumed.</returns>
    private int ReleaseStartupWaylandKey(nint seat, int bit)
    {
        var consumed = _startupSeatKeys.Release(seat, bit);
        if (!_startupPresentationActive)
        {
            ClearStartupKeyGuardIfEmpty();
        }

        return consumed ? 1 : 0;
    }

    /// <summary>Resets one seat only for its real Wayland keyboard leave.</summary>
    /// <param name="dialog">The native chooser.</param>
    /// <param name="focusEvent">The borrowed focus event.</param>
    private void RetireStartupWaylandFocus(nint dialog, nint focusEvent)
    {
        if (!TryGetStartupWaylandSeat(dialog, focusEvent, out var seat))
        {
            return;
        }

        var device = NativeMethods.GetStartupEventDevice(focusEvent);
        var source = NativeMethods.GetStartupEventSourceDevice(focusEvent);

        // GTK grab changes emulate focus with the master as both device and source.
        // A compositor keyboard leave names the master keyboard and its slave source.
        if (device == 0 || device != NativeMethods.GetStartupSeatKeyboard(seat) ||
            source == 0 || source == device || NativeMethods.GetStartupDeviceType(source) != StartupSlaveDevice ||
            NativeMethods.GetStartupDeviceSeat(source) != seat)
        {
            return;
        }

        _startupSeatKeys.Leave(seat);
    }

    /// <summary>Releases all seat references when closing the temporary guard.</summary>
    private void ClearStartupWaylandKeys() => _startupSeatKeys.Clear();

    /// <summary>The blittable prefix shared by GTK 3 event structures.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct StartupEventAny
    {
        /// <summary>The GdkEventType value.</summary>
        private readonly int _type;

        /// <summary>The borrowed GDK window.</summary>
        private readonly nint _window;

        /// <summary>Whether the event was sent explicitly.</summary>
        private readonly sbyte _sendEvent;

        /// <summary>Initializes a new instance of the <see cref="StartupEventAny"/> struct.</summary>
        public StartupEventAny()
        {
            _type = 0;
            _window = 0;
            _sendEvent = 0;
        }

        /// <summary>Gets whether the event was sent explicitly.</summary>
        public bool IsSynthetic => _sendEvent != 0;

        /// <inheritdoc/>
        public bool Equals(StartupEventAny other) => _type == other._type && _window == other._window && _sendEvent == other._sendEvent;

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(_type, _window, _sendEvent);
    }
}
