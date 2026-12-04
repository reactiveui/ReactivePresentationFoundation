// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>The region calls that give a window a rounded shape. A test replaces them.</summary>
internal interface IWindowsRegionApi
{
    /// <summary>Creates a rectangular region.</summary>
    /// <param name="piece">The rectangle; its radius is ignored.</param>
    /// <returns>The region, or zero on failure.</returns>
    nint CreateRectRegion(WindowRegionPiece piece);

    /// <summary>Creates a region with rounded corners.</summary>
    /// <param name="piece">The rectangle and the radius of its corners.</param>
    /// <returns>The region, or zero on failure.</returns>
    nint CreateRoundRectRegion(WindowRegionPiece piece);

    /// <summary>Adds a region to another one.</summary>
    /// <param name="destination">The region that receives the union.</param>
    /// <param name="other">The region that is added.</param>
    /// <returns>Whether the union could be built.</returns>
    bool Union(nint destination, nint other);

    /// <summary>Sets the region of a window; the window owns the region afterwards when this succeeds.</summary>
    /// <param name="window">The window.</param>
    /// <param name="region">The region, or zero to remove the region of the window.</param>
    /// <param name="redraw">Whether the window is redrawn.</param>
    /// <returns>Whether the region was set.</returns>
    bool SetWindowRegion(nint window, nint region, bool redraw);

    /// <summary>Frees a region that no window owns.</summary>
    /// <param name="region">The region.</param>
    void DeleteRegion(nint region);
}
