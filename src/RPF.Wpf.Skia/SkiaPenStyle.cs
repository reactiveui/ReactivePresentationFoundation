// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Gives a Skia stroke paint the thickness, cap, join and miter limit of a WPF pen, as the hit testing of strokes sees them.</summary>
internal static class SkiaPenStyle
{
    /// <summary>Tells whether Skia cannot draw a pen with its own stroke, so that the outline of the widened geometry is filled instead.</summary>
    /// <param name="pen">The pen.</param>
    /// <returns>True for a dashed pen, a pen with a triangle cap, and a pen whose start and end caps differ.</returns>
    /// <remarks>
    /// Skia has one cap for a paint and no triangle cap. The widening of the geometry is what stroke hit testing uses, so filling it draws
    /// exactly the stroke that is hit tested, with the caps, joins and dashes of the pen.
    /// </remarks>
    internal static bool RequiresWidening(Pen pen) =>
        pen.DashStyle is { Dashes.Count: > 0 }
        || pen.StartLineCap == PenLineCap.Triangle
        || pen.EndLineCap == PenLineCap.Triangle
        || pen.StartLineCap != pen.EndLineCap;

    /// <summary>Applies a pen to a paint that strokes.</summary>
    /// <param name="paint">The paint.</param>
    /// <param name="pen">The pen, for which <see cref="RequiresWidening"/> is false.</param>
    internal static void Apply(SKPaint paint, Pen pen)
    {
        paint.StrokeWidth = (float)pen.Thickness;
        paint.StrokeJoin = pen.LineJoin switch
        {
            PenLineJoin.Round => SKStrokeJoin.Round,
            PenLineJoin.Bevel => SKStrokeJoin.Bevel,
            _ => SKStrokeJoin.Miter,
        };
        paint.StrokeMiter = (float)Math.Max(1, pen.MiterLimit);
        paint.StrokeCap = pen.StartLineCap switch
        {
            PenLineCap.Round => SKStrokeCap.Round,
            PenLineCap.Square => SKStrokeCap.Square,
            _ => SKStrokeCap.Butt,
        };
    }
}
