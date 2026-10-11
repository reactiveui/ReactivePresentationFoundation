// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 GeometryHitTestParameters.cs.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Defines a geometry region for visual hit testing.</summary>
public class GeometryHitTestParameters : HitTestParameters
{
    /// <summary>The independent path snapshot.</summary>
    private readonly PathGeometry _hitGeometryInternal;

    /// <summary>The cached immutable public snapshot.</summary>
    private Geometry _hitGeometryCache;

    /// <summary>Initializes a new instance of the <see cref="GeometryHitTestParameters"/> class.</summary>
    /// <param name="geometry">The geometry defining the region.</param>
    public GeometryHitTestParameters(Geometry geometry)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        _hitGeometryInternal = PathGeometry.CreateFromGeometry(geometry);
        Transform transform = _hitGeometryInternal.Transform;
        var matrix = transform?.Value ?? Matrix.Identity;
        _hitGeometryInternal.Transform = new MatrixTransform(matrix);

        // The rectangle conversion emits either no figure or a single polyline for unrounded rectangles.
        RectangleQueryBounds = geometry is RectangleGeometry && matrix.IsIdentity && _hitGeometryInternal.Figures is [] or [{ Segments: [PolyLineSegment] }]
            ? _hitGeometryInternal.Bounds
            : null;
    }

    /// <summary>Gets a cached frozen copy of the geometry region.</summary>
    public Geometry HitGeometry => _hitGeometryCache ??= (Geometry)_hitGeometryInternal.GetAsFrozen();

    /// <summary>Gets the constructor-time path bounds for a supported rectangle query.</summary>
    internal Rect? RectangleQueryBounds { get; }
}
