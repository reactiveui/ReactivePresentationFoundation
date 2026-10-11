namespace RPF.Wpf.Skia.Tests;

public sealed class SkiaGeometryOperationsTests
{
    [Test]
    public async Task CombineRectangleIntersectionReturnsMaterializedCoverage()
    {
        SkiaGeometryOperations provider = new();
        PortableGeometryPath intersection = provider.Combine(Rectangle(0, 0, 10, 10), Rectangle(5, 5, 10, 10),
            PortableGeometryCombineMode.Intersect, PortableMatrix3x2.Identity, 0.25, false);
        PortableGeometryOperand result = new() { Path = intersection };
        await Assert.That(provider.FillContains(result, new PortablePoint(7, 7), 0.25, false)).IsTrue();
        await Assert.That(provider.FillContains(result, new PortablePoint(2, 2), 0.25, false)).IsFalse();
        await Assert.That(intersection.Bounds.Width).IsEqualTo(5);
        await Assert.That(intersection.Bounds.Height).IsEqualTo(5);
    }

    [Test]
    public async Task StrokeContainsUsesStrokeCoverageInsteadOfFill()
    {
        PortablePenState pen = new(new object(), 2, PortablePenLineCap.Flat, PortablePenLineCap.Flat,
            PortablePenLineCap.Flat, PortablePenLineJoin.Miter, 10, default, 0);
        SkiaGeometryOperations provider = new();
        PortableGeometryOperand rectangle = Rectangle(2, 2, 10, 10);
        await Assert.That(provider.StrokeContains(rectangle, pen, new PortablePoint(2, 7), 0.25, false)).IsTrue();
        await Assert.That(provider.StrokeContains(rectangle, pen, new PortablePoint(7, 7), 0.25, false)).IsFalse();
        PortableRect bounds = provider.GetRenderBounds(rectangle, pen, PortableMatrix3x2.Identity, 0.25, false, true);
        await Assert.That(bounds.X).IsEqualTo(1);
        await Assert.That(bounds.Width).IsEqualTo(12);
    }

    [Test]
    public async Task CompareFillEqualRectanglesReturnsContained()
    {
        PortableGeometryRelation result = new SkiaGeometryOperations().CompareFill(Rectangle(0, 0, 10, 10),
            Rectangle(0, 0, 10, 10), 0.25, false);
        await Assert.That(result).IsEqualTo(PortableGeometryRelation.IsContained);
    }

    [Test]
    public async Task FillContainsTriangleRejectsPointInsideBoundsOutsideFill()
    {
        PortableGeometryOperand triangle = new()
        {
            Path = new PortableGeometryPath
            {
                Figures = [new PortablePathFigure
                {
                    StartPoint = new PortablePoint(0, 0), IsClosed = true,
                    Segments = [PortablePathSegment.Line(new PortablePoint(10, 0), false, true),
                        PortablePathSegment.Line(new PortablePoint(0, 10), false, true)],
                }],
            },
        };
        SkiaGeometryOperations provider = new();
        await Assert.That(provider.FillContains(triangle, new PortablePoint(2, 2), 0.25, false)).IsTrue();
        await Assert.That(provider.FillContains(triangle, new PortablePoint(9, 9), 0.25, false)).IsFalse();
    }

    [Test]
    public async Task GetBoundsWorldTranslationPreservesTightTriangleExtent()
    {
        PortableGeometryOperand triangle = new()
        {
            Path = new PortableGeometryPath
            {
                Figures = [new PortablePathFigure
                {
                    StartPoint = new PortablePoint(0, 0), IsClosed = true,
                    Segments = [PortablePathSegment.Line(new PortablePoint(10, 0), false, true),
                        PortablePathSegment.Line(new PortablePoint(0, 10), false, true)],
                }],
            },
        };
        PortableRect bounds = new SkiaGeometryOperations().GetBounds(triangle, new PortableMatrix3x2(1, 0, 0, 1, 20, 30), true);
        await Assert.That(bounds.X).IsEqualTo(20);
        await Assert.That(bounds.Y).IsEqualTo(30);
        await Assert.That(bounds.Width).IsEqualTo(10);
        await Assert.That(bounds.Height).IsEqualTo(10);
    }

    private static PortableGeometryOperand Rectangle(double x, double y, double width, double height) => new()
    {
        Path = new PortableGeometryPath
        {
            Figures = [new PortablePathFigure
            {
                StartPoint = new PortablePoint(x, y), IsClosed = true,
                Segments = [PortablePathSegment.Line(new PortablePoint(x + width, y), false, true),
                    PortablePathSegment.Line(new PortablePoint(x + width, y + height), false, true),
                    PortablePathSegment.Line(new PortablePoint(x, y + height), false, true)],
            }],
        },
    };
}
