// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The input method (IMM32) part of a Win32 window.</summary>
internal sealed unsafe partial class WindowsWindow
{
    /// <summary>Stores the decoder that turns the composition messages into input method notifications.</summary>
    private readonly ImeCompositionDecoder _imeDecoder = new();

    /// <summary>Stores whether the input method is associated with the window.</summary>
    private bool _imeEnabled;

    /// <summary>Stores the caret rectangle in client pixels that was reported last, or null.</summary>
    private NativeRect? _imeCaret;

    /// <summary>Gets the decoder whose notifications the host dequeues.</summary>
    internal ImeCompositionDecoder TextInput => _imeDecoder;

    /// <summary>Associates the input method with the window or removes the association.</summary>
    /// <param name="enabled">Whether the focused control accepts composition.</param>
    /// <param name="purpose">The kind of text the control takes; a password has no input method.</param>
    /// <returns>Whether the operating system accepted the change.</returns>
    internal bool SetTextInputEnabled(bool enabled, TextInputPurpose purpose)
    {
        if (Handle == 0)
        {
            return false;
        }

        _imeEnabled = enabled && purpose != TextInputPurpose.Password;
        var associated = UnsafeNativeMethods.ImmAssociateContextEx(Handle, 0, _imeEnabled ? Imm32.IaceDefault : 0) != 0;
        if (_imeEnabled)
        {
            ApplyImeCaret();
        }

        return associated;
    }

    /// <summary>Stores the caret rectangle and tells the input method where to place its windows.</summary>
    /// <param name="x">The left edge in client pixels.</param>
    /// <param name="y">The top edge in client pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    internal void SetTextInputCursorRectangle(int x, int y, int width, int height)
    {
        _imeCaret = new NativeRect { Left = x, Top = y, Right = x + width, Bottom = y + height };
        ApplyImeCaret();
    }

    /// <summary>Discards the composition of the input method without a result, after the host completed it with the preedit text.</summary>
    /// <returns>Whether the input method accepted the request.</returns>
    internal bool ResetTextInput()
    {
        _imeDecoder.Reset();
        var context = Handle == 0 ? 0 : UnsafeNativeMethods.ImmGetContext(Handle);
        if (context == 0)
        {
            return false;
        }

        try
        {
            return UnsafeNativeMethods.ImmNotifyIME(context, Imm32.NiCompositionStr, Imm32.CpsCancel, 0) != 0;
        }
        finally
        {
            _ = UnsafeNativeMethods.ImmReleaseContext(Handle, context);
        }
    }

    /// <summary>Handles a composition message while the input method is associated with the window.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>Zero when the host handled the message, otherwise the default result.</returns>
    private nint ImeComposition(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        if (!_imeEnabled)
        {
            return Default(window, message, wordParameter, longParameter);
        }

        if (message == Imm32.WmImeStartComposition)
        {
            ApplyImeCaret();
        }

        return _imeDecoder.Handle(message, longParameter, new ImmContextReader(Handle)) ? 0 : Default(window, message, wordParameter, longParameter);
    }

    /// <summary>Lets the input method show its candidate window but not its own composition window, which the text control draws inline.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">Whether the window is activated.</param>
    /// <param name="longParameter">The ISC_ flags of the user interface that the window may show.</param>
    /// <returns>The default result.</returns>
    private nint ImeSetContext(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        var flags = _imeEnabled ? (nint)((nuint)longParameter & ~(nuint)Imm32.IscShowUiCompositionWindow) : longParameter;
        return Default(window, message, wordParameter, flags);
    }

    /// <summary>Places the composition and candidate windows of the input method at the caret.</summary>
    private void ApplyImeCaret()
    {
        if (_imeCaret is not { } caret || Handle == 0)
        {
            return;
        }

        var context = UnsafeNativeMethods.ImmGetContext(Handle);
        if (context == 0)
        {
            return;
        }

        try
        {
            var composition = new CompositionForm { Style = Imm32.CfsForcePosition, Position = new() { X = caret.Left, Y = caret.Top } };
            var candidate = new CandidateForm { Style = Imm32.CfsExclude, Position = new() { X = caret.Left, Y = caret.Bottom }, Area = caret };
            _ = UnsafeNativeMethods.ImmSetCompositionWindow(context, &composition);
            _ = UnsafeNativeMethods.ImmSetCandidateWindow(context, &candidate);
        }
        finally
        {
            _ = UnsafeNativeMethods.ImmReleaseContext(Handle, context);
        }
    }
}
