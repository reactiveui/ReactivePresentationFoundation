// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/IncrementalHitTester.cs.
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Caches what the hit testers need of a stroke: the points it is drawn with, their weights, and how much of it was hit.</summary>
internal sealed class StrokeInfo
{
    /// <summary>The factor that turns a length into the share that each end of a segment receives.</summary>
    private const double HalfLength = 2.0;

    /// <summary>Stores the stroke the information is cached for.</summary>
    private Stroke _stroke;

    /// <summary>Stores the bounds of the stroke.</summary>
    private Rect _bounds;

    /// <summary>Stores the length of the stroke that was hit.</summary>
    private double _hitWeight;

    /// <summary>Stores the points the stroke is drawn with.</summary>
    private StylusPointCollection _stylusPoints;

    /// <summary>Stores the total weight of the stroke.</summary>
    private double _totalWeight;

    /// <summary>Stores whether the total weight is current.</summary>
    private bool _totalWeightCached;

    /// <summary>Initializes a new instance of the <see cref="StrokeInfo"/> class.</summary>
    /// <param name="stroke">The stroke to follow.</param>
    internal StrokeInfo(Stroke stroke)
    {
        _stroke = stroke;
        _bounds = stroke.GetBounds();
        _stroke.DrawingAttributesChanged += OnStrokeDrawingAttributesChanged;
        _stroke.StylusPointsReplaced += OnStylusPointsReplaced;
        _stroke.StylusPoints.Changed += OnStylusPointsChanged;
        _stroke.DrawingAttributesReplaced += OnDrawingAttributesReplaced;
    }

    /// <summary>Gets the stroke the information is cached for.</summary>
    internal Stroke Stroke => _stroke;

    /// <summary>Gets the bounds of the stroke.</summary>
    internal Rect StrokeBounds => _bounds;

    /// <summary>Gets or sets a value indicating whether the information has to be rebuilt.</summary>
    internal bool IsDirty { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the stroke is hit.</summary>
    internal bool IsHit { get; set; }

    /// <summary>Gets the points the stroke is drawn with, which are the fitted curve when the stroke is fitted to a curve.</summary>
    internal StylusPointCollection StylusPoints
    {
        get
        {
            _stylusPoints ??= _stroke.DrawingAttributes.FitToCurve ? _stroke.GetBezierStylusPoints() : _stroke.StylusPoints;
            return _stylusPoints;
        }
    }

    /// <summary>Gets or sets the length of the stroke that was hit, which stays between zero and the total weight.</summary>
    internal double HitWeight
    {
        get => _hitWeight;
        set
        {
            if (DoubleUtil.GreaterThan(value, TotalWeight))
            {
                _hitWeight = TotalWeight;
            }
            else if (DoubleUtil.LessThan(value, 0))
            {
                _hitWeight = 0;
            }
            else
            {
                _hitWeight = value;
            }
        }
    }

    /// <summary>Gets the total weight of the stroke, which is the sum of the weights of its points.</summary>
    internal double TotalWeight
    {
        get
        {
            if (_totalWeightCached)
            {
                return _totalWeight;
            }

            _totalWeight = 0;
            for (var i = 0; i < StylusPoints.Count; i++)
            {
                _totalWeight += GetPointWeight(i);
            }

            _totalWeightCached = true;
            return _totalWeight;
        }
    }

    /// <summary>Gets the weight of a point, which is half the length of the segments on both sides, and half the diagonal of the tip at the ends of the stroke.</summary>
    /// <param name="index">The index of the point.</param>
    /// <returns>The weight.</returns>
    internal double GetPointWeight(int index)
    {
        var points = StylusPoints;
        var attributes = _stroke.DrawingAttributes;
        var tipLength = Math.Sqrt((attributes.Width * attributes.Width) + (attributes.Height * attributes.Height)) / HalfLength;
        var weight = index == 0 ? tipLength : SegmentLength(points[index - 1], points[index]) / HalfLength;
        weight += index == points.Count - 1 ? tipLength : SegmentLength(points[index], points[index + 1]) / HalfLength;
        return weight;
    }

    /// <summary>Stops following the stroke.</summary>
    internal void Detach()
    {
        if (_stroke is null)
        {
            return;
        }

        _stroke.DrawingAttributesChanged -= OnStrokeDrawingAttributesChanged;
        _stroke.StylusPointsReplaced -= OnStylusPointsReplaced;
        _stroke.StylusPoints.Changed -= OnStylusPointsChanged;
        _stroke.DrawingAttributesReplaced -= OnDrawingAttributesReplaced;
        _stroke = null;
    }

    /// <summary>Gets the length of the segment between two stylus points.</summary>
    /// <param name="first">The first point.</param>
    /// <param name="second">The second point.</param>
    /// <returns>The length.</returns>
    private static double SegmentLength(StylusPoint first, StylusPoint second) =>
        Math.Sqrt((new Point(second.X, second.Y) - new Point(first.X, first.Y)).LengthSquared);

    /// <summary>Rebuilds the information when the points of the stroke change.</summary>
    /// <param name="sender">The stylus points.</param>
    /// <param name="args">The event data.</param>
    private void OnStylusPointsChanged(object sender, EventArgs args) => Invalidate();

    /// <summary>Rebuilds the information when the points of the stroke are replaced.</summary>
    /// <param name="sender">The stroke.</param>
    /// <param name="args">The event data.</param>
    private void OnStylusPointsReplaced(object sender, StylusPointsReplacedEventArgs args) => Invalidate();

    /// <summary>Rebuilds the information when a drawing attribute that affects the geometry changes.</summary>
    /// <param name="sender">The stroke.</param>
    /// <param name="args">The event data.</param>
    private void OnStrokeDrawingAttributesChanged(object sender, PropertyDataChangedEventArgs args)
    {
        if (!DrawingAttributes.IsGeometricalDaGuid(args.PropertyGuid))
        {
            return;
        }

        Invalidate();
    }

    /// <summary>Rebuilds the information when the drawing attributes are replaced by ones that give another geometry.</summary>
    /// <param name="sender">The stroke.</param>
    /// <param name="args">The event data.</param>
    private void OnDrawingAttributesReplaced(object sender, DrawingAttributesReplacedEventArgs args)
    {
        if (DrawingAttributes.GeometricallyEqual(args.NewDrawingAttributes, args.PreviousDrawingAttributes))
        {
            return;
        }

        Invalidate();
    }

    /// <summary>Discards what was calculated from the stroke.</summary>
    private void Invalidate()
    {
        _totalWeightCached = false;
        _stylusPoints = null;
        _hitWeight = 0;
        IsDirty = true;
        _bounds = _stroke.GetBounds();
    }
}

#nullable restore annotations
