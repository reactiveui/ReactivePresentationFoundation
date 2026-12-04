// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeNodeEnumerator.cs.
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Turns the stylus points of a stroke into nodes, which hold the position and the pressure scale of each point together with the previous point.</summary>
internal sealed class StrokeNodeIterator
{
    /// <summary>The slope of the scale that a stylus pressure of zero to one gives the tip.</summary>
    private const float PressureSlope = 1.5F;

    /// <summary>The scale of the tip at a pressure of zero.</summary>
    private const float PressureOffset = 0.25F;

    /// <summary>The scale of a tip whose size is not changed by pressure.</summary>
    private const float UnscaledPressure = 1.0F;

    /// <summary>Stores the operations of the shape of the tip.</summary>
    private readonly StrokeNodeOperations _operations;

    /// <summary>Stores whether the pressure of the points scales the tip.</summary>
    private readonly bool _usePressure;

    /// <summary>Stores the stylus points.</summary>
    private readonly StylusPointCollection _stylusPoints;

    /// <summary>Initializes a new instance of the <see cref="StrokeNodeIterator"/> class for a shape without points.</summary>
    /// <param name="nodeShape">The shape of the tip.</param>
    internal StrokeNodeIterator(StylusShape nodeShape)
        : this(null, StrokeNodeOperations.CreateInstance(nodeShape), false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StrokeNodeIterator"/> class.</summary>
    /// <param name="stylusPoints">The stylus points.</param>
    /// <param name="operations">The operations of the shape of the tip.</param>
    /// <param name="usePressure">Whether the pressure of the points scales the tip.</param>
    internal StrokeNodeIterator(StylusPointCollection stylusPoints, StrokeNodeOperations operations, bool usePressure)
    {
        ArgumentNullException.ThrowIfNull(operations);
        _stylusPoints = stylusPoints;
        _operations = operations;
        _usePressure = usePressure;
    }

    /// <summary>Gets the number of nodes.</summary>
    internal int Count => _stylusPoints?.Count ?? 0;

    /// <summary>Gets a node, which is connected to the node before it.</summary>
    /// <param name="index">The index of the node.</param>
    internal StrokeNode this[int index] => this[index, index == 0 ? -1 : index - 1];

    /// <summary>Gets a node, which is connected to a given node before it.</summary>
    /// <param name="index">The index of the node.</param>
    /// <param name="previousIndex">The index of the node before it, or minus one for none.</param>
    internal StrokeNode this[int index, int previousIndex]
    {
        get
        {
            if (_stylusPoints is null || index < 0 || index >= _stylusPoints.Count || previousIndex < -1 || previousIndex >= index)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            var nodeData = new StrokeNodeData((Point)_stylusPoints[index], GetPressureFactor(_stylusPoints[index]));
            var lastNodeData = StrokeNodeData.Empty;
            if (previousIndex != -1)
            {
                lastNodeData = new((Point)_stylusPoints[previousIndex], GetPressureFactor(_stylusPoints[previousIndex]));
            }

            return new(_operations, previousIndex + 1, nodeData, lastNodeData, isLastNode: index == _stylusPoints.Count - 1);
        }
    }

    /// <summary>Gets the nodes of a stroke, which follow the fitted curve when the attributes ask for it.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="drawingAttributes">The drawing attributes that give the tip its shape.</param>
    /// <returns>The iterator.</returns>
    internal static StrokeNodeIterator GetIterator(Stroke stroke, DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        ArgumentNullException.ThrowIfNull(drawingAttributes);
        return GetIterator(drawingAttributes.FitToCurve ? stroke.GetBezierStylusPoints() : stroke.StylusPoints, drawingAttributes);
    }

    /// <summary>Gets the nodes of stylus points.</summary>
    /// <param name="stylusPoints">The stylus points.</param>
    /// <param name="drawingAttributes">The drawing attributes that give the tip its shape.</param>
    /// <returns>The iterator.</returns>
    internal static StrokeNodeIterator GetIterator(StylusPointCollection stylusPoints, DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);
        ArgumentNullException.ThrowIfNull(drawingAttributes);
        return new(stylusPoints, StrokeNodeOperations.CreateInstance(drawingAttributes.StylusShape), !drawingAttributes.IgnorePressure);
    }

    /// <summary>Gets the nodes of a path that continues after the points of this iterator, starting at its last point.</summary>
    /// <param name="points">The points of the path.</param>
    /// <returns>The iterator.</returns>
    internal StrokeNodeIterator GetIteratorForNextSegment(Point[] points)
    {
        ArgumentNullException.ThrowIfNull(points);
        var newStylusPoints = new StylusPointCollection(points);
        if (_stylusPoints is { Count: > 0 })
        {
            newStylusPoints.Insert(0, _stylusPoints[^1]);
        }

        return new(newStylusPoints, _operations, _usePressure);
    }

    /// <summary>Gets the scale of the tip for the pressure of a stylus point.</summary>
    /// <param name="stylusPoint">The stylus point.</param>
    /// <returns>The scale, which is one when pressure is not used.</returns>
    private float GetPressureFactor(StylusPoint stylusPoint) =>
        _usePressure ? (PressureSlope * stylusPoint.PressureFactor) + PressureOffset : UnscaledPressure;
}

#nullable restore annotations
