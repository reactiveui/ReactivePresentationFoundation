// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeNodeOperations2.cs.
namespace MS.Internal.Ink;

/// <summary>Describes where a segment lies relative to another segment or to an area.</summary>
internal enum HitResult
{
    /// <summary>The segments intersect, or the segment touches the area.</summary>
    Hit,

    /// <summary>The segment lies on the left side of the other segment.</summary>
    Left,

    /// <summary>The segment lies on the right side of the other segment.</summary>
    Right,

    /// <summary>The segment lies in front of the other segment, beyond its end.</summary>
    InFront,

    /// <summary>The segment lies behind the other segment, before its start.</summary>
    Behind,
}
