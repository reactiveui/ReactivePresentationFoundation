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

    /// <summary>The GDK type assigned to a removed slave device.</summary>
    private const int StartupFloatingDevice = 2;

    /// <summary>The GDK input source for a keyboard.</summary>
    private const int StartupKeyboardSource = 4;

    /// <summary>The GDK keyboard seat capability.</summary>
    private const int StartupKeyboardCapability = 8;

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

    /// <summary>Identifies a physical source without requiring an associated master after removal.</summary>
    /// <param name="inputEvent">The borrowed event.</param>
    /// <param name="seat">The event seat.</param>
    /// <returns>The source keyboard, or zero for an untrustworthy source.</returns>
    private static nint GetStartupWaylandKeyboard(nint inputEvent, nint seat)
    {
        try
        {
            var source = NativeMethods.GetStartupEventSourceDevice(inputEvent);
            return source != 0 && GtkStartupSeatKeys.IsKeyboardSource(NativeMethods.GetStartupDeviceType(source), NativeMethods.GetStartupDeviceSource(source), entering: false) &&
                NativeMethods.GetStartupDeviceSeat(source) == seat ? source : 0;
        }
        catch (DllNotFoundException)
        {
            return 0;
        }
        catch (EntryPointNotFoundException)
        {
            return 0;
        }
    }

    /// <summary>Consumes only repeats from this seat's guarded gesture.</summary>
    /// <param name="dialog">The native chooser.</param>
    /// <param name="seat">The event seat.</param>
    /// <param name="source">The source keyboard.</param>
    /// <param name="bit">The key bit.</param>
    /// <returns>Nonzero when consumed.</returns>
    private int HandleStartupWaylandPress(nint dialog, nint seat, nint source, int bit)
    {
        if (_startupSeatKeys.IsHeld(seat, source, bit))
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

        _startupSeatKeys.Press(seat, source, bit);
        return 1;
    }

    /// <summary>Retires a native release immediately; Wayland repeats are press-only.</summary>
    /// <param name="seat">The event seat.</param>
    /// <param name="source">The source keyboard.</param>
    /// <param name="bit">The key bit.</param>
    /// <returns>Nonzero when a held release was consumed.</returns>
    private int ReleaseStartupWaylandKey(nint seat, nint source, int bit)
    {
        var consumed = _startupSeatKeys.Release(seat, source, bit);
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
            source == 0 || source == device || NativeMethods.GetStartupDeviceType(source) is not (StartupSlaveDevice or StartupFloatingDevice) ||
            NativeMethods.GetStartupDeviceSource(source) != StartupKeyboardSource ||
            NativeMethods.GetStartupDeviceSeat(source) != seat)
        {
            return;
        }

        _startupSeatKeys.Leave(seat, source);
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

/// <summary>Observes Wayland keyboard replacement during startup.</summary>
internal sealed partial class GtkFileDialog
{
    /// <summary>A lifecycle callback failure rethrown by the managed pump.</summary>
    private System.Runtime.ExceptionServices.ExceptionDispatchInfo? _startupKeyboardError;

    /// <summary>Owned manager emitting keyboard lifecycle notifications.</summary>
    private nint _startupDeviceManager;

    /// <summary>The removal signal subscription.</summary>
    private nuint _startupDeviceRemovedSignal;

    /// <summary>The rooted removal callback.</summary>
    private StartupDeviceRemovedHandler? _startupDeviceRemovedHandler;

    /// <summary>Handles a removed GDK device.</summary>
    /// <param name="manager">The device manager.</param>
    /// <param name="device">The removed device.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void StartupDeviceRemovedHandler(nint manager, nint device, nint data);

    /// <summary>Connects keyboard lifecycle observation before native presentation.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <returns>Whether observation is available or unnecessary.</returns>
    private bool ConnectStartupDeviceRemoval(nint dialog)
    {
        try
        {
            return ConnectStartupDeviceRemovalCore(dialog);
        }
        catch (DllNotFoundException)
        {
            return true;
        }
        catch (EntryPointNotFoundException)
        {
            return true;
        }
    }

    /// <summary>Connects lifecycle observation when GDK exports Wayland support.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <returns>Whether observation is available or unnecessary.</returns>
    private bool ConnectStartupDeviceRemovalCore(nint dialog)
    {
        var window = NativeMethods.GetWaylandParentWindow(dialog);
        var display = window == 0 ? NativeMethods.GetStartupWidgetDisplay(dialog) : NativeMethods.GetParentDisplay(window);
        if (display == 0 || NativeMethods.IsInstanceOf(display, NativeMethods.GetStartupWaylandDisplayType()) == 0)
        {
            return true;
        }

        var manager = NativeMethods.GetStartupDeviceManager(display);
        if (manager == 0)
        {
            throw new InvalidOperationException("The Wayland device manager is unavailable during file dialog startup.");
        }

        _startupDeviceManager = NativeMethods.RefStartupSeat(manager);
        try
        {
            _startupDeviceRemovedHandler ??= OnStartupDeviceRemoved;
            _startupDeviceRemovedSignal = NativeMethods.Connect(manager, "device-removed", Marshal.GetFunctionPointerForDelegate(_startupDeviceRemovedHandler), 0, 0, 0);
            if (_startupDeviceRemovedSignal != 0)
            {
                return true;
            }
        }
        catch
        {
            DisconnectStartupDeviceRemoval();
            throw;
        }

        DisconnectStartupDeviceRemoval();
        throw new InvalidOperationException("Could not observe Wayland device removal during file dialog startup.");
    }

    /// <summary>Retains removed keyboard identities even before queued presses arrive.</summary>
    /// <param name="manager">The emitting manager.</param>
    /// <param name="device">The removed device.</param>
    /// <param name="data">The callback data.</param>
    private void OnStartupDeviceRemoved(nint manager, nint device, nint data)
    {
        _ = data;
        try
        {
            if (manager != _startupDeviceManager || device == 0 ||
                !GtkStartupSeatKeys.IsKeyboardSource(NativeMethods.GetStartupDeviceType(device), NativeMethods.GetStartupDeviceSource(device), entering: false))
            {
                return;
            }

            var seat = NativeMethods.GetStartupDeviceSeat(device);
            if (seat != 0)
            {
                _startupSeatKeys.DeviceRemoved(seat, device);
            }
        }
        catch (Exception exception)
        {
            CaptureStartupKeyboardFailure(exception);
        }
    }

    /// <summary>Captures a callback failure and wakes preparation without crossing the native boundary.</summary>
    /// <param name="exception">The first callback failure.</param>
    private void CaptureStartupKeyboardFailure(Exception exception)
    {
        _startupKeyboardError ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        try
        {
            _ownerLifetime.Cancel();
        }
        catch (Exception cancellationFailure)
        {
            // Keep both failures when cancellation callbacks also fail.
            _startupKeyboardError = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(new AggregateException(_startupKeyboardError.SourceException, cancellationFailure));
        }
    }

    /// <summary>Disconnects lifecycle observation and releases its manager.</summary>
    private void DisconnectStartupDeviceRemoval()
    {
        var manager = _startupDeviceManager;
        var signal = _startupDeviceRemovedSignal;
        _startupDeviceManager = 0;
        _startupDeviceRemovedSignal = 0;
        if (manager == 0)
        {
            return;
        }

        try
        {
            if (signal != 0)
            {
                NativeMethods.Disconnect(manager, signal);
            }
        }
        finally
        {
            NativeMethods.UnrefParent(manager);
            GC.KeepAlive(_startupDeviceRemovedHandler);
        }
    }

    /// <summary>Restores only a genuine focus entry naming a currently attached keyboard.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="focusEvent">The borrowed event.</param>
    private void RestoreStartupWaylandFocus(nint dialog, nint focusEvent)
    {
        if (_dialog != dialog || !TryGetStartupWaylandSeat(dialog, focusEvent, out var seat))
        {
            return;
        }

        var source = GetStartupWaylandKeyboard(focusEvent, seat);
        var master = NativeMethods.GetStartupSeatKeyboard(seat);
        if (source == 0 || !GtkStartupSeatKeys.IsKeyboardSource(NativeMethods.GetStartupDeviceType(source), NativeMethods.GetStartupDeviceSource(source), entering: true) ||
            master == 0 || NativeMethods.GetStartupEventDevice(focusEvent) != master ||
            NativeMethods.GetStartupAssociatedDevice(source) != master)
        {
            return;
        }

        // GDK can batch multiple capability changes before delivering widget events.
        // An older queued enter must not reopen the gate for a removed keyboard.
        var devices = NativeMethods.GetStartupSeatSlaves(seat, StartupKeyboardCapability);
        try
        {
            for (var node = devices; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                if (Marshal.ReadIntPtr(node) == source)
                {
                    _startupSeatKeys.Enter(seat, source);
                    return;
                }
            }
        }
        finally
        {
            NativeMethods.FreeStartupChildren(devices);
        }
    }

    /// <summary>Handles native key identity while leaving fallback events to the existing guard.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="keyEvent">The borrowed key event.</param>
    /// <param name="bit">The guarded key bit.</param>
    /// <param name="released">Whether this event releases the key.</param>
    /// <returns>The native handling result, or null for fallback handling.</returns>
    private int? TryHandleStartupWaylandKey(nint dialog, nint keyEvent, int bit, bool released)
    {
        if (bit == 0 || !TryGetStartupWaylandSeat(dialog, keyEvent, out var seat))
        {
            return null;
        }

        var source = GetStartupWaylandKeyboard(keyEvent, seat);
        ObserveStartupDetachedKeyboard(seat, source);
        if (!released && (_startupSeatKeys.IsAwaitingEntry(seat) || (source != 0 && _startupSeatKeys.IsRemoved(seat, source))))
        {
            return 1;
        }

        if (source != 0)
        {
            return released ? ReleaseStartupWaylandKey(seat, source, bit) : HandleStartupWaylandPress(dialog, seat, source, bit);
        }

        return _startupSeatKeys.IsHeld(seat, bit) ? 1 : null;
    }

    /// <summary>Observes detached keyboards whose removal preceded signal connection.</summary>
    /// <param name="seat">The event seat.</param>
    /// <param name="source">The event source keyboard.</param>
    private void ObserveStartupDetachedKeyboard(nint seat, nint source)
    {
        if (source == 0 || _startupSeatKeys.IsRemoved(seat, source) || NativeMethods.GetStartupAssociatedDevice(source) != 0)
        {
            return;
        }

        _startupSeatKeys.DeviceRemoved(seat, source);
    }
}
