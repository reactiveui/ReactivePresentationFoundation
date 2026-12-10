// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;
using RPF.Wayland;

namespace RPF.Platform.Linux;

/// <summary>Provides the input method of the compositor through the zwp_text_input_v3 protocol.</summary>
internal sealed partial class WaylandNativeWindowBackend : INativeTextInputModeBackend
{
    /// <inheritdoc />
    public int SetTextInputEnabled(ulong handle, bool enabled, TextInputPurpose purpose)
    {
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
}
