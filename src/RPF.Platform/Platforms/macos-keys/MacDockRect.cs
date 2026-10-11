// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>A rectangle in the coordinates of a dock tile view: the origin is the bottom left corner and y grows upward.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The bottom edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
internal readonly record struct MacDockRect(double X, double Y, double Width, double Height)
{
    /// <summary>Gets the right edge.</summary>
    internal double Right => X + Width;

    /// <summary>Gets the top edge.</summary>
    internal double Top => Y + Height;
}
