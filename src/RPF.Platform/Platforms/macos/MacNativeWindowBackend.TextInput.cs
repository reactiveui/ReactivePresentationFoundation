// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Provides the input method of the windows over <c>NSTextInputClient</c>.</summary>
internal sealed partial class MacNativeWindowBackend : INativeTextInputBackend, INativeInputMethodUiBackend
{
    /// <summary>The observer of the selected keyboard input source, which is created when the first control takes text input.</summary>
    private MacInputSourceObserver? _inputSources;

    /// <inheritdoc />
    /// <remarks>macOS has no dialog of an application for its input methods; the user configures them in System Settings.</remarks>
    public bool CanShowConfigurationUI => false;

    /// <inheritdoc />
    public bool CanShowRegisterWordUI => false;

    /// <inheritdoc />
    public int ShowConfigureUI(ulong handle) => Unsupported;

    /// <inheritdoc />
    public int ShowRegisterWordUI(ulong handle, string registeredText) => Unsupported;

    /// <inheritdoc />
    public int SetTextInputEnabled(ulong handle, bool enabled, TextInputPurpose purpose)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return InvalidHandle;
        }

        (_inputSources ??= new(OnInputSourceSelected)).Start();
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
        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        window.TextInput.SetSurroundingText(text, cursor, anchor);
        return 0;
    }

    /// <inheritdoc />
    public int ResetTextInput(ulong handle)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return InvalidHandle;
        }

        window.ResetTextInput();
        return 0;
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

    /// <summary>Tells every window that the user selected another keyboard input source, so that the open status of the input method is read back.</summary>
    /// <param name="asciiCapable">Whether the selected input source types ASCII.</param>
    private void OnInputSourceSelected(bool asciiCapable)
    {
        foreach (var window in _windows.Values)
        {
            window.TextInput.QueueInputSourceSelected(asciiCapable);
        }
    }
}
