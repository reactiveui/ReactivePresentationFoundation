// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks retained geometry bounds and guideline resource ownership.</summary>
public sealed class GeometryDrawingGuidelineSetTests
{
    /// <summary>The rectangle extent used by the drawing tests.</summary>
    private const double Extent = 10;

    /// <summary>The stroke thickness used by the drawing tests.</summary>
    private const double Thickness = 2;

    /// <summary>Checks null resources, stroke visibility, and transparent brushes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsRespectGeometryAndBrushPresence()
    {
        var geometry = new RectangleGeometry(new Rect(0, 0, Extent, Extent));
        var drawing = new GeometryDrawing(null, null, geometry);
        await Assert.That(drawing.Bounds).IsEqualTo(Rect.Empty);
        await Assert.That(drawing.Brush).IsNull();
        await Assert.That(drawing.Pen).IsNull();
        drawing.Pen = new(null, Thickness);
        await Assert.That(drawing.Bounds).IsEqualTo(Rect.Empty);
        drawing.Brush = new SolidColorBrush(Colors.Transparent);
        await Assert.That(drawing.Bounds).IsEqualTo(geometry.Bounds);
        drawing.Pen.Brush = new SolidColorBrush(Colors.Black);
        await Assert.That(drawing.Bounds).IsEqualTo(geometry.GetRenderBounds(drawing.Pen));
        drawing.Brush = null;
        await Assert.That(drawing.Bounds).IsEqualTo(geometry.GetRenderBounds(drawing.Pen));
        drawing.Geometry = null;
        await Assert.That(drawing.Bounds).IsEqualTo(Rect.Empty);
        await Assert.That(new GeometryDrawing().Geometry).IsNull();
    }

    /// <summary>Checks live child bounds and independent mutable clones of frozen resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeometryChildrenUpdateBoundsAndParticipateInFreezeAndClone()
    {
        var geometry = new RectangleGeometry(new Rect(0, 0, Extent, Extent));
        var pen = new Pen(new SolidColorBrush(Colors.Black), Thickness);
        var drawing = new GeometryDrawing(new SolidColorBrush(Colors.Red), pen, geometry);
        geometry.Rect = new(Extent, Extent, Extent, Extent);
        await Assert.That(drawing.Bounds).IsEqualTo(geometry.GetRenderBounds(pen));
        drawing.Freeze();
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(pen.IsFrozen).IsTrue();
        await Assert.That(drawing.Brush!.IsFrozen).IsTrue();
        var clone = drawing.Clone();
        var current = drawing.CloneCurrentValue();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(current.IsFrozen).IsFalse();
        ((RectangleGeometry)clone.Geometry!).Rect = new(0, 0, Thickness, Thickness);
        clone.Pen!.Thickness = Extent;
        await Assert.That(drawing.Bounds).IsEqualTo(geometry.GetRenderBounds(pen));
        await Assert.That(current.Bounds).IsEqualTo(drawing.Bounds);
        await Assert.That(ReferenceEquals(current.Geometry, geometry)).IsFalse();
        Drawing asDrawing = drawing;
        await Assert.That(asDrawing.Clone() is GeometryDrawing).IsTrue();
        await Assert.That(asDrawing.CloneCurrentValue() is GeometryDrawing).IsTrue();
    }

    /// <summary>Checks default guideline independence, null arrays, and explicit null properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GuidelineDefaultsAreOwnedByEachPropertyAndOwner()
    {
        var first = new GuidelineSet();
        var second = new GuidelineSet(null, null);
        first.GuidelinesX.Add(-Extent);
        await Assert.That(first.GuidelinesY.Count).IsEqualTo(0);
        await Assert.That(second.GuidelinesX.Count).IsEqualTo(0);
        await Assert.That(second.GuidelinesY.Count).IsEqualTo(0);
        await Assert.That(first.GuidelinesX.IsFrozen).IsFalse();
        first.GuidelinesY = null!;
        await Assert.That(first.GuidelinesY).IsNull();
        first.ClearValue(GuidelineSet.GuidelinesYProperty);
        await Assert.That(first.GuidelinesY.Count).IsEqualTo(0);
    }

    /// <summary>Checks unvalidated coordinates, array copying, and Freezable resource lifecycle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GuidelinesCopyCoordinatesAndCloneOwnedCollections()
    {
        double[] coordinates = [-Extent, double.NaN, double.PositiveInfinity, double.NegativeInfinity];
        var guidelines = new GuidelineSet(coordinates, [Thickness]);
        coordinates[0] = Extent;
        await Assert.That(guidelines.GuidelinesX[0]).IsEqualTo(-Extent);
        await Assert.That(double.IsNaN(guidelines.GuidelinesX[1])).IsTrue();
        guidelines.Freeze();
        await Assert.That(guidelines.GuidelinesX.IsFrozen).IsTrue();
        await Assert.That(guidelines.GuidelinesY.IsFrozen).IsTrue();
        var clone = guidelines.Clone();
        var current = guidelines.CloneCurrentValue();
        clone.GuidelinesX.Clear();
        current.GuidelinesY.Add(Extent);
        await Assert.That(guidelines.GuidelinesX.Count).IsEqualTo(coordinates.Length);
        await Assert.That(guidelines.GuidelinesY.Count).IsEqualTo(1);
        await Assert.That(current.GuidelinesX.IsFrozen).IsFalse();
        await Assert.That(clone.GuidelinesY.IsFrozen).IsFalse();
    }
}
