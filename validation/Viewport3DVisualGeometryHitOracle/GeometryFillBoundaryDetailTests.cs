// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks rectangle fill and drawing hit classifications at boundaries.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class GeometryFillBoundaryDetailTests
{
    /// <summary>Classifies two rectangles and the corresponding drawing geometry hit.</summary>
    /// <param name="targetX">The drawn rectangle's left coordinate.</param>
    /// <param name="targetY">The drawn rectangle's top coordinate.</param>
    /// <param name="size">The drawn rectangle's width and height.</param>
    /// <param name="queryX">The query rectangle's left coordinate.</param>
    /// <param name="queryY">The query rectangle's top coordinate.</param>
    /// <param name="expected">The target/query, query/target, path-query, and visual hit details.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1, 0, 1, 2, 0.25, "Intersects|Intersects|Intersects|Intersects")]
    [Arguments(0, 0, 5, 5, 1, "Empty|Empty|Empty|none")]
    [Arguments(0, 0, 1, 1, 0.25, "Intersects|Intersects|Intersects|Intersects")]
    [Arguments(10, 10, 1, 11, 10.25, "Intersects|Intersects|Intersects|Intersects")]
    [Arguments(-10, -10, 1, -9, -9.75, "Intersects|Intersects|Intersects|Intersects")]
    [Arguments(0, 0, 2, 2, 0.25, "Empty|Empty|Empty|none")]
    [Arguments(0, 0, 10, 10, 1, "Empty|Empty|Empty|none")]
    [Arguments(1, 0, 1, 2, -1, "Empty|Empty|Empty|none")]
    [Arguments(1, 0, 1, 2, 0, "Intersects|Intersects|Intersects|Intersects")]
    [Arguments(1, 0, 1, 2, 0.5, "Intersects|Intersects|Intersects|Intersects")]
    [Arguments(1, 0, 1, 2, 1, "Empty|Empty|Empty|none")]
    [Arguments(1, 0, 1, 2, 1.01, "Empty|Empty|Empty|none")]
    [Arguments(1, 0, 1, 0, 0.25, "Empty|Empty|Empty|none")]
    [Arguments(1, 0, 1, 1.25, -1, "Empty|Empty|Empty|none")]
    [Arguments(1, 0, 1, 1.25, 1, "Intersects|Intersects|Intersects|Intersects")]
    [Arguments(1, 0, 1, 2.000001, 0.25, "Empty|Empty|Empty|none")]
    [Arguments(1, 0, 1, 2.01, 0.25, "Empty|Empty|Empty|none")]
    [Arguments(1, 0, 1, 1.999999, 0.25, "Intersects|Intersects|Intersects|Intersects")]
    [Arguments(1, 0, 1, 1.99, 0.25, "Intersects|Intersects|Intersects|Intersects")]
    [Arguments(0, 0, 1.5, 1.5, 0.25, "Empty|Empty|Empty|none")]
    [Arguments(0, 0, 1.25, 1.25, 0.25, "Intersects|Intersects|Intersects|Intersects")]
    [Arguments(0, 0, 0.5, 0.5, 0.125, "Intersects|Intersects|Intersects|Intersects")]
    public async Task RectangleFillBoundaryClassifiesDirectAndVisualIntersection(
        double targetX,
        double targetY,
        double size,
        double queryX,
        double queryY,
        string expected)
    {
        var target = new RectangleGeometry(new Rect(targetX, targetY, size, size));
        var query = new RectangleGeometry(new Rect(queryX, queryY, 1, 1));
        var parameters = new GeometryHitTestParameters(query);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, target.Rect);
        }

        GeometryHitTestResult? hit = null;
        VisualTreeHelper.HitTest(
            visual,
            null,
            result =>
            {
                hit = (GeometryHitTestResult)result;
                return HitTestResultBehavior.Continue;
            },
            parameters);

        var pathDetail = target.FillContainsWithDetail(parameters.HitGeometry);
        var actual = $"{target.FillContainsWithDetail(query)}|{query.FillContainsWithDetail(target)}|{pathDetail}|{hit?.IntersectionDetail.ToString() ?? "none"}";
        await Assert.That(actual).IsEqualTo(expected);
    }
}
