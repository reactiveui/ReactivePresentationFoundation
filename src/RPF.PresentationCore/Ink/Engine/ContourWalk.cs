// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeNodeOperations.cs.
using System.Windows;

namespace MS.Internal.Ink;

/// <summary>Holds the segment that is tested against the contour of two nodes, with the vertex and the index that the walk along the contour has reached.</summary>
internal record struct ContourWalk
{
    /// <summary>Initializes a new instance of the <see cref="ContourWalk"/> struct.</summary>
    /// <param name="hitBegin">The start of the segment.</param>
    /// <param name="hitEnd">The end of the segment.</param>
    internal ContourWalk(Vector hitBegin, Vector hitEnd)
    {
        HitBegin = hitBegin;
        HitEnd = hitEnd;
        Vertex = default;
        Index = 0;
        Result = HitResult.Right;
        LastResult = HitResult.Right;
    }

    /// <summary>Gets or sets the start of the segment.</summary>
    internal Vector HitBegin { get; set; }

    /// <summary>Gets or sets the end of the segment.</summary>
    internal Vector HitEnd { get; set; }

    /// <summary>Gets or sets the vertex that the walk has reached.</summary>
    internal Vector Vertex { get; set; }

    /// <summary>Gets or sets the index of the vertex that the walk has reached.</summary>
    internal int Index { get; set; }

    /// <summary>Gets or sets the position of the segment about the last edge.</summary>
    internal HitResult Result { get; set; }

    /// <summary>Gets or sets the position of the segment about the edge before the last.</summary>
    internal HitResult LastResult { get; set; }
}
