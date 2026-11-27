// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform;

/// <summary>Tells a host which part of a window with a <see cref="WindowChrome"/> a point belongs to, so that the host can answer the non-client hit test of the system.</summary>
internal interface INativeChromeHitTester
{
    /// <summary>Tells whether an element at a point takes the point out of the frame, over the caption buttons.</summary>
    /// <param name="position">The point in device-independent units, relative to the top left corner of the window.</param>
    /// <returns>Whether an element decides.</returns>
    bool ElementDecides(Point position);

    /// <summary>Finds the part of the window that a point belongs to.</summary>
    /// <param name="position">The point in device-independent units, relative to the top left corner of the window.</param>
    /// <param name="direction">Receives the direction when the point is on a resize border.</param>
    /// <returns>The region.</returns>
    WindowChromeRegion HitTest(Point position, out ResizeGripDirection direction);
}
