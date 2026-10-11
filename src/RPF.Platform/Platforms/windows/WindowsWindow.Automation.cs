// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>Answers the requests of UI Automation for the provider of the window.</summary>
internal sealed partial class WindowsWindow
{
    /// <summary>Answers <c>WM_GETOBJECT</c>: a request for the root provider gets the provider of the window peer, any other request the default answer.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="message">The message identifier.</param>
    /// <param name="wordParameter">The first message parameter.</param>
    /// <param name="longParameter">The second message parameter.</param>
    /// <returns>The message result.</returns>
    private static nint AutomationRequested(nint window, uint message, nuint wordParameter, nint longParameter) =>
        WindowsAutomation.Bridge is { } bridge && bridge.TryAnswer(window, wordParameter, longParameter, out var result)
            ? result
            : Default(window, message, wordParameter, longParameter);
}
