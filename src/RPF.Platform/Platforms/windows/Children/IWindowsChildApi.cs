// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows;

/// <summary>The Win32 calls the child window manager makes, as a seam the tests replace.</summary>
internal interface IWindowsChildApi
{
    /// <summary>Tells whether a handle identifies an existing window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Whether the window exists.</returns>
    bool IsWindow(nint window);

    /// <summary>Gets the parent of a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The parent, or zero.</returns>
    nint GetParent(nint window);

    /// <summary>Changes the parent of a child window.</summary>
    /// <param name="window">The child window.</param>
    /// <param name="parent">The new parent.</param>
    void SetParent(nint window, nint parent);

    /// <summary>Reads the style bits of a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The bits of GWL_STYLE.</returns>
    nint ReadStyle(nint window);

    /// <summary>Reads the size of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="width">Receives the width.</param>
    /// <param name="height">Receives the height.</param>
    /// <returns>Whether the size was read.</returns>
    bool TryGetSize(nint window, out int width, out int height);

    /// <summary>Moves and sizes a window without waiting for its thread and without changing its z-order.</summary>
    /// <param name="window">The window.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    void SetBounds(nint window, int x, int y, int width, int height);

    /// <summary>Limits the visible part of a window to a rectangle of its own coordinates.</summary>
    /// <param name="window">The window.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>Whether Windows accepted ownership of the region.</returns>
    bool SetRegion(nint window, int x, int y, int width, int height);

    /// <summary>Removes the limit of the visible part.</summary>
    /// <param name="window">The window.</param>
    void ClearRegion(nint window);

    /// <summary>Shows or hides a window without activating it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="visible">Whether the window is shown.</param>
    void Show(nint window, bool visible);

    /// <summary>Enables or disables input for a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="enabled">Whether the window takes input.</param>
    void Enable(nint window, bool enabled);

    /// <summary>Gives keyboard focus to a window.</summary>
    /// <param name="window">The window.</param>
    void SetFocus(nint window);

    /// <summary>Gets whether a window or a descendant has keyboard focus.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Whether focus is inside the window.</returns>
    bool HasFocus(nint window);

    /// <summary>Tells whether the calling thread created a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Whether the window belongs to this thread.</returns>
    bool IsOwnThread(nint window);

    /// <summary>Installs the subclass procedure of the manager on a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="reference">The value the procedure gets back with every message.</param>
    /// <returns>Whether the subclass was installed.</returns>
    bool Subclass(nint window, nuint reference);

    /// <summary>Removes the subclass procedure of the manager from a window.</summary>
    /// <param name="window">The window.</param>
    void RemoveSubclass(nint window);

    /// <summary>Passes a message on to the window procedure the subclass replaced.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The result of the message.</returns>
    nint DefaultProcedure(nint window, uint message, nuint wordParameter, nint longParameter);
}
