// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies managed path segment ownership and value semantics.</summary>
public sealed class PathSegmentDataTests
{
    /// <summary>The modified coordinate.</summary>
    private const double ModifiedCoordinate = 7;

    /// <summary>Collections clone their segment graphs and forward descendant changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneOwnsIndependentSegmentAndPointGraphs()
    {
        var segment = new PolyBezierSegment([new(0, 1), new(1, 1), new(1, 0)], true);
        var original = new PathSegmentCollection { segment };
        var clone = original.Clone();
        var clonedSegment = (PolyBezierSegment)clone[0];
        var changes = 0;
        clone.Changed += (_, _) => changes++;
        clonedSegment.Points[0] = new(ModifiedCoordinate, 0);
        await Assert.That(segment.Points[0]).IsEqualTo(new(0, 1));
        await Assert.That(clonedSegment.Points[0]).IsEqualTo(new(ModifiedCoordinate, 0));
        await Assert.That(changes).IsEqualTo(1);
    }

    /// <summary>Freezing a collection recursively freezes its segments and point values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeTraversesOwnedSegmentsAndPoints()
    {
        var segment = new PolyLineSegment([new(0, 0), new(1, 1)], true);
        var collection = new PathSegmentCollection { segment };
        collection.Freeze();
        await Assert.That(collection.IsFrozen).IsTrue();
        await Assert.That(segment.IsFrozen).IsTrue();
        await Assert.That(segment.Points.IsFrozen).IsTrue();
        await Assert.That(() => segment.Points.Add(default)).Throws<InvalidOperationException>();
    }

    /// <summary>Segment constructors expose canonical data and stroke defaults.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorsRetainCurveAndStrokeValues()
    {
        var endpoint = new Point(1, 1);
        var segment = new ArcSegment(endpoint, new(1, 1), 0, true, SweepDirection.Clockwise, false);
        await Assert.That(segment.Point).IsEqualTo(endpoint);
        await Assert.That(segment.IsLargeArc).IsTrue();
        await Assert.That(segment.SweepDirection).IsEqualTo(SweepDirection.Clockwise);
        await Assert.That(segment.IsStroked).IsFalse();
        await Assert.That(new LineSegment().IsStroked).IsTrue();
        await Assert.That(new LineSegment().IsSmoothJoin).IsFalse();
    }
}
