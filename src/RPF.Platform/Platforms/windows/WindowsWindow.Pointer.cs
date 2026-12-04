// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The pen and touch (WM_POINTER) part of a Win32 window.</summary>
internal sealed partial class WindowsWindow
{
    /// <summary>Stores the decoder that turns the pointer messages of pens and touch contacts into host packets.</summary>
    private readonly PointerMessageDecoder _pointerDecoder = new();

    /// <summary>Checks whether a message is one of the pointer messages that the host decodes.</summary>
    /// <param name="message">The message.</param>
    /// <returns>Whether the message is a pointer message.</returns>
    private static bool IsPointerMessage(uint message) => message is Win32.WmPointerDown or Win32.WmPointerUpdate or Win32.WmPointerUp
        or Win32.WmPointerEnter or Win32.WmPointerLeave or Win32.WmPointerCaptureChanged;

    /// <summary>Handles one message: pointer messages first, and every other message by its own handler.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The message result.</returns>
    private nint Process(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        if (TryHook(window, message, wordParameter, longParameter, out var hooked))
        {
            return hooked;
        }

        if (IsPointerMessage(message))
        {
            return PointerMessage(window, message, wordParameter, longParameter);
        }

        return message == WindowsSystemGestureStatus.Message
            ? SystemGestureStatusQuery(window, message, wordParameter, longParameter)
            : ProcessMessage(window, message, wordParameter, longParameter);
    }

    /// <summary>Handles a pointer message: a pen or touch contact is queued as host packets and the default procedure does not see it, so Windows does not create mouse messages for it.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter, whose low word is the pointer identifier.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>Zero for a pen or touch contact, otherwise the result of the default procedure.</returns>
    private nint PointerMessage(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        if (!_pointerDecoder.Handle(message, wordParameter, new WindowsPointerReader(window)))
        {
            return Default(window, message, wordParameter, longParameter);
        }

        while (_pointerDecoder.TryDequeue(out var packet))
        {
            Input.Push(packet);
        }

        return 0;
    }
}
