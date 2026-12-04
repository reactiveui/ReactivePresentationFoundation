// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Creates the surfaces of hosted children and binds the globals that place them.</summary>
internal sealed partial class WaylandClient
{
    /// <summary>The child surfaces by surface id.</summary>
    private readonly Dictionary<uint, WaylandChildSurface> _childSurfaces = [];

    /// <summary>The subcompositor, bound on first use.</summary>
    private WlSubcompositor? _subcompositor;

    /// <summary>The viewporter, bound on first use.</summary>
    private WpViewporter? _viewporter;

    /// <summary>Gets whether the compositor can place subsurfaces.</summary>
    internal bool SupportsSubsurfaces => _globals.ContainsKey(WlSubcompositor.InterfaceName);

    /// <summary>Gets the subcompositor.</summary>
    /// <returns>The subcompositor, or null when the compositor offers none.</returns>
    internal WlSubcompositor? GetSubcompositor()
    {
        if (_subcompositor is null && TryBindGlobal("wl_subcompositor"u8, WlSubcompositor.InterfaceName, 1, static c => new WlSubcompositor(c), out var subcompositor))
        {
            _subcompositor = subcompositor;
        }

        return _subcompositor;
    }

    /// <summary>Gets the viewporter that crops and scales surfaces.</summary>
    /// <returns>The viewporter, or null when the compositor offers none.</returns>
    internal WpViewporter? GetViewporter()
    {
        if (_viewporter is null && TryBindGlobal("wp_viewporter"u8, WpViewporter.InterfaceName, 1, static c => new WpViewporter(c), out var viewporter))
        {
            _viewporter = viewporter;
        }

        return _viewporter;
    }

    /// <summary>Creates a surface on the connection for a hosted child.</summary>
    /// <returns>The child surface, or null when the compositor cannot place subsurfaces.</returns>
    internal WaylandChildSurface? CreateChildSurface()
    {
        if (GetSubcompositor() is null)
        {
            return null;
        }

        var child = new WaylandChildSurface(this, Compositor.CreateSurface());
        _childSurfaces[child.Id] = child;
        return child;
    }

    /// <summary>Finds a child surface.</summary>
    /// <param name="surfaceId">The id of its wl_surface.</param>
    /// <returns>The child surface, or null.</returns>
    internal WaylandChildSurface? FindChildSurface(uint surfaceId) => _childSurfaces.GetValueOrDefault(surfaceId);

    /// <summary>Forgets a child surface that was destroyed.</summary>
    /// <param name="surfaceId">The id of its wl_surface.</param>
    internal void ReleaseChildSurface(uint surfaceId) => _ = _childSurfaces.Remove(surfaceId);
}
