// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>
/// One rectangle of the window region, in device pixels relative to the top left corner of the window. A radius of zero is a plain rectangle; a rounded one
/// already has the extra pixel that the system needs on the bottom and the right edge.
/// </summary>
/// <param name="Left">The left edge.</param>
/// <param name="Top">The top edge.</param>
/// <param name="Right">The right edge, exclusive.</param>
/// <param name="Bottom">The bottom edge, exclusive.</param>
/// <param name="Radius">The width and the height of the ellipse of a corner; zero for no rounding.</param>
internal readonly record struct WindowRegionPiece(int Left, int Top, int Right, int Bottom, int Radius);
