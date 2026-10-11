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

    /// <summary>Stores the text around the caret that the focused control reported, or null.</summary>
    private string? _imeSurroundingText;

    /// <summary>Stores the index of the caret in the reported text.</summary>
    private int _imeSurroundingCursor;

    /// <summary>Stores the index of the other end of the selection in the reported text.</summary>
    private int _imeSurroundingAnchor;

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
        UpdateTextServices(_imeEnabled);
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
        _tsf?.SetCaret(_imeCaret.Value);
        ApplyImeCaret();
    }

    /// <summary>Discards the composition of the input method without a result, after the host completed it with the preedit text.</summary>
    /// <returns>Whether the input method accepted the request.</returns>
    internal bool ResetTextInput()
    {
        _imeDecoder.Reset();
        _tsf?.Reset();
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

    /// <summary>Keeps the text around the caret, which answers the requests of the input method to reconvert text.</summary>
    /// <param name="text">The text around the caret.</param>
    /// <param name="cursor">The index of the caret in the text.</param>
    /// <param name="anchor">The index of the other end of the selection in the text.</param>
    internal void SetTextInputSurroundingText(string text, int cursor, int anchor)
    {
        _imeSurroundingText = text;
        _imeSurroundingCursor = cursor;
        _imeSurroundingAnchor = anchor;
        _tsf?.SetSurroundingText(text, cursor, anchor);
    }

    /// <summary>Opens or closes the input method and sets its conversion and sentence mode, as the focused control asks.</summary>
    /// <param name="mode">The request, with <see cref="NativeTextInputMode.Unchanged"/> for the parts to leave as they are.</param>
    /// <returns>Whether the operating system accepted the change.</returns>
    internal bool SetTextInputMode(NativeTextInputMode mode)
    {
        if (Handle == 0)
        {
            return false;
        }

        if (!_imeEnabled || mode.IsUnchanged)
        {
            return true;
        }

        _tsf?.ApplyMode(mode);
        var context = UnsafeNativeMethods.ImmGetContext(Handle);
        if (context == 0)
        {
            return false;
        }

        try
        {
            ApplyImeMode(context, mode);
            return true;
        }
        finally
        {
            _ = UnsafeNativeMethods.ImmReleaseContext(Handle, context);
        }
    }

    /// <summary>Applies the state of the input method to an input context.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="mode">The request.</param>
    private static void ApplyImeMode(nint context, NativeTextInputMode mode)
    {
        if (mode.Open != NativeTextInputMode.Unchanged)
        {
            _ = UnsafeNativeMethods.ImmSetOpenStatus(context, mode.Open);
        }

        if (mode.Conversion == NativeTextInputMode.Unchanged && mode.Sentence == NativeTextInputMode.Unchanged)
        {
            return;
        }

        uint conversion = 0;
        uint sentence = 0;
        _ = UnsafeNativeMethods.ImmGetConversionStatus(context, &conversion, &sentence);
        _ = UnsafeNativeMethods.ImmSetConversionStatus(
            context,
            mode.Conversion == NativeTextInputMode.Unchanged ? conversion : (uint)mode.Conversion,
            mode.Sentence == NativeTextInputMode.Unchanged ? sentence : (uint)mode.Sentence);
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

    /// <summary>Reads back a change that the user made to the open status, the conversion mode or the sentence mode of the input method.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The <c>IMN_</c> command.</param>
    /// <param name="longParameter">The command data.</param>
    /// <returns>The default result, so that the input method keeps showing its own interface.</returns>
    private nint ImeNotify(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        if (ImeModeNotification.TryDecode((uint)wordParameter, new ImmModeReader(Handle), out var input))
        {
            _imeDecoder.Enqueue(in input);
        }

        return Default(window, message, wordParameter, longParameter);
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

    /// <summary>Answers the requests of the input method to reconvert the selected text and to read the text before the caret.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The IMR_ request.</param>
    /// <param name="longParameter">A pointer to the RECONVERTSTRING that receives the answer, or zero to ask for its size.</param>
    /// <returns>The size of the answer, one to accept a changed range, zero to decline, or the default result for other requests.</returns>
    private nint ImeRequest(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        if (!_imeEnabled || _imeSurroundingText is not { } text)
        {
            return Default(window, message, wordParameter, longParameter);
        }

        var request = (uint)wordParameter;
        if (request == Imm32.ImrConfirmReconvertString)
        {
            return 1;
        }

        if (request is not (Imm32.ImrReconvertString or Imm32.ImrDocumentFeed))
        {
            return Default(window, message, wordParameter, longParameter);
        }

        var buffer = longParameter == 0 ? default : new Span<byte>((void*)longParameter, (int)*(uint*)longParameter);
        return ImeReconversion.Write(text, _imeSurroundingCursor, _imeSurroundingAnchor, request == Imm32.ImrDocumentFeed, buffer);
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
