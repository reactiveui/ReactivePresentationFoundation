// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Translates logical window limits to the integer xdg-toplevel state.</summary>
internal sealed class WaylandSizeConstraints
{
    /// <summary>The limits last committed, or null before the first update.</summary>
    private (int MinWidth, int MinHeight, int MaxWidth, int MaxHeight)? _committed;

    /// <summary>Constrains an existing logical width to the committed limits.</summary>
    /// <param name="width">The existing width.</param>
    /// <returns>The bounded width.</returns>
    internal int ConstrainWidth(int width) => _committed is { } limits
        ? Math.Clamp(width, limits.MinWidth, limits.MaxWidth == 0 ? int.MaxValue : limits.MaxWidth)
        : width;

    /// <summary>Constrains an existing logical height to the committed limits.</summary>
    /// <param name="height">The existing height.</param>
    /// <returns>The bounded height.</returns>
    internal int ConstrainHeight(int height) => _committed is { } limits
        ? Math.Clamp(height, limits.MinHeight, limits.MaxHeight == 0 ? int.MaxValue : limits.MaxHeight)
        : height;

    /// <summary>Sets both pending limits and commits them together.</summary>
    /// <param name="toplevel">The top-level role.</param>
    /// <param name="surface">Its underlying surface.</param>
    /// <param name="minWidth">Minimum width in logical units.</param>
    /// <param name="minHeight">Minimum height in logical units.</param>
    /// <param name="maxWidth">Maximum width in logical units, or positive infinity.</param>
    /// <param name="maxHeight">Maximum height in logical units, or positive infinity.</param>
    /// <returns>Whether a commit was sent.</returns>
    internal bool Apply(XdgToplevel toplevel, WlSurface surface, double minWidth, double minHeight, double maxWidth, double maxHeight)
    {
        var minimumWidth = Minimum(minWidth);
        var minimumHeight = Minimum(minHeight);
        var limits = (minimumWidth, minimumHeight, Maximum(maxWidth, minimumWidth), Maximum(maxHeight, minimumHeight));
        if (_committed == limits)
        {
            return false;
        }

        toplevel.SetMinSize(limits.minimumWidth, limits.minimumHeight);
        toplevel.SetMaxSize(limits.Item3, limits.Item4);
        surface.Commit();
        _committed = limits;
        return true;
    }

    /// <summary>Sends the limits that were committed last again, which removes a fixed size.</summary>
    /// <param name="toplevel">The top-level role.</param>
    /// <param name="surface">Its underlying surface.</param>
    internal void Resend(XdgToplevel toplevel, WlSurface surface)
    {
        var limits = _committed ?? default;
        toplevel.SetMinSize(limits.MinWidth, limits.MinHeight);
        toplevel.SetMaxSize(limits.MaxWidth, limits.MaxHeight);
        surface.Commit();
    }

    /// <summary>Rounds a minimum upward, with zero representing no minimum.</summary>
    /// <param name="value">The logical minimum.</param>
    /// <returns>The protocol minimum.</returns>
    private static int Minimum(double value) => double.IsNaN(value) || value <= 0 ? 0 : (int)Math.Min(int.MaxValue, Math.Ceiling(value));

    /// <summary>Rounds a finite maximum downward, keeping it positive and no smaller than its minimum.</summary>
    /// <param name="value">The logical maximum.</param>
    /// <param name="minimum">The protocol minimum for the same axis.</param>
    /// <returns>The protocol maximum, or zero when unbounded.</returns>
    private static int Maximum(double value, int minimum) => double.IsPositiveInfinity(value) || double.IsNaN(value)
        ? 0
        : Math.Max(Math.Max(1, minimum), (int)Math.Clamp(Math.Floor(value), 0, int.MaxValue));
}
