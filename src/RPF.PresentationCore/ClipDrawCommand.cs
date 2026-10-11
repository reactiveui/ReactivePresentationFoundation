// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Pushes a rectangular or rectangle-geometry clip.</summary>
/// <param name="Rect">The clip rectangle captured for the rectangle overload.</param>
/// <param name="Geometry">The optional live geometry supplied through the WPF-compatible overload.</param>
public sealed record ClipDrawCommand(Rect Rect, Geometry? Geometry = null) : DrawCommand
{
    /// <summary>Gets the current clip bounds.</summary>
    public Rect CurrentRect => Geometry?.Bounds ?? Rect;

    /// <summary>Gets the current horizontal corner radius.</summary>
    public double CurrentRadiusX => Geometry is RectangleGeometry rectangle ? rectangle.RadiusX : 0;

    /// <summary>Gets the current vertical corner radius.</summary>
    public double CurrentRadiusY => Geometry is RectangleGeometry rectangle ? rectangle.RadiusY : 0;

    /// <summary>Gets whether the live clip has elliptical rather than rectangular shape.</summary>
    public bool IsEllipse => Geometry is EllipseGeometry;
}
