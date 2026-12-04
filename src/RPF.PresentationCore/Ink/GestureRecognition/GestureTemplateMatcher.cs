// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Ink.GestureRecognition;

/// <summary>
/// Matches the shape of a stroke against the gesture templates. The stroke is resampled, turned by up to the rotation limit in steps, scaled to the unit square and compared
/// position by position with every path of every template; the error is the mean distance of the positions in units of the distance that is still accepted.
/// </summary>
internal static class GestureTemplateMatcher
{
    /// <summary>The number of positions of the path before it is turned.</summary>
    private const int DenseCount = 128;

    /// <summary>The number of steps of rotation to each side of the upright position.</summary>
    private const int RotationSteps = 4;

    /// <summary>The number of rotations: upright and the steps to both sides.</summary>
    private const int RotationCount = (RotationSteps * 2) + 1;

    /// <summary>The angle in radians of one step of rotation, which is five degrees.</summary>
    private const double RotationStep = 5 * Math.PI / 180;

    /// <summary>The mean distance in the unit square at which a match is at the limit.</summary>
    private const double LimitDistance = 0.16;

    /// <summary>The share by which the ideal range of the aspect of a template is narrower than its limits.</summary>
    private const double AspectMargin = 1.25;

    /// <summary>The gap between the ends of a closed shape, as a share of the diagonal, up to which it is closed.</summary>
    private const double ClosureIdeal = 0.18;

    /// <summary>The gap between the ends of a closed shape, as a share of the diagonal, at which it is no longer closed.</summary>
    private const double ClosureHard = 0.45;

    /// <summary>Matches a stroke against the templates.</summary>
    /// <param name="stroke">The stroke, or the joined strokes of a gesture of two strokes.</param>
    /// <param name="twoStrokes">Whether the stroke is made of two strokes, which limits the templates to the gestures that can have two.</param>
    /// <param name="candidates">Receives the gestures that match.</param>
    internal static void Evaluate(GestureStroke stroke, bool twoStrokes, List<GestureCandidate> candidates)
    {
        if (stroke.Diagonal <= 0)
        {
            return;
        }

        var aspect = stroke.Width / stroke.Height;
        var closure = GestureGeometry.RangeError(GestureGeometry.Distance(stroke.Start, stroke.End) / stroke.Diagonal, 0, ClosureIdeal, 0, ClosureHard);
        GesturePoint[][]? rotations = null;
        var templates = GestureTemplates.All;
        for (var index = 0; index < templates.Length; index++)
        {
            var template = templates[index];
            if (twoStrokes && !template.AllowsTwoStrokes)
            {
                continue;
            }

            var shapeError = GestureGeometry.RangeError(aspect, template.MinAspect * AspectMargin, template.MaxAspect / AspectMargin, template.MinAspect, template.MaxAspect);
            if (template.Closed)
            {
                shapeError = Math.Max(shapeError, closure);
            }

            if (shapeError > GestureCandidate.MaximumError)
            {
                continue;
            }

            rotations ??= Rotations(stroke);
            GestureCandidate.Add(candidates, template.Gesture, Math.Max(shapeError, BestDistance(rotations, template) / LimitDistance));
        }
    }

    /// <summary>Creates the normalized and resampled stroke for each step of rotation.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <returns>The positions of the stroke turned by each of the angles, upright in the middle.</returns>
    private static GesturePoint[][] Rotations(GestureStroke stroke)
    {
        var dense = stroke.Resample(DenseCount);
        var center = stroke.Center;
        var rotations = new GesturePoint[RotationCount][];
        for (var step = -RotationSteps; step <= RotationSteps; step++)
        {
            var angle = step * RotationStep;
            var cos = Math.Cos(angle);
            var sin = Math.Sin(angle);
            var turned = new GesturePoint[dense.Length];
            for (var index = 0; index < dense.Length; index++)
            {
                var dx = dense[index].X - center.X;
                var dy = dense[index].Y - center.Y;
                turned[index] = new(center.X + (cos * dx) - (sin * dy), center.Y + (sin * dx) + (cos * dy));
            }

            rotations[step + RotationSteps] = GestureStroke.Create(GestureTemplateBuilder.Normalize(turned)).Resample(GestureTemplateBuilder.SampleCount);
        }

        return rotations;
    }

    /// <summary>Finds the smallest mean distance between the turned strokes and the paths of a template.</summary>
    /// <param name="rotations">The turned strokes.</param>
    /// <param name="template">The template.</param>
    /// <returns>The mean distance in the unit square.</returns>
    private static double BestDistance(GesturePoint[][] rotations, GestureTemplate template)
    {
        var best = double.MaxValue;
        for (var variant = 0; variant < template.Variants.Length; variant++)
        {
            var path = template.Variants[variant];
            for (var rotation = 0; rotation < rotations.Length; rotation++)
            {
                best = Math.Min(best, MeanDistance(rotations[rotation], path, best));
            }
        }

        return best;
    }

    /// <summary>Measures the mean distance between the positions of two paths, giving up when it can no longer be below a bound.</summary>
    /// <param name="stroke">The positions of the stroke.</param>
    /// <param name="path">The positions of the template path, as many as those of the stroke.</param>
    /// <param name="bound">The mean distance above which the exact value does not matter.</param>
    /// <returns>The mean distance, or a value above the bound when it exceeds it.</returns>
    private static double MeanDistance(GesturePoint[] stroke, GesturePoint[] path, double bound)
    {
        var limit = bound * stroke.Length;
        var sum = 0.0;
        for (var index = 0; index < stroke.Length; index++)
        {
            sum += GestureGeometry.Distance(stroke[index], path[index]);
            if (sum >= limit)
            {
                return bound;
            }
        }

        return sum / stroke.Length;
    }
}
