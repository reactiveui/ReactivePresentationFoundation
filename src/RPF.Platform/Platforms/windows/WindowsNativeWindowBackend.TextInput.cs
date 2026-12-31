// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>Provides the input method of the windows over IMM32.</summary>
internal sealed partial class WindowsNativeWindowBackend : INativeTextInputBackend, INativeTextInputModeBackend
{
    /// <inheritdoc />
    public int SetTextInputEnabled(ulong handle, bool enabled, TextInputPurpose purpose)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return InvalidHandle;
        }

        return window.SetTextInputEnabled(enabled, purpose) ? 0 : Unsupported;
    }

    /// <inheritdoc />
    public int SetTextInputCursorRectangle(ulong handle, int x, int y, int width, int height)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return InvalidHandle;
        }

        window.SetTextInputCursorRectangle(x, y, width, height);
        return 0;
    }

    /// <inheritdoc />
    public int SetTextInputSurroundingText(ulong handle, string text, int cursor, int anchor)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return InvalidHandle;
        }

        window.SetTextInputSurroundingText(text, cursor, anchor);
        return 0;
    }

    /// <inheritdoc />
    public int SetTextInputMode(ulong handle, NativeTextInputMode mode)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return InvalidHandle;
        }

        return window.SetTextInputMode(mode) ? 0 : Unsupported;
    }

    /// <inheritdoc />
    public bool ReconvertSelection(ulong handle, bool reconvert) =>
        _windows.TryGetValue(handle, out var window) && window.IsOpen && window.ReconvertSelection(reconvert);

    /// <inheritdoc />
    public int ResetTextInput(ulong handle)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return InvalidHandle;
        }

        return window.ResetTextInput() ? 0 : Unsupported;
    }

    /// <inheritdoc />
    public int NextTextInputEvent(ulong handle, out NativeTextInputEvent input)
    {
        input = default;
        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        return window.TextInput.TryDequeue(out input) ? 1 : 0;
    }
}
