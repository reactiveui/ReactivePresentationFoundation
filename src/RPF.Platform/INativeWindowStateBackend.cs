// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optional native support for minimizing, maximizing, restoring and moving a window.</summary>
internal interface INativeWindowStateBackend
{
    /// <summary>Reads the state of the window as the operating system reports it.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <returns>The state.</returns>
    WindowState GetWindowState(ulong handle);

    /// <summary>Asks the operating system to change the state of the window.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="state">The requested state.</param>
    void SetWindowState(ulong handle, WindowState state);

    /// <summary>Starts an operating system move of the window from the pointer press in progress.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <returns>Whether the move began.</returns>
    bool BeginMove(ulong handle);
}
