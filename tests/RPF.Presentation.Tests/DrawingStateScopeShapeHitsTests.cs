// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks transformed shape hits independently of enclosing bounds.</summary>
public sealed class DrawingStateScopeShapeHitsTests
{
    /// <summary>The ellipse horizontal radius.</summary>
    private const double RadiusX = 10;

    /// <summary>The ellipse vertical radius.</summary>
    private const double RadiusY = 4;

    /// <summary>The matrix translation.</summary>
    private const double Offset = 20;

    /// <summary>The rotated enclosing-box corner outside the ellipse.</summary>
    private static readonly Point RotatedCorner = new(Offset + RadiusY - 1, Offset + RadiusX - 1);

    /// <summary>The sheared enclosing-box corner outside the ellipse.</summary>
    private static readonly Point ShearedCorner = new(Offset + RadiusX + RadiusY - 1, Offset + RadiusY - 1);

    /// <summary>Rotation and shear preserve elliptical hit semantics.</summary>
    /// <param name="rotated">Whether to rotate rather than shear.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AffineEllipseRejectsEmptyEnclosingCorners(bool rotated)
    {
        var matrix = rotated ? new Matrix(0, 1, -1, 0, Offset, Offset) : new Matrix(1, 0, 1, 1, Offset, Offset);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(new MatrixTransform(matrix));
            context.DrawEllipse(Brushes.Red, null, default, RadiusX, RadiusY);
        }

        var corner = rotated ? RotatedCorner : ShearedCorner;
        await Assert.That(visual.ContentBounds.Contains(corner)).IsTrue();
        await Assert.That(VisualTreeHelper.HitTest(visual, corner)).IsNull();
        await Assert.That(VisualTreeHelper.HitTest(visual, new(Offset, Offset))?.VisualHit).IsSameReferenceAs(visual);
    }

    /// <summary>A collapsed transform does not turn an enclosing line into filled shape ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingularTransformHasNoFilledPointHit()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(new ScaleTransform(0, 1));
            context.DrawEllipse(Brushes.Red, null, default, RadiusX, RadiusY);
        }

        await Assert.That(VisualTreeHelper.HitTest(visual, default)).IsNull();
    }
}
