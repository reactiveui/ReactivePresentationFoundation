// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Binds the toplevel icon manager of the compositor.</summary>
internal sealed partial class WaylandClient
{
    /// <summary>The manager that gives toplevels their icons.</summary>
    private XdgToplevelIconManagerV1? _iconManager;

    /// <summary>Gets a value indicating whether the compositor lets a client set the icon of a toplevel.</summary>
    internal bool SupportsToplevelIcons => _globals.ContainsKey(XdgToplevelIconManagerV1.InterfaceName);

    /// <summary>Gets the toplevel icon manager, after the compositor announced the icon sizes that it prefers.</summary>
    /// <returns>The manager, or null when the compositor does not offer the xdg-toplevel-icon protocol.</returns>
    internal XdgToplevelIconManagerV1? GetToplevelIconManager()
    {
        if (_iconManager is null &&
            TryBindGlobal("xdg_toplevel_icon_manager_v1"u8, XdgToplevelIconManagerV1.InterfaceName, 1, static c => new XdgToplevelIconManagerV1(c), out var manager))
        {
            _iconManager = manager;

            // The sizes arrive as events after the bind, and the icon is built from them.
            Connection.Roundtrip();
        }

        return _iconManager;
    }
}
