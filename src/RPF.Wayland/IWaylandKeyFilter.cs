// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>Sees the key events of the seat before the focused window does, so that an input method outside the compositor can take them.</summary>
internal interface IWaylandKeyFilter
{
    /// <summary>Offers a key event that is about to reach a window.</summary>
    /// <param name="window">The window that has keyboard focus.</param>
    /// <param name="key">The key event.</param>
    /// <returns>Whether the filter took the key; a key that it took reaches the window only through <see cref="WaylandClient.Deliver"/>.</returns>
    bool TryFilter(WaylandWindow window, in WaylandKeyEvent key);

    /// <summary>Reports that the keyboard focus moved, before the window that lost it is told.</summary>
    /// <param name="surface">The surface that has keyboard focus, or zero when none has it.</param>
    void OnKeyboardFocus(uint surface);

    /// <summary>
    /// Reports that a window gave its keyboard focus to one of its subsurfaces, or took it back: while the window has keyboard focus, the subsurface stands in for it, takes
    /// its keys and owns the text input.
    /// </summary>
    /// <param name="surface">The surface of the window that the compositor gives keyboard focus to.</param>
    /// <param name="target">The surface of the subsurface that stands in for it, or zero to end the redirect.</param>
    void OnKeyboardRedirect(uint surface, uint target);
}
