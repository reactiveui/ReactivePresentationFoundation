// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeNodeOperations.cs.
namespace MS.Internal.Ink;

/// <summary>Describes how a walk along the contour of two nodes ended.</summary>
internal enum WalkStatus
{
    /// <summary>The walk reached the end of the side without a decision.</summary>
    Completed,

    /// <summary>The segment hits an edge of the contour.</summary>
    Hit,

    /// <summary>The segment lies outside the area.</summary>
    Outside,
}
