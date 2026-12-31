// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Connects the input method of the native backend to the text controls in the content of a source, as the window of a shown <see cref="Window"/> does.</summary>
internal sealed partial class PlatformHwndSourceWindow : ITextInputWindowHost
{
    /// <inheritdoc />
    void ITextInputWindowHost.SetTextInputEnabled(bool enabled, TextInputPurpose purpose) => _ = TextInput()?.SetTextInputEnabled(_identity, enabled, purpose);

    /// <inheritdoc />
    void ITextInputWindowHost.SetTextInputCursorRectangle(Rect caret)
    {
        if (TextInput() is not { } backend || caret.IsEmpty)
        {
            return;
        }

        var x = (int)Math.Floor(caret.X * _scale);
        var y = (int)Math.Floor(caret.Y * _scale);
        var right = (int)Math.Ceiling(caret.Right * _scale);
        var bottom = (int)Math.Ceiling(caret.Bottom * _scale);
        _ = backend.SetTextInputCursorRectangle(_identity, x, y, right - x, bottom - y);
    }

    /// <inheritdoc />
    void ITextInputWindowHost.SetTextInputSurroundingText(string text, int cursor, int anchor)
    {
        ArgumentNullException.ThrowIfNull(text);
        _ = TextInput()?.SetTextInputSurroundingText(_identity, text, cursor, anchor);
    }

    /// <inheritdoc />
    void ITextInputWindowHost.SetTextInputMode(TextInputMode mode)
    {
        if (_disposed || _identity == 0 || _backend is not INativeTextInputModeBackend backend)
        {
            return;
        }

        _ = backend.SetTextInputMode(_identity, NativeTextInputMode.From(mode));
    }

    /// <inheritdoc />
    bool ITextInputWindowHost.ReconvertSelection(bool reconvert) => TextInput()?.ReconvertSelection(_identity, reconvert) == true;

    /// <inheritdoc />
    void ITextInputWindowHost.ResetTextInput()
    {
        if (InputDispatcher() is { } dispatcher)
        {
            dispatcher.ResetTextInput();
            return;
        }

        ResetNativeTextInput();
    }

    /// <summary>Gets the input method of the backend while the window is open.</summary>
    /// <returns>The input method, or null when the backend has none or the window is gone.</returns>
    private INativeTextInputBackend? TextInput() => _disposed || _identity == 0 ? null : _backend as INativeTextInputBackend;

    /// <summary>Tells the native input method to forget its composition.</summary>
    private void ResetNativeTextInput() => _ = TextInput()?.ResetTextInput(_identity);

    /// <summary>Hands the waiting input method notifications to the element of the content that has keyboard focus.</summary>
    /// <param name="dispatcher">The dispatcher of the root visual, or null when there is no root.</param>
    private void DrainTextInput(WindowInputDispatcher? dispatcher)
    {
        while (TextInput() is { } backend && backend.NextTextInputEvent(_identity, out var input) == 1)
        {
            dispatcher?.DispatchTextInput(in input);
        }
    }
}
