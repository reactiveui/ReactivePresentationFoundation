// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Allows a presentation host to minimize, maximize, restore and move its native window. This interface is an RPF addition to WPF.</summary>
public interface IWindowStateHost
{
    /// <summary>Gets the state the operating system reports for the native window.</summary>
    WindowState NativeWindowState { get; }

    /// <summary>Asks the operating system to change the state of the native window.</summary>
    /// <param name="state">The requested state.</param>
    void SetNativeWindowState(WindowState state);

    /// <summary>Starts an operating system move of the window from the pointer press that is in progress.</summary>
    /// <returns>Whether the native window began a move.</returns>
    bool BeginNativeMove();
}
