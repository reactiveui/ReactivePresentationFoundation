// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks structural group emptiness without rendering or flattening.</summary>
public sealed class GeometryGroupEmptyTests
{
    /// <summary>Missing or empty children represent an empty group.</summary>
    /// <param name="nullChildren">Whether to clear the child collection reference.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MissingChildrenAreEmpty(bool nullChildren)
    {
        GeometryGroup group = new();
        if (nullChildren)
        {
            group.Children = null!;
        }

        await Assert.That(group.IsEmpty()).IsTrue();
    }

    /// <summary>Nested groups reflect child insertion and removal immediately.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TracksNestedChildMutation()
    {
        GeometryGroup inner = new() { Children = new() { new PathGeometry(), new RectangleGeometry(Rect.Empty) } };
        GeometryGroup outer = new() { Children = new() { inner } };
        await Assert.That(outer.IsEmpty()).IsTrue();
        LineGeometry line = new();
        inner.Children.Add(line);
        await Assert.That(outer.IsEmpty()).IsFalse();
        await Assert.That(inner.Children.Remove(line)).IsTrue();
        await Assert.That(outer.IsEmpty()).IsTrue();
    }

    /// <summary>Degenerate lines and ellipses are structurally nonempty despite zero area.</summary>
    /// <param name="ellipse">Whether to use a zero-radius ellipse.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DegeneratePrimitiveRemainsNonempty(bool ellipse)
    {
        Geometry child = ellipse ? new EllipseGeometry() : new LineGeometry();
        GeometryGroup group = new() { Children = new() { child } };
        await Assert.That(group.IsEmpty()).IsFalse();
        await Assert.That(child.GetArea()).IsEqualTo(0D);
    }

    /// <summary>A path containing a bare figure is structurally nonempty.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BareFigureRemainsNonemptyWithSingularTransform()
    {
        PathGeometry child = new([new PathFigure()]);
        GeometryGroup group = new()
        {
            Children = new() { child },
            Transform = new ScaleTransform(0, 0),
        };
        await Assert.That(group.IsEmpty()).IsFalse();
    }
}
