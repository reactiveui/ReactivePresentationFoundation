// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shapes;

/// <summary>Draws an ellipse inscribed in the shape's rendered bounds.</summary>
public sealed class Ellipse : Shape
{
    /// <summary>Gets the ellipse inscribed in the rendered size.</summary>
    protected override Geometry DefiningGeometry => new EllipseGeometry(new Rect(0, 0, RenderSize.Width, RenderSize.Height));

    /// <summary>Uses explicit width and height, treating unset dimensions as zero.</summary>
    /// <returns>The explicit natural size.</returns>
    internal override Size GetGeometrySize() => new(double.IsNaN(Width) ? 0 : Width, double.IsNaN(Height) ? 0 : Height);
}
