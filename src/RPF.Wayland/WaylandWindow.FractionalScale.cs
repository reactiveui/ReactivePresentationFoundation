// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Reads the scale the compositor prefers for the window as a fraction (wp_fractional_scale_v1).</summary>
internal sealed partial class WaylandWindow
{
    /// <summary>The scale object of the surface, or null when the compositor offers none.</summary>
    private WpFractionalScaleV1? _fractionalScale;

    /// <summary>The scale the compositor prefers, in 1/120, or zero before it told.</summary>
    private uint _preferredFractionalScale;

    /// <summary>Gets the scale the compositor prefers for the window: the fraction it announced, else the integer buffer scale.</summary>
    internal double FractionalScale => _preferredFractionalScale == 0 ? Scale : (double)_preferredFractionalScale / WpFractionalScaleV1.Denominator;

    /// <summary>Asks the compositor for the preferred scale of the surface, when it offers the protocol.</summary>
    private void AttachFractionalScale()
    {
        if (_client.GetFractionalScaleManager() is not { } manager)
        {
            return;
        }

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
        _client.NotifyMetricsChanged();
    }

    /// <summary>Destroys the scale object of the surface.</summary>
    private void DestroyFractionalScale()
    {
        _fractionalScale?.Destroy();
        _fractionalScale = null;
    }
}
