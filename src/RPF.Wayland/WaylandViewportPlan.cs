// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>The viewport of a subsurface that shows a part of its buffer.</summary>
/// <param name="SourceX">The left edge of the shown part of the buffer in surface units.</param>
/// <param name="SourceY">The top edge of the shown part of the buffer in surface units.</param>
/// <param name="SourceWidth">The width of the shown part of the buffer in surface units.</param>
/// <param name="SourceHeight">The height of the shown part of the buffer in surface units.</param>
/// <param name="DestinationWidth">The width the subsurface takes in surface units.</param>
/// <param name="DestinationHeight">The height the subsurface takes in surface units.</param>
/// <param name="OffsetX">The distance of the shown part from the left edge of the bounds in surface units.</param>
/// <param name="OffsetY">The distance of the shown part from the top edge of the bounds in surface units.</param>
/// <param name="IsIdentity">Whether the buffer is shown whole at its own size, so no viewport is needed.</param>
internal readonly record struct WaylandViewportPlan(
    double SourceX,
    double SourceY,
    double SourceWidth,
    double SourceHeight,
    int DestinationWidth,
    int DestinationHeight,
    int OffsetX,
    int OffsetY,
    bool IsIdentity);
