// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/ContourSegment.cs.
using System.Windows;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Describes a straight segment or an arc of the contour of a node.</summary>
internal readonly record struct ContourSegment
{
    /// <summary>Initializes a new instance of the <see cref="ContourSegment"/> struct for a straight segment.</summary>
    /// <param name="begin">The start of the segment.</param>
    /// <param name="end">The end of the segment.</param>
    internal ContourSegment(Point begin, Point end)
    {
        Begin = begin;
        Vector = DoubleUtil.AreClose(begin, end) ? default : end - begin;
        Radius = default;
    }

    /// <summary>Initializes a new instance of the <see cref="ContourSegment"/> struct for an arc.</summary>
    /// <param name="begin">The start of the arc.</param>
    /// <param name="end">The end of the arc.</param>
    /// <param name="center">The centre of the arc.</param>
    internal ContourSegment(Point begin, Point end, Point center)
    {
        Begin = begin;
        Vector = end - begin;
        Radius = center - begin;
    }

    /// <summary>Gets a value indicating whether the segment is an arc.</summary>
    internal bool IsArc => Radius.X != 0 || Radius.Y != 0;

    /// <summary>Gets the start of the segment.</summary>
    internal Point Begin { get; }

    /// <summary>Gets the end of the segment.</summary>
    internal Point End => Begin + Vector;

    /// <summary>Gets the vector from the start to the end of the segment.</summary>
    internal Vector Vector { get; }

    /// <summary>Gets the vector from the start of an arc to its centre, which is zero for a straight segment.</summary>
    internal Vector Radius { get; }
}

#nullable restore annotations
