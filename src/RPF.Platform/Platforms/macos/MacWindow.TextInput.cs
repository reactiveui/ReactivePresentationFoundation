// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;
using CoreGraphics;

namespace RPF.Platform.MacOS;

/// <summary>The input method (<c>NSTextInputClient</c>) part of a Cocoa window.</summary>
internal sealed partial class MacWindow
{
    /// <summary>Stores the content view, which answers the text input client protocol.</summary>
    private MacContentView? _view;

    /// <summary>Gets the state that the text input client protocol reads and writes.</summary>
    internal MacTextInputState TextInput { get; } = new();

    /// <summary>Starts or stops the input method of the window.</summary>
    /// <param name="enabled">Whether the focused control accepts composition.</param>
    /// <param name="purpose">The kind of text the control takes.</param>
    /// <returns>Whether the window has a content view that can take the input method.</returns>
    internal bool SetTextInputEnabled(bool enabled, TextInputPurpose purpose)
    {
        TextInput.SetEnabled(enabled, purpose);
        if (_view is not { } view)
        {
            return false;
        }

        if (!TextInput.IsEnabled)
        {
            view.DiscardInput();
            view.DeactivateInput();
            return true;
        }

        _ = _window.MakeFirstResponder(view);
        view.ActivateInput();
        return true;
    }

    /// <summary>Stores the caret rectangle and tells the input method that it moved.</summary>
    /// <param name="x">The left edge in client pixels.</param>
    /// <param name="y">The top edge in client pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    internal void SetTextInputCursorRectangle(int x, int y, int width, int height)
    {
        TextInput.SetCaretRectangle(x, y, width, height);
        _view?.InvalidateCaret();
    }

    /// <summary>Forgets the marked text of the state and of the input method, after the host completed the composition itself.</summary>
    internal void ResetTextInput()
    {
        TextInput.Discard();
        _view?.DiscardInput();
    }

    /// <summary>Replaces the content view with the view that answers the text input client protocol.</summary>
    /// <returns>The view that is now the content view.</returns>
    private MacContentView InstallContentView()
    {
        _view = new(_window.ContentView!.Frame, TextInput, ScreenCaretRectangle);
        _window.ContentView = _view;
        return _view;
    }

    /// <summary>Gives a key event to the input method.</summary>
    /// <param name="nativeEvent">The key event.</param>
    /// <returns>What the input method did with the event.</returns>
    private MacKeyOutcome ProcessWithInputMethod(NSEvent nativeEvent)
    {
        if (_view is not { } view)
        {
            return MacKeyOutcome.NotHandled;
        }

        var activity = TextInput.Activity;
        var commands = TextInput.Commands;
        var hadMarkedText = TextInput.HasMarkedText;
        _ = view.HandleKey(nativeEvent);
        return TextInput.Classify(activity, commands, hadMarkedText);
    }

    /// <summary>Converts the caret rectangle of the state, in client pixels with a top-left origin, to Cocoa screen coordinates.</summary>
    /// <param name="state">The state that holds the caret rectangle.</param>
    /// <returns>The rectangle in screen coordinates.</returns>
    private CGRect ScreenCaretRectangle(MacTextInputState state)
    {
        var scale = Scale;
        var contentHeight = _window.ContentView!.Frame.Height;
        CGRect inView = new(state.CaretX / scale, contentHeight - ((state.CaretY + state.CaretHeight) / scale), state.CaretWidth / scale, state.CaretHeight / scale);
        return _window.ConvertRectToScreen(_view!.ConvertRectToView(inView, null));
    }
}
