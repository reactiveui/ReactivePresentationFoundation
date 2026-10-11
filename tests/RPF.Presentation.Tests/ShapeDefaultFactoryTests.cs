// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Verifies mutable collection defaults on ordinary shape owners.</summary>
public sealed class ShapeDefaultFactoryTests
{
    /// <summary>The horizontal coordinate used to mutate a vertex collection.</summary>
    private const double VertexX = 12;

    /// <summary>The vertical coordinate used to mutate a vertex collection.</summary>
    private const double VertexY = 8;

    /// <summary>The dash length used to mutate a dash collection.</summary>
    private const double DashLength = 3;

    /// <summary>Reading collection defaults preserves their nonlocal origin and owner identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsCacheIndependentNonlocalDefaults()
    {
        var shape = new Polygon();
        var other = new Polygon();
        var points = shape.Points;
        var dashes = shape.StrokeDashArray!;
        await Assert.That(shape.Points).IsSameReferenceAs(points);
        await Assert.That(shape.StrokeDashArray).IsSameReferenceAs(dashes);
        await Assert.That(ReferenceEquals(points, other.Points)).IsFalse();
        await Assert.That(ReferenceEquals(dashes, other.StrokeDashArray)).IsFalse();
        await Assert.That(points.IsFrozen).IsFalse();
        await Assert.That(dashes.IsFrozen).IsFalse();
        await Assert.That(shape.ReadLocalValue(Polygon.PointsProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(shape.ReadLocalValue(Shape.StrokeDashArrayProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Mutation promotes each default to a local value without affecting another owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MutationPromotesDefaultsToLocalValues()
    {
        var shape = new Polygon();
        var other = new Polygon();
        var points = shape.Points;
        var dashes = shape.StrokeDashArray!;
        points.Add(new(VertexX, VertexY));
        dashes.Add(DashLength);
        await Assert.That(shape.ReadLocalValue(Polygon.PointsProperty)).IsSameReferenceAs(points);
        await Assert.That(shape.ReadLocalValue(Shape.StrokeDashArrayProperty)).IsSameReferenceAs(dashes);
        await Assert.That(other.Points.Count).IsEqualTo(0);
        await Assert.That(other.StrokeDashArray!.Count).IsEqualTo(0);
    }

    /// <summary>Clearing a promoted default creates a fresh nonlocal collection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearDiscardsPromotedDefaults()
    {
        var shape = new Polygon();
        var points = shape.Points;
        var dashes = shape.StrokeDashArray!;
        points.Add(new(VertexX, VertexY));
        dashes.Add(DashLength);
        shape.ClearValue(Polygon.PointsProperty);
        shape.ClearValue(Shape.StrokeDashArrayProperty);
        await Assert.That(ReferenceEquals(shape.Points, points)).IsFalse();
        await Assert.That(ReferenceEquals(shape.StrokeDashArray, dashes)).IsFalse();
        await Assert.That(shape.Points.Count).IsEqualTo(0);
        await Assert.That(shape.StrokeDashArray!.Count).IsEqualTo(0);
        points.Add(new(VertexY, VertexX));
        dashes.Add(DashLength);
        await Assert.That(shape.ReadLocalValue(Polygon.PointsProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(shape.ReadLocalValue(Shape.StrokeDashArrayProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Assigning the cached instance locally retires its factory entry before clearing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EqualAssignmentRetiresDefaultEntry()
    {
        var shape = new Polygon();
        var points = shape.Points;
        var dashes = shape.StrokeDashArray!;
        shape.Points = points;
        shape.StrokeDashArray = dashes;
        shape.ClearValue(Polygon.PointsProperty);
        shape.ClearValue(Shape.StrokeDashArrayProperty);
        points.Add(new(VertexX, VertexY));
        dashes.Add(DashLength);
        await Assert.That(shape.Points.Count).IsEqualTo(0);
        await Assert.That(shape.StrokeDashArray!.Count).IsEqualTo(0);
        await Assert.That(shape.ReadLocalValue(Polygon.PointsProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(shape.ReadLocalValue(Shape.StrokeDashArrayProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Replaced defaults cannot promote themselves over explicit assignments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacedDefaultsCannotOverwriteAssignments()
    {
        var shape = new Polygon();
        var points = shape.Points;
        var dashes = shape.StrokeDashArray!;
        var replacementPoints = new PointCollection();
        var replacementDashes = new DoubleCollection();
        shape.Points = replacementPoints;
        shape.StrokeDashArray = replacementDashes;
        points.Add(new(VertexX, VertexY));
        dashes.Add(DashLength);
        await Assert.That(shape.Points).IsSameReferenceAs(replacementPoints);
        await Assert.That(shape.StrokeDashArray).IsSameReferenceAs(replacementDashes);
    }
}
