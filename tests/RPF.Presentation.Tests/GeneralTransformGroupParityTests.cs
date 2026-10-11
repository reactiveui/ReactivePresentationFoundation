// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Checks general transform composition and owned collection lifetime.</summary>
public sealed class GeneralTransformGroupParityTests
{
    /// <summary>The HorizontalOffset value used by the nonlinear composition fixture.</summary>
    private const int HorizontalOffset = 2;

    /// <summary>The VerticalCoordinate value used by the nonlinear composition fixture.</summary>
    private const int VerticalCoordinate = 3;

    /// <summary>The ChangedOffset value used by the nonlinear composition fixture.</summary>
    private const int ChangedOffset = 4;

    /// <summary>The DetachedOffset value used by the nonlinear composition fixture.</summary>
    private const int DetachedOffset = 5;

    /// <summary>The CubedThree value used by the nonlinear composition fixture.</summary>
    private const int CubedThree = 27;

    /// <summary>The CubedIntervalWidth value used by the nonlinear composition fixture.</summary>
    private const int CubedIntervalWidth = 37;

    /// <summary>The CubedTwo value used by the nonlinear composition fixture.</summary>
    private const int CubedTwo = 8;

    /// <summary>The round-trip tolerance for the cube-root calculation.</summary>
    private const double Tolerance = 1e-12;

    /// <summary>Empty groups preserve bounds but cannot transform points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyGroupHasNoPointTransform()
    {
        var group = new GeneralTransformGroup();
        var point = new Point(HorizontalOffset, VerticalCoordinate);
        var bounds = new Rect(1, HorizontalOffset, VerticalCoordinate, ChangedOffset);
        await Assert.That(group.TryTransform(point, out var result)).IsFalse();
        await Assert.That(result).IsEqualTo(point);
        await Assert.That(group.TransformBounds(bounds)).IsEqualTo(bounds);
        await Assert.That(group.Inverse).IsNull();
        await Assert.That(group.Children).IsNotSameReferenceAs(new GeneralTransformGroup().Children);
    }

    /// <summary>Composition delegates nonlinear bounds and reverses inverse order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositionUsesGeneralTransformContract()
    {
        var group = new GeneralTransformGroup
        {
            Children = new GeneralTransformCollection { new TranslateTransform(HorizontalOffset, 0), new CubicTransform() },
        };
        await Assert.That(group.Transform(new(1, VerticalCoordinate))).IsEqualTo(new(CubedThree, VerticalCoordinate));
        await Assert.That(group.TransformBounds(new(1, HorizontalOffset, 1, ChangedOffset))).IsEqualTo(new(CubedThree, HorizontalOffset, CubedIntervalWidth, ChangedOffset));
        var restored = group.Inverse!.Transform(group.Transform(new(1, VerticalCoordinate)));
        await Assert.That(Math.Abs(restored.X - 1)).IsLessThan(Tolerance);
        await Assert.That(restored.Y).IsEqualTo(VerticalCoordinate);
    }

    /// <summary>A failed child marks failure while later children still transform its output.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailurePropagatesThroughComposition()
    {
        var group = new GeneralTransformGroup
        {
            Children = new GeneralTransformCollection { new RejectTransform(), new CubicTransform() },
        };
        await Assert.That(group.TryTransform(new(HorizontalOffset, VerticalCoordinate), out var result)).IsFalse();
        await Assert.That(result).IsEqualTo(new(-CubedTwo, -VerticalCoordinate));
        await Assert.That(() => group.Transform(new(HorizontalOffset, VerticalCoordinate))).Throws<InvalidOperationException>();
        await Assert.That(group.Inverse).IsNull();
    }

    /// <summary>Clone, freeze, mutation, and removal follow ownership boundaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionOwnsChildrenAndClonesDeeply()
    {
        var child = new TranslateTransform(HorizontalOffset, VerticalCoordinate);
        var group = new GeneralTransformGroup { Children = new GeneralTransformCollection { child } };
        var changes = 0;
        group.Changed += (_, _) => changes++;
        child.X = ChangedOffset;
        await Assert.That(changes).IsEqualTo(1);
        var clone = group.Clone();
        var current = group.CloneCurrentValue();
        await Assert.That(clone.Children).IsNotSameReferenceAs(group.Children);
        await Assert.That(clone.Children[0]).IsNotSameReferenceAs(child);
        await Assert.That(current.Children[0]).IsNotSameReferenceAs(child);
        _ = group.Children.Remove(child);
        changes = 0;
        child.X = DetachedOffset;
        await Assert.That(changes).IsEqualTo(0);
        clone.Freeze();
        await Assert.That(clone.Children.IsFrozen).IsTrue();
        await Assert.That(clone.Children[0].IsFrozen).IsTrue();
        await Assert.That(((IList)clone.Children).IsReadOnly).IsTrue();
        await Assert.That(() => clone.Children.Clear()).Throws<InvalidOperationException>();
        await Assert.That(() => group.Children.Add(null!)).Throws<ArgumentException>();
        var iterator = current.Children.GetEnumerator();
        current.Children.Add(new TranslateTransform());
        await Assert.That(() => iterator.MoveNext()).Throws<InvalidOperationException>();
    }

    /// <summary>Provides a reversible nonlinear point map and exact monotone bounds.</summary>
    private sealed class CubicTransform : GeneralTransform
    {
        /// <inheritdoc/>
        public override GeneralTransform Inverse => new CubeRootTransform();

        /// <inheritdoc/>
        public override bool TryTransform(Point inPoint, out Point result)
        {
            result = new(inPoint.X * inPoint.X * inPoint.X, inPoint.Y);
            return true;
        }

        /// <inheritdoc/>
        public override Rect TransformBounds(Rect rect) => rect.IsEmpty ? rect : new(Transform(rect.TopLeft), Transform(rect.BottomRight));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CubicTransform();
    }

    /// <summary>Provides the inverse nonlinear map.</summary>
    private sealed class CubeRootTransform : GeneralTransform
    {
        /// <inheritdoc/>
        public override GeneralTransform Inverse => new CubicTransform();

        /// <inheritdoc/>
        public override bool TryTransform(Point inPoint, out Point result)
        {
            result = new(Math.Cbrt(inPoint.X), inPoint.Y);
            return true;
        }

        /// <inheritdoc/>
        public override Rect TransformBounds(Rect rect) => rect.IsEmpty ? rect : new(Transform(rect.TopLeft), Transform(rect.BottomRight));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CubeRootTransform();
    }

    /// <summary>Rejects points and has no inverse.</summary>
    private sealed class RejectTransform : GeneralTransform
    {
        /// <inheritdoc/>
        public override GeneralTransform? Inverse => null;

        /// <inheritdoc/>
        public override bool TryTransform(Point inPoint, out Point result)
        {
            result = new(-inPoint.X, -inPoint.Y);
            return false;
        }

        /// <inheritdoc/>
        public override Rect TransformBounds(Rect rect) => throw new InvalidOperationException();

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new RejectTransform();
    }
}
