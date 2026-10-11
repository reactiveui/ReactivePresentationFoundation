// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/StrokeCollection2.cs.
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal.Ink;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Represents a collection of strokes, with the part that hit tests, erases, clips and draws them.</summary>
public partial class StrokeCollection
{
    /// <summary>The percentage that covers the whole of a stroke.</summary>
    private const int MaximumPercentage = 100;

    /// <summary>The number of vertices a lasso needs to enclose an area.</summary>
    private const int MinimumLassoPoints = 3;

    /// <summary>The size of the square tip that tests a single point.</summary>
    private const double TapHitPointSize = 1.0;

    /// <summary>The message of the exception that reports a diameter that is out of range.</summary>
    private const string InvalidDiameterMessage = "The diameter is out of range.";

    /// <summary>Gets the bounds that the strokes cover.</summary>
    /// <returns>The bounds, or <see cref="Rect.Empty"/> when there are no strokes.</returns>
    public Rect GetBounds()
    {
        var bounds = Rect.Empty;
        foreach (var stroke in this)
        {
            bounds.Union(stroke.GetBounds());
        }

        return bounds;
    }

    /// <summary>Gets the strokes that a point touches.</summary>
    /// <param name="point">The point to test.</param>
    /// <returns>The strokes that are hit.</returns>
    public StrokeCollection HitTest(Point point) => PointHitTest(point, new RectangleStylusShape(TapHitPointSize, TapHitPointSize));

    /// <summary>Gets the strokes that a circle around a point touches.</summary>
    /// <param name="point">The centre of the circle.</param>
    /// <param name="diameter">The diameter of the circle.</param>
    /// <returns>The strokes that are hit.</returns>
    public StrokeCollection HitTest(Point point, double diameter)
    {
        if (double.IsNaN(diameter) || diameter < DrawingAttributes.MinWidth || diameter > DrawingAttributes.MaxWidth)
        {
            throw new ArgumentOutOfRangeException(nameof(diameter), InvalidDiameterMessage);
        }

        return PointHitTest(point, new EllipseStylusShape(diameter, diameter));
    }

    /// <summary>Gets the strokes that have at least a percentage of their length inside a lasso.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    /// <param name="percentageWithinLasso">The percentage of the stroke that must be inside the lasso, from zero to 100.</param>
    /// <returns>The strokes that are hit.</returns>
    public StrokeCollection HitTest(IEnumerable<Point> lassoPoints, int percentageWithinLasso)
    {
        ArgumentNullException.ThrowIfNull(lassoPoints);
        if (percentageWithinLasso is < 0 or > MaximumPercentage)
        {
            throw new ArgumentOutOfRangeException(nameof(percentageWithinLasso));
        }

        var lassoed = new StrokeCollection();
        if (IEnumerablePointHelper.GetCount(lassoPoints) < MinimumLassoPoints)
        {
            return lassoed;
        }

        var lasso = new SingleLoopLasso();
        lasso.AddPoints(lassoPoints);
        foreach (var stroke in this)
        {
            if (percentageWithinLasso == 0 || IsLassoed(stroke, lasso, percentageWithinLasso))
            {
                lassoed.Add(stroke);
            }
        }

        return lassoed;
    }

    /// <summary>Gets the strokes that have at least a percentage of their length inside bounds.</summary>
    /// <param name="bounds">The bounds to test.</param>
    /// <param name="percentageWithinBounds">The percentage of the stroke that must be within the bounds, from zero to 100.</param>
    /// <returns>The strokes that are hit.</returns>
    public StrokeCollection HitTest(Rect bounds, int percentageWithinBounds)
    {
        if (percentageWithinBounds is < 0 or > MaximumPercentage)
        {
            throw new ArgumentOutOfRangeException(nameof(percentageWithinBounds));
        }

        var hits = new StrokeCollection();
        if (bounds.IsEmpty)
        {
            return hits;
        }

        foreach (var stroke in this)
        {
            if (stroke.HitTest(bounds, percentageWithinBounds))
            {
                hits.Add(stroke);
            }
        }

        return hits;
    }

    /// <summary>Gets the strokes that an eraser with a shape touches while it follows a path.</summary>
    /// <param name="path">The path of the eraser.</param>
    /// <param name="stylusShape">The shape of the eraser.</param>
    /// <returns>The strokes that are hit.</returns>
    public StrokeCollection HitTest(IEnumerable<Point> path, StylusShape stylusShape)
    {
        ArgumentNullException.ThrowIfNull(stylusShape);
        ArgumentNullException.ThrowIfNull(path);
        var hits = new StrokeCollection();
        if (IEnumerablePointHelper.GetCount(path) == 0)
        {
            return hits;
        }

        var erasingStroke = new ErasingStroke(stylusShape, path);
        var erasingBounds = erasingStroke.Bounds;
        if (erasingBounds.IsEmpty)
        {
            return hits;
        }

        foreach (var stroke in this)
        {
            if (erasingBounds.IntersectsWith(stroke.GetBounds())
                && erasingStroke.HitTest(StrokeNodeIterator.GetIterator(stroke, stroke.DrawingAttributes)))
            {
                hits.Add(stroke);
            }
        }

        return hits;
    }

    /// <summary>Draws the strokes, with the highlighters of each color drawn together below the solid strokes.</summary>
    /// <param name="context">The drawing context to draw into.</param>
    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var solidStrokes = new List<Stroke>();
        var highlighters = new Dictionary<Color, List<Stroke>>();
        foreach (var stroke in this)
        {
            if (!stroke.DrawingAttributes.IsHighlighter)
            {
                solidStrokes.Add(stroke);
                continue;
            }

            var color = StrokeRenderer.GetHighlighterColor(stroke.DrawingAttributes.Color);
            ref var strokes = ref CollectionsMarshal.GetValueRefOrAddDefault(highlighters, color, out _);
            strokes ??= [];
            strokes.Add(stroke);
        }

        foreach (var strokes in highlighters.Values)
        {
            DrawHighlighters(context, strokes);
        }

        foreach (var stroke in solidStrokes)
        {
            stroke.DrawInternal(context, stroke.DrawingAttributes, drawAsHollow: false);
        }
    }

    /// <summary>Gets an object that tests which strokes an eraser touches as it moves.</summary>
    /// <param name="eraserShape">The shape of the eraser.</param>
    /// <returns>The hit tester.</returns>
    public IncrementalStrokeHitTester GetIncrementalStrokeHitTester(StylusShape eraserShape)
    {
        ArgumentNullException.ThrowIfNull(eraserShape);
        return new(this, eraserShape);
    }

    /// <summary>Gets an object that tests which strokes a lasso encloses as it grows.</summary>
    /// <param name="percentageWithinLasso">The percentage of a stroke that must be inside the lasso, from zero to 100.</param>
    /// <returns>The hit tester.</returns>
    public IncrementalLassoHitTester GetIncrementalLassoHitTester(int percentageWithinLasso)
    {
        if (percentageWithinLasso is < 0 or > MaximumPercentage)
        {
            throw new ArgumentOutOfRangeException(nameof(percentageWithinLasso));
        }

        return new(this, percentageWithinLasso);
    }

    /// <summary>Draws strokes that share a highlighter color with one opacity, so that they do not darken where they overlap.</summary>
    /// <param name="context">The drawing context to draw into.</param>
    /// <param name="strokes">The strokes of one color.</param>
    private static void DrawHighlighters(DrawingContext context, List<Stroke> strokes)
    {
        context.PushOpacity(StrokeRenderer.HighlighterOpacity);
        try
        {
            foreach (var stroke in strokes)
            {
                stroke.DrawInternal(context, StrokeRenderer.GetHighlighterAttributes(stroke, stroke.DrawingAttributes), drawAsHollow: false);
            }
        }
        finally
        {
            context.Pop();
        }
    }

    /// <summary>Reports whether a stroke has at least a percentage of its length inside a lasso.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="lasso">The lasso.</param>
    /// <param name="percentage">The percentage of the stroke that must be inside, from one to 100.</param>
    /// <returns>Whether the stroke is hit.</returns>
    private static bool IsLassoed(Stroke stroke, Lasso lasso, int percentage)
    {
        var info = new StrokeInfo(stroke);
        try
        {
            var points = info.StylusPoints;
            var target = (info.TotalWeight * percentage / MaximumPercentage) - Stroke.PercentageTolerance;
            for (var i = 0; i < points.Count; i++)
            {
                if (!lasso.Contains(new(points[i].X, points[i].Y)))
                {
                    continue;
                }

                target -= info.GetPointWeight(i);
                if (DoubleUtil.LessThanOrClose(target, 0))
                {
                    return true;
                }
            }

            return false;
        }
        finally
        {
            info.Detach();
        }
    }

    /// <summary>Gets the strokes that a tip at a point touches.</summary>
    /// <param name="point">The point.</param>
    /// <param name="shape">The shape of the tip.</param>
    /// <returns>The strokes that are hit.</returns>
    private StrokeCollection PointHitTest(Point point, StylusShape shape)
    {
        var hits = new StrokeCollection();
        foreach (var stroke in this)
        {
            if (stroke.HitTest([point], shape))
            {
                hits.Add(stroke);
            }
        }

        return hits;
    }
}

#nullable restore annotations
