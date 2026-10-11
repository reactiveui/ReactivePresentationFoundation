// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks internal stream publication refreshes retained drawing owners.</summary>
public sealed class StreamGeometryResourceInvalidationTests
{
    /// <summary>The 2 sample value.</summary>
    private const int SampleInt2 = 2;

    /// <summary>The initial figure extent.</summary>
    private const double InitialExtent = 10;

    /// <summary>The replacement figure extent.</summary>
    private const double ReplacementExtent = 20;

    /// <summary>Direct stream content publication refreshes retained bounds and invalidation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectStreamUpdatesRetainedVisual()
    {
        var stream = CreateSquare(InitialExtent);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Red, null, stream);
        }

        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        stream.Clear();
        await Assert.That(invalidations).IsEqualTo(1);
        await Assert.That(visual.ContentBounds.IsEmpty).IsTrue();

        WriteSquare(stream, ReplacementExtent);
        await Assert.That(invalidations).IsEqualTo(SampleInt2);
        await Assert.That(visual.ContentBounds).IsEqualTo(stream.Bounds);
    }

    /// <summary>Replacing group children rewires stream subscriptions to the new graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupChildReplacementRewiresStreamResources()
    {
        var first = CreateSquare(InitialExtent);
        var second = CreateSquare(ReplacementExtent);
        var group = new GeometryGroup();
        group.Children.Add(first);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Red, null, group);
        }

        group.Children[0] = second;
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        first.Clear();
        await Assert.That(invalidations).IsEqualTo(0);
        second.Clear();
        await Assert.That(invalidations).IsEqualTo(1);
        await Assert.That(visual.ContentBounds.IsEmpty).IsTrue();
    }

    /// <summary>Glyph foreground brush replacement rewires nested stream publication.</summary>
    /// <param name="imagePath">Whether the drawing is retained through an image.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GlyphForegroundReplacementRewiresStreamResources(bool imagePath)
    {
        var first = CreateSquare(InitialExtent);
        var second = CreateSquare(ReplacementExtent);
        GlyphRunDrawing glyph = new(new DrawingBrush(new GeometryDrawing(Brushes.Red, null, first)), null);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            if (imagePath)
            {
                context.DrawImage(new DrawingImage(glyph), new(0, 0, InitialExtent, InitialExtent));
            }
            else
            {
                context.DrawDrawing(glyph);
            }
        }

        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        first.Clear();
        await Assert.That(invalidations).IsEqualTo(1);
        glyph.ForegroundBrush = new DrawingBrush(new GeometryDrawing(Brushes.Blue, null, second));
        invalidations = 0;
        first.Clear();
        await Assert.That(invalidations).IsEqualTo(0);
        second.Clear();
        await Assert.That(invalidations).IsEqualTo(1);
    }

    /// <summary>Path tracks its original stream even though rendering clones the geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PathDataPublicationInvalidatesMeasure()
    {
        var stream = CreateSquare(InitialExtent);
        var path = new System.Windows.Shapes.Path { Data = stream, Fill = Brushes.Red };
        path.Measure(new(ReplacementExtent, ReplacementExtent));
        await Assert.That(path.IsMeasureValid).IsTrue();

        stream.Clear();
        await Assert.That(path.IsMeasureValid).IsFalse();
    }

    /// <summary>Creates a square stream with the requested extent.</summary>
    /// <param name="extent">The square extent.</param>
    /// <returns>The published geometry.</returns>
    private static StreamGeometry CreateSquare(double extent)
    {
        var stream = new StreamGeometry();
        WriteSquare(stream, extent);
        return stream;
    }

    /// <summary>Publishes a filled square to an existing stream.</summary>
    /// <param name="stream">The destination stream.</param>
    /// <param name="extent">The square extent.</param>
    private static void WriteSquare(StreamGeometry stream, double extent)
    {
        using var context = stream.Open();
        context.BeginFigure(new(0, 0), isFilled: true, isClosed: true);
        context.LineTo(new(extent, 0), isStroked: true, isSmoothJoin: false);
        context.LineTo(new(extent, extent), isStroked: true, isSmoothJoin: false);
        context.LineTo(new(0, extent), isStroked: true, isSmoothJoin: false);
    }
}
