// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible factory defaults for poly-segment point collections.</summary>
public sealed class PolySegmentDefaultTests
{
    /// <summary>Checks factory defaults, ownership, mutation, clearing, and cloning for each poly-segment type.</summary>
    /// <param name="kind">The poly-segment type to inspect.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("line")]
    [Arguments("bezier")]
    [Arguments("quadratic")]
    public async Task PointsUseIndependentFactoryDefaults(string kind)
    {
        var property = GetPointsProperty(kind);
        var metadataDefault = (PointCollection)property.GetMetadata(CreateSegment(kind).GetType()).DefaultValue!;
        await Assert.That(metadataDefault.IsFrozen).IsTrue();
        await Assert.That(metadataDefault.Count).IsEqualTo(0);

        var owner = CreateSegment(kind);
        var untouchedOwner = CreateSegment(kind);
        var points = (PointCollection)owner.GetValue(property)!;
        var otherPoints = (PointCollection)untouchedOwner.GetValue(property)!;
        await Assert.That(owner.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(points.IsFrozen).IsFalse();
        await Assert.That(points.Count).IsEqualTo(0);
        await Assert.That(points).IsNotSameReferenceAs(otherPoints);

        var changed = false;
        owner.Changed += (_, _) => changed = true;
        points.Add(new(1, 1));
        await Assert.That(changed).IsTrue();
        await Assert.That(owner.ReadLocalValue(property)).IsSameReferenceAs(points);
        await Assert.That(otherPoints.Count).IsEqualTo(0);

        owner.ClearValue(property);
        var resetPoints = (PointCollection)owner.GetValue(property)!;
        await Assert.That(owner.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(resetPoints).IsNotSameReferenceAs(points);
        await Assert.That(resetPoints.Count).IsEqualTo(0);

        var untouchedClone = untouchedOwner.Clone();
        await Assert.That(untouchedClone.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        var clonePoints = (PointCollection)untouchedClone.GetValue(property)!;
        clonePoints.Add(new(1, 1));
        await Assert.That(untouchedClone.ReadLocalValue(property)).IsSameReferenceAs(clonePoints);
        await Assert.That(otherPoints.Count).IsEqualTo(0);

        untouchedOwner.SetValue(property, null);
        var nullClone = untouchedOwner.Clone();
        await Assert.That(untouchedOwner.ReadLocalValue(property)).IsNull();
        await Assert.That(nullClone.ReadLocalValue(property)).IsNull();
        await Assert.That(nullClone.GetValue(property)).IsNull();
    }

    /// <summary>Creates a path segment selected by its test kind.</summary>
    /// <param name="kind">The poly-segment type to create.</param>
    /// <returns>The new path segment.</returns>
    private static PathSegment CreateSegment(string kind) => kind switch
    {
        "line" => new PolyLineSegment(),
        "bezier" => new PolyBezierSegment(),
        "quadratic" => new PolyQuadraticBezierSegment(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Gets the points property for a test kind.</summary>
    /// <param name="kind">The poly-segment type to inspect.</param>
    /// <returns>The dependency property for points.</returns>
    private static DependencyProperty GetPointsProperty(string kind) => kind switch
    {
        "line" => PolyLineSegment.PointsProperty,
        "bezier" => PolyBezierSegment.PointsProperty,
        "quadratic" => PolyQuadraticBezierSegment.PointsProperty,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
