// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeNodeData.cs.
using System.Windows;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Holds the position of a stroke node and the scale that its pressure gives the tip.</summary>
internal readonly record struct StrokeNodeData
{
    /// <summary>Initializes a new instance of the <see cref="StrokeNodeData"/> struct.</summary>
    /// <param name="position">The position of the node.</param>
    /// <param name="pressure">The scale that the pressure gives the tip.</param>
    internal StrokeNodeData(Point position, float pressure)
    {
        Position = position;
        PressureFactor = pressure;
    }

    /// <summary>Gets the data of no node.</summary>
    internal static StrokeNodeData Empty => default;

    /// <summary>Gets a value indicating whether the data belongs to no node.</summary>
    internal bool IsEmpty => DoubleUtil.AreClose(PressureFactor, 0);

    /// <summary>Gets the position of the node.</summary>
    internal Point Position { get; }

    /// <summary>Gets the scale that the pressure gives the tip.</summary>
    internal float PressureFactor { get; }
}

#nullable restore annotations
