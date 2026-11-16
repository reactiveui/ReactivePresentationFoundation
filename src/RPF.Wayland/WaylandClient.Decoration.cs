// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Binds the decoration manager of the compositor.</summary>
internal sealed partial class WaylandClient
{
    /// <summary>The manager that creates the decoration objects of toplevels.</summary>
    private ZxdgDecorationManagerV1? _decorationManager;

    /// <summary>Gets a value indicating whether the compositor lets a client choose who draws the decorations.</summary>
    internal bool SupportsDecorations => _globals.ContainsKey(ZxdgDecorationManagerV1.InterfaceName);

    /// <summary>Gets the decoration manager.</summary>
    /// <returns>The manager, or null when the compositor does not offer the xdg-decoration protocol.</returns>
    internal ZxdgDecorationManagerV1? GetDecorationManager()
    {
        if (_decorationManager is null &&
            TryBindGlobal("zxdg_decoration_manager_v1"u8, ZxdgDecorationManagerV1.InterfaceName, 1, static c => new ZxdgDecorationManagerV1(c), out var manager))
        {
            _decorationManager = manager;
        }

        return _decorationManager;
    }
}
