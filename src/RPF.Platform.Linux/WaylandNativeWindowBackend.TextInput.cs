// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;
using RPF.Wayland;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux;

/// <summary>Provides the input method of the compositor through the zwp_text_input_v3 protocol, or the IBus input method when the windows use it.</summary>
internal sealed partial class WaylandNativeWindowBackend : INativeTextInputModeBackend, IIBusKeyTarget
{
    /// <summary>The client name that the IBus daemon shows for the windows of the process.</summary>
    private const string IBusClientName = "rpf";

    /// <summary>The IBus input method, when the windows use it.</summary>
    private IBusTextInput? _ibus;

    /// <summary>Whether the input method of the windows was chosen.</summary>
    private bool _inputMethodChosen;

    /// <inheritdoc />
    public int SetTextInputEnabled(ulong handle, bool enabled, TextInputPurpose purpose)
    {
        if (IBusFor(handle, out var surface) is { } ibus)
        {
            ibus.SetEnabled(surface, enabled, purpose);
            return 0;
        }

        if (TextInputFor(handle, out var window) is not { } input)
        {
            return TextInputStatus(window);
        }

        input.SetEnabled(window!.SurfaceId, enabled, Purpose(purpose));
        return 0;
    }

    /// <inheritdoc />
    public int SetTextInputMode(ulong handle, NativeTextInputMode mode)
    {
        if (IBusFor(handle, out var surface) is { } ibus)
        {
            // IBus has no request for the open state or the conversion and sentence modes of a client; the content hints go with the content type.
            ibus.SetContentHints(surface, mode.Hints);
            return 0;
        }

        if (TextInputFor(handle, out var window) is not { } input)
        {
            return TextInputStatus(window);
        }

        input.SetContentHints(window!.SurfaceId, mode.Hints);
        return 0;
    }

    /// <inheritdoc />
    public int SetTextInputCursorRectangle(ulong handle, int x, int y, int width, int height)
    {
        if (IBusFor(handle, out var surface) is { } ibus)
        {
            ibus.SetCursorRectangle(surface, x, y, width, height);
            return 0;
        }

        if (TextInputFor(handle, out var window) is not { } input)
        {
            return TextInputStatus(window);
        }

        var scale = Math.Max(1, window!.ScaleFactor);
        input.SetCursorRectangle(window.SurfaceId, (int)(x / scale), (int)(y / scale), Math.Max(1, (int)(width / scale)), Math.Max(1, (int)(height / scale)));
        return 0;
    }

    /// <inheritdoc />
    public int SetTextInputSurroundingText(ulong handle, string text, int cursor, int anchor)
    {
        if (IBusFor(handle, out var surface) is { } ibus)
        {
            ibus.SetSurroundingText(surface, text, cursor, anchor);
            return 0;
        }

        if (TextInputFor(handle, out var window) is not { } input)
        {
            return TextInputStatus(window);
        }

        input.SetSurroundingText(window!.SurfaceId, text, cursor, anchor);
        return 0;
    }

    /// <inheritdoc />
    public int ResetTextInput(ulong handle)
    {
        if (IBusFor(handle, out var surface) is { } ibus)
        {
            ibus.Reset(surface);
            return 0;
        }

        if (TextInputFor(handle, out var window) is not { } input)
        {
            return TextInputStatus(window);
        }

        input.Reset(window!.SurfaceId);
        return 0;
    }

    /// <inheritdoc />
    public int NextTextInputEvent(ulong handle, out NativeTextInputEvent input)
    {
        input = default;
        if (IBusFor(handle, out var surface) is { } ibus)
        {
            return ibus.TryDequeue(surface, out input) ? 1 : 0;
        }

        if (TextInputFor(handle, out var window) is not { } textInput)
        {
            return TextInputStatus(window);
        }

        // The protocol has no state of the input method to read. An input method that answers the enabled state of the surface with a done event is attached, which is
        // the open state; the conversion and sentence modes stay with the application.
        if (textInput.TryTakeStateChange(window!.SurfaceId, out var open))
        {
            input = NativeTextInputEvent.ModeChanged(open ? 1 : 0, NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged);
            return 1;
        }

        if (!textInput.TryDequeue(window.SurfaceId, out var received))
        {
            return 0;
        }

        input = received.Kind switch
        {
            WaylandTextInputEventKind.Preedit => NativeTextInputEvent.Preedit(received.Text, received.Caret),
            WaylandTextInputEventKind.Commit => NativeTextInputEvent.Commit(received.Text),
            _ => NativeTextInputEvent.Delete(received.DeleteBefore, received.DeleteAfter),
        };
        return 1;
    }

    /// <summary>Maps the kind of text of the focused control to the content purpose of the protocol.</summary>
    /// <param name="purpose">The kind of text.</param>
    /// <returns>The content purpose.</returns>
    private static uint Purpose(TextInputPurpose purpose) => purpose switch
    {
        TextInputPurpose.Digits => WaylandTextInput.DigitsPurpose,
        TextInputPurpose.Number => WaylandTextInput.NumberPurpose,
        TextInputPurpose.Phone => WaylandTextInput.PhonePurpose,
        TextInputPurpose.Url => WaylandTextInput.UrlPurpose,
        TextInputPurpose.Email => WaylandTextInput.EmailPurpose,
        TextInputPurpose.Password => WaylandTextInput.PasswordPurpose,
        TextInputPurpose.Alpha => WaylandTextInput.AlphaPurpose,
        TextInputPurpose.Name => WaylandTextInput.NamePurpose,
        TextInputPurpose.Pin => WaylandTextInput.PinPurpose,
        TextInputPurpose.Date => WaylandTextInput.DatePurpose,
        TextInputPurpose.Time => WaylandTextInput.TimePurpose,
        TextInputPurpose.DateTime => WaylandTextInput.DateTimePurpose,
        _ => WaylandTextInput.NormalPurpose,
    };

    /// <summary>Returns the status for a window that has no text input.</summary>
    /// <param name="window">The window, or null when the handle is unknown.</param>
    /// <returns>The invalid handle status for an unknown window, otherwise the unsupported status.</returns>
    private static int TextInputStatus(WaylandWindow? window) => window is null ? InvalidHandle : Unsupported;

    /// <summary>Finds the text input of the seat for a window.</summary>
    /// <param name="handle">The window handle.</param>
    /// <param name="window">The window, or null when the handle is unknown.</param>
    /// <returns>The text input, or null when the handle is unknown or the compositor offers no text input protocol.</returns>
    private WaylandTextInput? TextInputFor(ulong handle, out WaylandWindow? window)
    {
        window = _windows.GetValueOrDefault(handle);
        return window is null ? null : Client().GetTextInput();
    }

    /// <inheritdoc />
    void IIBusKeyTarget.Deliver(uint surface, in WaylandKeyEvent key)
    {
        if (Volatile.Read(ref _client)?.FindWindow(surface) is { IsOpen: true } window)
        {
            WaylandClient.Deliver(window, in key);
        }
    }

    /// <summary>Finds the IBus input method for a window, when the windows use IBus.</summary>
    /// <param name="handle">The window handle.</param>
    /// <param name="surface">The surface of the window.</param>
    /// <returns>The input method, or null when the handle is unknown or the windows use the input method of the compositor.</returns>
    private IBusTextInput? IBusFor(ulong handle, out uint surface)
    {
        surface = _windows.TryGetValue(handle, out var window) ? window.SurfaceId : 0;
        return surface == 0 ? null : InputMethod();
    }

    /// <summary>Chooses the input method of the windows once and starts the IBus client when they use it.</summary>
    /// <returns>The IBus input method, or null when the windows use the input method of the compositor or IBus cannot be found.</returns>
    private IBusTextInput? InputMethod()
    {
        if (_inputMethodChosen)
        {
            return _ibus;
        }

        _inputMethodChosen = true;
        var client = Client();
        if (!LinuxInputMethodChoice.UsesIBus(Environment.GetEnvironmentVariable, () => client.GetTextInput() is not null) || IBusAddress.Find() is not { } address)
        {
            return null;
        }

        var ibus = new IBusTextInput(cancellation => OwnedBus.ConnectAsync(address, cancellation), this, client.Connection.SignalIdleWait, IBusClientName);
        _ibus = ibus;
        client.KeyFilter = ibus;

        // A child source can hold the keyboard focus of its window before the input method was chosen.
        foreach (var window in _windows.Values)
        {
            var target = window.KeyboardDelegateSurface;
            if (target != 0)
            {
                ibus.OnKeyboardRedirect(window.SurfaceId, target);
            }
        }

        ibus.OnKeyboardFocus(client.KeyboardSurface);
        ibus.Start();
        return ibus;
    }

    /// <summary>Gives the windows the keys that IBus answered, before the window reads its input.</summary>
    private void ReleaseInputMethodKeys() => _ibus?.ReleaseKeys();

    /// <summary>Stops sending the keys of the windows to the IBus client, before it is disposed.</summary>
    private void DetachInputMethod()
    {
        if (_ibus is not null && Volatile.Read(ref _client) is { } client)
        {
            client.KeyFilter = null;
        }
    }
}
