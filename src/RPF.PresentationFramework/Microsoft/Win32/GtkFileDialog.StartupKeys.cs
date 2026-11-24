// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Retains the startup keyboard guard until consumed keys are released.</summary>
internal sealed partial class GtkFileDialog
{
    /// <summary>The bit for the main Return key.</summary>
    private const int HeldReturn = 1;

    /// <summary>The bit for keypad Enter.</summary>
    private const int HeldKeypadEnter = 2;

    /// <summary>The size of an X11 key-state bitmap.</summary>
    private const int XKeymapBytes = 32;

    /// <summary>The number of bits in each X11 key-state byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>Keys whose presses were consumed during startup.</summary>
    private int _startupHeldKeys;

    /// <summary>Releases awaiting the next press so X11 repeat pairs can be distinguished.</summary>
    private int _startupPendingKeyReleases;

    /// <summary>Held keys whose release may have occurred while focus was elsewhere.</summary>
    private int _startupUncertainKeys;

    /// <summary>The timestamp of the pending Return release.</summary>
    private uint _startupReturnReleaseTime;

    /// <summary>The timestamp of the pending keypad Enter release.</summary>
    private uint _startupKeypadReleaseTime;

    /// <summary>The hardware code of a consumed Return press, if available.</summary>
    private ushort _startupReturnKeyCode;

    /// <summary>The hardware code of a consumed keypad Enter press, if available.</summary>
    private ushort _startupKeypadKeyCode;

    /// <summary>The pending focus reconciliation source.</summary>
    private uint _startupReconcileSource;

    /// <summary>The rooted reconciliation callback.</summary>
    private StartupIdleHandler? _startupReconcileHandler;

    /// <summary>Runs a GLib idle callback.</summary>
    /// <param name="data">The callback data.</param>
    /// <returns>Nonzero to keep the source.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int StartupIdleHandler(nint data);

    /// <summary>Maps the supported key symbols to held-key bits.</summary>
    /// <param name="key">The GDK key symbol.</param>
    /// <returns>The held-key bit, or zero.</returns>
    private static int StartupKeyBit(uint key) => key switch
    {
        ReturnKey => HeldReturn,
        KeypadEnterKey => HeldKeypadEnter,
        _ => 0,
    };

    /// <summary>Checks whether two available timestamps describe one repeat pair.</summary>
    /// <param name="releaseTime">The release timestamp.</param>
    /// <param name="pressTime">The next press timestamp.</param>
    /// <returns>Whether both timestamps are available and equal.</returns>
    private static bool SameStartupRepeatTime(uint releaseTime, uint pressTime) =>
        releaseTime != 0 && pressTime != 0 && releaseTime == pressTime;

    /// <summary>Reads a key state when the chooser uses an X11 display.</summary>
    /// <param name="dialog">The GTK chooser.</param>
    /// <param name="keycode">The hardware key code.</param>
    /// <param name="down">Whether the key is currently down.</param>
    /// <param name="pending">Whether older X events remain queued.</param>
    /// <returns>Whether X11 state was available.</returns>
    private static unsafe bool TryReadStartupX11Key(nint dialog, ushort keycode, out bool down, out bool pending)
    {
        down = false;
        pending = false;
        if (keycode is 0 or > byte.MaxValue)
        {
            return false;
        }

        try
        {
            var window = NativeMethods.GetWaylandParentWindow(dialog);
            var display = window == 0 ? 0 : NativeMethods.GetParentDisplay(window);
            if (display == 0 || NativeMethods.IsInstanceOf(display, NativeMethods.GetX11DisplayType()) == 0)
            {
                return false;
            }

            var x11Display = NativeMethods.GetStartupXDisplay(display);
            if (x11Display == 0)
            {
                return false;
            }

            byte* keys = stackalloc byte[XKeymapBytes];
            if (NativeMethods.QueryStartupXKeys(x11Display, keys) == 0)
            {
                return false;
            }

            pending = NativeMethods.CountStartupXEvents(x11Display, 0) != 0;
            down = (keys[keycode / BitsPerByte] & (1 << (keycode % BitsPerByte))) != 0;
            return true;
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

    /// <summary>Handles presses before GTK forwards them to disabled startup content.</summary>
    /// <param name="dialog">The emitting chooser.</param>
    /// <param name="keyEvent">The borrowed GDK event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>Nonzero when the event was consumed.</returns>
    private int OnStartupKey(nint dialog, nint keyEvent, nint data)
    {
        try
        {
            return OnStartupKeyCore(dialog, keyEvent, data);
        }
        catch (Exception exception)
        {
            CaptureStartupKeyboardFailure(exception);
            return 1;
        }
    }

    /// <summary>Processes a startup event inside the managed callback exception boundary.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="keyEvent">The borrowed event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>The GTK handling result.</returns>
    private int OnStartupKeyCore(nint dialog, nint keyEvent, nint data)
    {
        _ = data;
        if (_dialog != dialog || NativeMethods.GetStartupKeyValue(keyEvent, out var key) == 0)
        {
            return 0;
        }

        if (_startupPresentationActive && key == EscapeKey)
        {
            _ownerLifetime.Cancel();
            return 1;
        }

        var bit = StartupKeyBit(key);
        return bit == 0 ? 0 : HandleStartupPress(dialog, keyEvent, bit);
    }

    /// <summary>Applies the held-key guard to a Return press.</summary>
    /// <param name="dialog">The emitting chooser.</param>
    /// <param name="keyEvent">The borrowed key event.</param>
    /// <param name="bit">The held-key bit.</param>
    /// <returns>Nonzero when the event was consumed.</returns>
    private int HandleStartupPress(nint dialog, nint keyEvent, int bit)
    {
        var nativeResult = TryHandleStartupWaylandKey(dialog, keyEvent, bit, released: false);
        if (nativeResult.HasValue)
        {
            return nativeResult.Value;
        }

        if (ConsumeHeldStartupPress(bit, keyEvent))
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

        _startupHeldKeys |= bit;
        RememberStartupKeyCode(bit, keyEvent);
        return 1;
    }

    /// <summary>Consumes a press belonging to a guarded key gesture.</summary>
    /// <param name="bit">The held-key bit.</param>
    /// <param name="keyEvent">The borrowed key event.</param>
    /// <returns>Whether the press was consumed.</returns>
    private bool ConsumeHeldStartupPress(int bit, nint keyEvent)
    {
        if ((_startupUncertainKeys & bit) != 0)
        {
            _startupUncertainKeys &= ~bit;
            _startupPendingKeyReleases &= ~bit;
            return true;
        }

        if ((_startupPendingKeyReleases & bit) != 0 && !IsStartupRepeat(bit, keyEvent))
        {
            _startupPendingKeyReleases &= ~bit;
            _startupHeldKeys &= ~bit;
        }

        if ((_startupHeldKeys & bit) == 0)
        {
            return false;
        }

        _startupPendingKeyReleases &= ~bit;
        return true;
    }

    /// <summary>Removes the guard once no startup keys remain held.</summary>
    private void ClearStartupKeyGuardIfEmpty()
    {
        if (HasStartupHeldKeys)
        {
            return;
        }

        ClearStartupKeyGuard();
    }

    /// <summary>Records a consumed key's hardware code when GDK provides it.</summary>
    /// <param name="bit">The held-key bit.</param>
    /// <param name="keyEvent">The borrowed key event.</param>
    private void RememberStartupKeyCode(int bit, nint keyEvent)
    {
        if (NativeMethods.GetStartupKeyCode(keyEvent, out var code) == 0)
        {
            return;
        }

        if (bit == HeldReturn)
        {
            _startupReturnKeyCode = code;
        }
        else
        {
            _startupKeypadKeyCode = code;
        }
    }

    /// <summary>Retains held keys when releases may go to a different focused window.</summary>
    /// <param name="dialog">The emitting chooser.</param>
    /// <param name="focusEvent">The borrowed focus event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>Zero so GTK continues processing the focus change.</returns>
    private int OnStartupFocusOut(nint dialog, nint focusEvent, nint data)
    {
        try
        {
            return OnStartupFocusOutCore(dialog, focusEvent, data);
        }
        catch (Exception exception)
        {
            CaptureStartupKeyboardFailure(exception);
            return 0;
        }
    }

    /// <summary>Processes a startup event inside the managed callback exception boundary.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="focusEvent">The borrowed event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>The GTK handling result.</returns>
    private int OnStartupFocusOutCore(nint dialog, nint focusEvent, nint data)
    {
        _ = data;
        if (_dialog == dialog)
        {
            RetireStartupWaylandFocus(dialog, focusEvent);
            CancelStartupReconciliation();
            _startupUncertainKeys |= _startupHeldKeys;
            if (!_startupPresentationActive)
            {
                ClearStartupKeyGuardIfEmpty();
            }
        }

        return 0;
    }

    /// <summary>Reconciles held X11 keys after focus returns to the chooser.</summary>
    /// <param name="dialog">The emitting chooser.</param>
    /// <param name="focusEvent">The borrowed focus event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>Zero so GTK continues processing the focus change.</returns>
    private int OnStartupFocusIn(nint dialog, nint focusEvent, nint data)
    {
        try
        {
            return OnStartupFocusInCore(dialog, focusEvent, data);
        }
        catch (Exception exception)
        {
            CaptureStartupKeyboardFailure(exception);
            return 0;
        }
    }

    /// <summary>Processes a startup event inside the managed callback exception boundary.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="focusEvent">The borrowed event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>The GTK handling result.</returns>
    private int OnStartupFocusInCore(nint dialog, nint focusEvent, nint data)
    {
        RestoreStartupWaylandFocus(dialog, focusEvent);
        _ = data;
        if (_dialog != dialog)
        {
            return 0;
        }

        if (_startupHeldKeys != 0 && _startupReconcileSource == 0)
        {
            _startupReconcileHandler ??= OnStartupReconcile;
            _startupReconcileSource = NativeMethods.AddIdle(Marshal.GetFunctionPointerForDelegate(_startupReconcileHandler), 0);
        }

        return 0;
    }

    /// <summary>Retires keys known to have been released while X11 focus was elsewhere.</summary>
    /// <param name="data">The callback data.</param>
    /// <returns>Nonzero while queued X events must be processed.</returns>
    private int OnStartupReconcile(nint data)
    {
        _ = data;
        var dialog = _dialog;
        if (ReconcileStartupKey(dialog, HeldReturn, _startupReturnKeyCode) ||
            ReconcileStartupKey(dialog, HeldKeypadEnter, _startupKeypadKeyCode))
        {
            return 1;
        }

        _startupReconcileSource = 0;
        if (!_startupPresentationActive && !HasStartupHeldKeys)
        {
            ClearStartupKeyGuard();
        }

        return 0;
    }

    /// <summary>Reconciles one held key against X11 state.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="bit">The held-key bit.</param>
    /// <param name="keyCode">The hardware key code.</param>
    /// <returns>Whether queued events require another reconciliation.</returns>
    private bool ReconcileStartupKey(nint dialog, int bit, ushort keyCode)
    {
        if (dialog == 0 || (_startupHeldKeys & bit) == 0 || !TryReadStartupX11Key(dialog, keyCode, out var down, out var pending))
        {
            return false;
        }

        if (!pending && !down)
        {
            RetireStartupKey(bit);
        }

        return pending;
    }

    /// <summary>Removes one key from every guard state.</summary>
    /// <param name="bit">The held-key bit.</param>
    private void RetireStartupKey(int bit)
    {
        _startupHeldKeys &= ~bit;
        _startupPendingKeyReleases &= ~bit;
        _startupUncertainKeys &= ~bit;
    }

    /// <summary>Distinguishes an X11 repeat pair from a later genuine press.</summary>
    /// <param name="bit">The held-key bit.</param>
    /// <param name="keyEvent">The borrowed press event.</param>
    /// <returns>Whether this press can belong to a repeat pair.</returns>
    private bool IsStartupRepeat(int bit, nint keyEvent)
    {
        var releaseTime = bit == HeldReturn ? _startupReturnReleaseTime : _startupKeypadReleaseTime;
        var pressTime = NativeMethods.GetStartupEventTime(keyEvent);
        return SameStartupRepeatTime(releaseTime, pressTime);
    }

    /// <summary>Records a held-key release until the next press distinguishes an X11 repeat.</summary>
    /// <param name="dialog">The emitting chooser.</param>
    /// <param name="keyEvent">The borrowed GDK event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>Nonzero when the event was consumed.</returns>
    private int OnStartupKeyRelease(nint dialog, nint keyEvent, nint data)
    {
        try
        {
            return OnStartupKeyReleaseCore(dialog, keyEvent, data);
        }
        catch (Exception exception)
        {
            CaptureStartupKeyboardFailure(exception);
            return 1;
        }
    }

    /// <summary>Processes a startup event inside the managed callback exception boundary.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="keyEvent">The borrowed event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>The GTK handling result.</returns>
    private int OnStartupKeyReleaseCore(nint dialog, nint keyEvent, nint data)
    {
        _ = data;
        if (_dialog != dialog || NativeMethods.GetStartupKeyValue(keyEvent, out var key) == 0)
        {
            return 0;
        }

        if (_startupPresentationActive && key == EscapeKey)
        {
            return 1;
        }

        var bit = StartupKeyBit(key);
        var nativeResult = TryHandleStartupWaylandKey(dialog, keyEvent, bit, released: true);
        if (nativeResult.HasValue)
        {
            return nativeResult.Value;
        }

        if (bit == 0 || (_startupHeldKeys & bit) == 0)
        {
            return 0;
        }

        var time = NativeMethods.GetStartupEventTime(keyEvent);
        if (bit == HeldReturn)
        {
            _startupReturnReleaseTime = time;
        }
        else
        {
            _startupKeypadReleaseTime = time;
        }

        _startupPendingKeyReleases |= bit;
        _startupUncertainKeys &= ~bit;
        return 1;
    }

    /// <summary>Disconnects the temporary key and focus signals.</summary>
    private void ClearStartupKeyGuard()
    {
        var dialog = _dialog;
        var pressed = _startupKeySignal;
        var released = _startupKeyReleaseSignal;
        var focusOut = _startupFocusOutSignal;
        var focusIn = _startupFocusInSignal;
        CancelStartupReconciliation();
        DisconnectStartupDeviceRemoval();
        ClearStartupWaylandKeys();
        _startupKeySignal = 0;
        _startupKeyReleaseSignal = 0;
        _startupFocusOutSignal = 0;
        _startupFocusInSignal = 0;
        _startupHeldKeys = 0;
        _startupPendingKeyReleases = 0;
        _startupUncertainKeys = 0;
        _startupReturnKeyCode = 0;
        _startupKeypadKeyCode = 0;
        DisconnectStartupKeySignal(dialog, pressed);
        DisconnectStartupKeySignal(dialog, released);
        DisconnectStartupKeySignal(dialog, focusOut);
        DisconnectStartupKeySignal(dialog, focusIn);
        GC.KeepAlive(_startupKeyHandler);
        GC.KeepAlive(_startupKeyReleaseHandler);
        GC.KeepAlive(_startupFocusOutHandler);
        GC.KeepAlive(_startupFocusInHandler);
        GC.KeepAlive(_startupReconcileHandler);
    }

    /// <summary>Cancels a pending focus reconciliation before the chooser loses focus or closes.</summary>
    private void CancelStartupReconciliation()
    {
        var source = _startupReconcileSource;
        _startupReconcileSource = 0;
        if (source == 0)
        {
            return;
        }

        _ = NativeMethods.RemoveSource(source);
    }

    /// <summary>Disconnects one signal if its captured chooser is still live.</summary>
    /// <param name="dialog">The captured chooser.</param>
    /// <param name="signal">The signal identifier.</param>
    private void DisconnectStartupKeySignal(nint dialog, nuint signal)
    {
        if (dialog == 0 || _dialog != dialog || signal == 0)
        {
            return;
        }

        NativeMethods.Disconnect(dialog, signal);
    }
}
