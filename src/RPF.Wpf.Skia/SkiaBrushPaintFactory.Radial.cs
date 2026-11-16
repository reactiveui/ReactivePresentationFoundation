// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Composes elliptical and focal radial gradients.</summary>
internal static partial class SkiaBrushPaintFactory
{
    /// <summary>Creates a radial shader in a unit circle and maps it to the painted ellipse.</summary>
    /// <param name="brush">The radial paint resource.</param>
    /// <param name="bounds">The painted content bounds.</param>
    /// <returns>The owned native paint.</returns>
    private static SKPaint CreateRadialGradient(RadialGradientBrush brush, Rect bounds)
    {
        var stops = ClipStops(SnapshotStops(brush), brush.ColorInterpolationMode);
        if (stops.Length == 0)
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        var center = MapPoint(brush.Center, brush.MappingMode, bounds);
        var origin = MapPoint(brush.GradientOrigin, brush.MappingMode, bounds);
        var relative = brush.MappingMode == BrushMappingMode.RelativeToBoundingBox;
        var radiusX = Math.Abs(brush.RadiusX * (relative ? bounds.Width : 1));
        var radiusY = Math.Abs(brush.RadiusY * (relative ? bounds.Height : 1));
        if (stops.Length == 1 || radiusX == 0 || radiusY == 0)
        {
            return CreateSolid(stops[^1].Color, brush.Opacity);
        }

        if (!IsFiniteEllipse(center, origin, radiusX, radiusY))
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        var ellipse = new SKMatrix
        {
            ScaleX = (float)radiusX,
            ScaleY = (float)radiusY,
            TransX = center.X,
            TransY = center.Y,
            Persp2 = 1,
        };
        var focal = new SKPoint((float)((origin.X - center.X) / radiusX), (float)((origin.Y - center.Y) / radiusY));
        var (colors, positions) = ShaderStops(brush, stops);
        using var shader = SKShader.CreateTwoPointConicalGradient(focal, 0, new(0, 0), 1, colors, positions, TileMode(brush.SpreadMethod));
        using var transformed = shader.WithLocalMatrix(SKMatrix.Concat(BrushMatrix(brush, bounds), ellipse));
        return new()
        {
            Color = SKColors.White,
            IsAntialias = SkiaHintState.Antialias,
            Shader = transformed,
        };
    }

    /// <summary>Checks coordinates before conversion to the native float-based shader.</summary>
    /// <param name="center">The ellipse center.</param>
    /// <param name="origin">The focal origin.</param>
    /// <param name="radiusX">The horizontal radius.</param>
    /// <param name="radiusY">The vertical radius.</param>
    /// <returns>Whether native shader coefficients are finite.</returns>
    private static bool IsFiniteEllipse(SKPoint center, SKPoint origin, double radiusX, double radiusY) =>
        float.IsFinite((float)radiusX) && float.IsFinite((float)radiusY) && float.IsFinite(center.X) && float.IsFinite(center.Y) &&
        float.IsFinite(origin.X) && float.IsFinite(origin.Y);
}
