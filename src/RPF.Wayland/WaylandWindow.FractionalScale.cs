// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Renders the window at the scale the compositor prefers as a fraction (wp_fractional_scale_v1), with a viewport (wp_viewport) that maps the buffer to the logical size.</summary>
internal sealed partial class WaylandWindow
{
    /// <summary>The scale object of the surface, or null when the compositor offers none.</summary>
    private WpFractionalScaleV1? _fractionalScale;

    /// <summary>The viewport of the surface, or null when the compositor offers no fractional scale or no viewporter.</summary>
    private WpViewport? _viewport;

    /// <summary>The scale the compositor prefers, in 1/120, or zero before it told.</summary>
    private uint _preferredFractionalScale;

    /// <summary>The destination the committed viewport has, or zero when it has none.</summary>
    private (int Width, int Height) _committedDestination;

    /// <summary>Gets the scale the compositor prefers for the window: the fraction it announced, else the integer buffer scale, whether or not the window can render at it.</summary>
    internal double FractionalScale => _preferredFractionalScale == 0 ? Scale : WaylandFractionalScale.ToFactor(_preferredFractionalScale);

    /// <summary>Gets a value indicating whether the window renders at a fractional scale: the compositor announced one and the surface has a viewport.</summary>
    internal bool UsesViewport => _viewport is not null && _preferredFractionalScale != 0;

    /// <summary>Gets the device pixels per logical unit of the window: the fraction the compositor announced when the window can render at it, else the integer buffer scale.</summary>
    internal double ScaleFactor => UsesViewport ? WaylandFractionalScale.ToFactor(_preferredFractionalScale) : Scale;

    /// <summary>Gets the width of the buffer of the window in pixels.</summary>
    internal int PixelWidth => UsesViewport ? WaylandFractionalScale.BufferLength(Width, _preferredFractionalScale) : Width * Scale;

    /// <summary>Gets the height of the buffer of the window in pixels.</summary>
    internal int PixelHeight => UsesViewport ? WaylandFractionalScale.BufferLength(Height, _preferredFractionalScale) : Height * Scale;

    /// <summary>Gets the buffer scale the surface needs: one while a viewport maps the buffer, else the integer scale.</summary>
    private int BufferScale => UsesViewport ? 1 : Scale;

    /// <summary>Asks the compositor for the preferred scale of the surface, when it offers the protocol, and gives the surface a viewport.</summary>
    private void AttachFractionalScale()
    {
        if (_client.GetFractionalScaleManager() is not { } manager)
        {
            return;
        }

        _viewport = _client.GetViewporter()?.GetViewport(_surface);
        _fractionalScale = manager.GetFractionalScale(_surface);
        _fractionalScale.PreferredScaleChanged = OnFractionalScaleChanged;
    }

    /// <summary>Takes a scale the compositor announced and tells the listeners of the system metrics.</summary>
    /// <param name="scale">The scale in 1/120.</param>
    private void OnFractionalScaleChanged(uint scale)
    {
        if (scale == 0 || scale == _preferredFractionalScale)
        {
            return;
        }

        _preferredFractionalScale = scale;
        _client.SystemScale = WaylandFractionalScale.ToFactor(scale);
        _client.NotifyMetricsChanged();
    }

    /// <summary>Gives the surface the buffer scale and the viewport destination of the current scale; they apply with the next commit.</summary>
    private void ApplyScale()
    {
        var bufferScale = BufferScale;
        if (_committedScale != bufferScale)
        {
            _surface.SetBufferScale(bufferScale);
            _committedScale = bufferScale;
        }

        if (_viewport is not { } viewport)
        {
            return;
        }

        (int Width, int Height) destination = UsesViewport ? (Width, Height) : default;
        if (_committedDestination == destination)
        {
            return;
        }

        if (destination == default)
        {
            viewport.SetDestination(WaylandSubsurfaceGeometry.Unset, WaylandSubsurfaceGeometry.Unset);
        }
        else
        {
            viewport.SetDestination(destination.Width, destination.Height);
        }

        _committedDestination = destination;
    }

    /// <summary>Destroys the scale object and the viewport of the surface.</summary>
    private void DestroyFractionalScale()
    {
        _fractionalScale?.Destroy();
        _fractionalScale = null;
        _viewport?.Destroy();
        _viewport = null;
    }
}
