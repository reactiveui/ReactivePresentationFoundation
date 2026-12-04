// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Sees the messages of a native window before the host handles them.</summary>
internal interface INativeWindowMessageHook
{
    /// <summary>Offers a window message to the hook.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first message parameter.</param>
    /// <param name="longParameter">The second message parameter.</param>
    /// <param name="result">The result of the message when the hook handled it.</param>
    /// <returns>Whether the hook handled the message, so the host does not.</returns>
    bool TryHandle(nint window, uint message, nuint wordParameter, nint longParameter, out nint result);
}
