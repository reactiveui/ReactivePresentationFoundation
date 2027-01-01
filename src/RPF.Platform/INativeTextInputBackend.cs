// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Supplies the input method services of one platform for a native window, next to <see cref="INativeWindowBackend"/>.</summary>
/// <remarks>
/// A backend that has no input method returns the unsupported status of its window ABI from every method and never has a notification.
/// Positions are in UTF-16 code units and rectangles are in client pixels, so a backend converts to and from the units of its protocol.
/// </remarks>
internal interface INativeTextInputBackend
{
    /// <summary>Enables or disables the input method for a window.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="enabled">Whether the focused control accepts input method composition.</param>
    /// <param name="purpose">The kind of text the focused control takes.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int SetTextInputEnabled(ulong handle, bool enabled, TextInputPurpose purpose);

    /// <summary>Reports the caret rectangle so that the input method can place its candidate window.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="x">The left edge in client pixels.</param>
    /// <param name="y">The top edge in client pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int SetTextInputCursorRectangle(ulong handle, int x, int y, int width, int height);

    /// <summary>Reports the text around the caret.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="text">The text that surrounds the caret.</param>
    /// <param name="cursor">The index of the caret in the text.</param>
    /// <param name="anchor">The index of the other end of the selection in the text.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int SetTextInputSurroundingText(ulong handle, string text, int cursor, int anchor);

    /// <summary>Queries or requests reconversion of the selection.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="reconvert">Whether to execute the request.</param>
    /// <returns>Whether the input method accepts the request.</returns>
    bool ReconvertSelection(ulong handle, bool reconvert) => false;

    /// <summary>Tells the input method to forget its composition.</summary>
    /// <param name="handle">The window identity.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int ResetTextInput(ulong handle);

    /// <summary>Dequeues one input method notification in the order the input method sent it.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="input">The dequeued notification.</param>
    /// <returns>One for a notification, zero when none is waiting, or a negative error.</returns>
    int NextTextInputEvent(ulong handle, out NativeTextInputEvent input);
}
