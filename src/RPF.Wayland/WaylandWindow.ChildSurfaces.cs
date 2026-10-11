// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Gives child surfaces access to the base surface of the window.</summary>
internal sealed partial class WaylandWindow
{
    /// <summary>Gets the base surface, which is the parent of the subsurfaces that carry hosted children.</summary>
    internal WlSurface BaseSurface => _surface;

    /// <summary>Commits the base surface, which applies the position and the order of its subsurfaces.</summary>
    internal void CommitBaseSurface()
    {
        _surface.Commit();
        _client.Connection.Flush();
    }
}
