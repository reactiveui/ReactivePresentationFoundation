// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that guidelines snap fractional content to whole device pixels.</summary>
public sealed class GuidelineRenderingTests
{
    /// <summary>The fractional left edge of the one pixel line.</summary>
    private const double LineLeft = 10.5;

    /// <summary>The line height.</summary>
    private const double LineHeight = 20;

    /// <summary>The translation applied inside the scope.</summary>
    private const double Shift = 0.25;

    /// <summary>The sample row.</summary>
    private const int Row = 10;

    /// <summary>The first pixel the snapped line covers.</summary>
    private const int SnappedColumn = 11;

    /// <summary>Without guidelines a half pixel line straddles two pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineWithoutGuidelinesIsBlurry()
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.Black, null, new(LineLeft, 0, 1, LineHeight));
        }

        using var bitmap = RenderTestSurface.Render(visual);
        var first = bitmap.GetPixel(SnappedColumn - 1, Row).Alpha;
        var second = bitmap.GetPixel(SnappedColumn, Row).Alpha;
        await Assert.That(RenderTestSurface.IsPartial(first)).IsTrue();
        await Assert.That(RenderTestSurface.IsPartial(second)).IsTrue();
    }

    /// <summary>A pushed guideline set snaps the line to one fully covered pixel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PushedGuidelinesSnapTheLine()
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.PushGuidelineSet(LineGuidelines());
            context.DrawRectangle(Brushes.Black, null, new(LineLeft, 0, 1, LineHeight));
            context.Pop();
        }

        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(bitmap.GetPixel(SnappedColumn - 1, Row).Alpha).IsEqualTo((byte)0);
        await Assert.That(bitmap.GetPixel(SnappedColumn, Row).Alpha).IsEqualTo(byte.MaxValue);
        await Assert.That(bitmap.GetPixel(SnappedColumn + 1, Row).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>Visual level X guidelines snap the subtree content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualGuidelinesSnapTheLine()
    {
        var visual = RenderTestSurface.Rectangle(Brushes.Black, new(LineLeft, 0, 1, LineHeight));
        visual.XSnappingGuidelines = new DoubleCollection { LineLeft, LineLeft + 1 };
        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(bitmap.GetPixel(SnappedColumn - 1, Row).Alpha).IsEqualTo((byte)0);
        await Assert.That(bitmap.GetPixel(SnappedColumn, Row).Alpha).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Guidelines pushed inside a translated scope snap at the device position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GuidelinesUseTheDeviceTransform()
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(new TranslateTransform(Shift, 0));
            context.PushGuidelineSet(new([LineLeft, LineLeft + 1], null));
            context.DrawRectangle(Brushes.Black, null, new(LineLeft, 0, 1, LineHeight));
            context.Pop();
            context.Pop();
        }

        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(bitmap.GetPixel(SnappedColumn, Row).Alpha).IsEqualTo(byte.MaxValue);
        await Assert.That(bitmap.GetPixel(SnappedColumn - 1, Row).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>A drawing group guideline set is honoured too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingGroupGuidelinesSnapTheLine()
    {
        DrawingGroup group = new() { GuidelineSet = LineGuidelines() };
        group.Children.Add(new GeometryDrawing(Brushes.Black, null, new RectangleGeometry(new(LineLeft, 0, 1, LineHeight))));
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawDrawing(group);
        }

        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(bitmap.GetPixel(SnappedColumn, Row).Alpha).IsEqualTo(byte.MaxValue);
        await Assert.That(bitmap.GetPixel(SnappedColumn - 1, Row).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>Content between three guidelines is stretched between the snapped positions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentBetweenGuidelinesScales()
    {
        const double Start = 10.4;
        const double Width = 10.3;
        const double Half = 0.5;
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.PushGuidelineSet(new([Start, Start + Width], null));
            context.DrawRectangle(Brushes.Black, null, new(Start, 0, Width, LineHeight));
            context.Pop();
        }

        using var bitmap = RenderTestSurface.Render(visual);
        await Assert.That(bitmap.GetPixel(Row, Row).Alpha).IsEqualTo(byte.MaxValue);
        await Assert.That(bitmap.GetPixel(Row - 1, Row).Alpha).IsEqualTo((byte)0);
        await Assert.That(bitmap.GetPixel((int)Math.Floor(Start + Width + Half) - 1, Row).Alpha).IsEqualTo(byte.MaxValue);
        await Assert.That(bitmap.GetPixel((int)Math.Floor(Start + Width + Half), Row).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>A guideline set that snaps the line edges.</summary>
    /// <returns>The guidelines.</returns>
    private static GuidelineSet LineGuidelines() => new([LineLeft, LineLeft + 1], null);
}
