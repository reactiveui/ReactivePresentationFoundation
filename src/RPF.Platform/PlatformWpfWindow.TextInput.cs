// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Connects the input method of the native backend to the text controls of the window.</summary>
public sealed partial class PlatformWpfWindow
{
    /// <inheritdoc />
    void ITextInputWindowHost.SetTextInputEnabled(bool enabled, TextInputPurpose purpose)
    {
        VerifyAccess();
        _ = ActiveTextInputBackend()?.SetTextInputEnabled(_handle, enabled, purpose);
    }

    /// <inheritdoc />
    void ITextInputWindowHost.SetTextInputCursorRectangle(Rect caret)
    {
        VerifyAccess();
        var backend = ActiveTextInputBackend();
        if (backend is null || caret.IsEmpty)
        {
            return;
        }

        var x = (int)Math.Floor(caret.X * _scale);
        var y = (int)Math.Floor(caret.Y * _scale);
        var right = (int)Math.Ceiling(caret.Right * _scale);
        var bottom = (int)Math.Ceiling(caret.Bottom * _scale);
        _ = backend.SetTextInputCursorRectangle(_handle, x, y, right - x, bottom - y);
    }

    /// <inheritdoc />
    void ITextInputWindowHost.SetTextInputSurroundingText(string text, int cursor, int anchor)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(text);
        _ = ActiveTextInputBackend()?.SetTextInputSurroundingText(_handle, text, cursor, anchor);
    }

    /// <inheritdoc />
    void ITextInputWindowHost.SetTextInputMode(TextInputMode mode)
    {
        VerifyAccess();
        if (!CanPump || _backend is not INativeTextInputModeBackend backend)
        {
            return;
        }

        _ = backend.SetTextInputMode(_handle, NativeTextInputMode.From(mode));
    }

    bool ITextInputWindowHost.ReconvertSelection(bool reconvert)
    {
        VerifyAccess();
        return ActiveTextInputBackend()?.ReconvertSelection(_handle, reconvert) == true;
    }

    /// <inheritdoc />
    void ITextInputWindowHost.ResetTextInput()
    {
        VerifyAccess();
        _input.ResetTextInput();
    }

    /// <summary>Gets the input method of the backend while the window is open.</summary>
    /// <returns>The input method, or null when the backend has none or the window is not open.</returns>
    private INativeTextInputBackend? ActiveTextInputBackend() => CanPump ? _backend as INativeTextInputBackend : null;

    /// <summary>Tells the native input method to forget its composition.</summary>
    private void ResetNativeTextInput() => _ = _handle == 0 ? 0 : (_backend as INativeTextInputBackend)?.ResetTextInput(_handle);

    /// <summary>Routes the pending input method notifications to the element that has keyboard focus.</summary>
    private void DrainTextInput()
    {
        if (_backend is not INativeTextInputBackend backend)
        {
            return;
        }

        while (CanPump && backend.NextTextInputEvent(_handle, out var input) == 1)
        {
            // Input-method state is dispatcher-wide, even when this window cannot receive text.
            if (input.Kind == NativeTextInputEventKind.ModeChanged)
            {
                _input.DispatchTextInput(in input);
                continue;
            }

            if (_inputSuppressed)
            {
                continue;
            }

            var recipient = ResolveKeyboardRecipient(_window).NativeHost as PlatformWpfWindow;

            // Do not redirect a live suppressed popup's input to its owner.
            if (recipient is { CanPump: true, _inputSuppressed: false })
            {
                recipient._input.DispatchTextInput(in input);
            }
            else if (recipient is not { CanPump: true })
            {
                _input.DispatchTextInput(in input);
            }
        }
    }
}
