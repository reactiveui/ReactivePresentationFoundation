// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the transform family against results recorded from Microsoft WPF.</summary>
[SuppressMessage("Style", "SST2202", Justification = "Expected values spell the WPF types explicitly.")]
[SuppressMessage("Maintainability", "SST1471", Justification = "The literal values are the recorded WPF results being asserted.")]
public sealed class TransformTests
{
    /// <summary>The tolerance for floating point rotation results.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>A translated point is offset by the translation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TranslateOffsetsPoint()
    {
        var point = new TranslateTransform(3, 4).Value.Transform(new Point(1, 2));
        await Assert.That(point).IsEqualTo(new Point(4, 6));
    }

    /// <summary>Scaling about the origin multiplies coordinates, and scaling about the point itself leaves it unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScaleAboutOriginAndCenter()
    {
        await Assert.That(new ScaleTransform(2, 2).Value.Transform(new Point(10, 10))).IsEqualTo(new Point(20, 20));
        await Assert.That(new ScaleTransform(2, 2, 10, 10).Value.Transform(new Point(10, 10))).IsEqualTo(new Point(10, 10));
    }

    /// <summary>A ninety degree rotation maps the x axis onto the y axis.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RotateNinetyDegrees()
    {
        var point = new RotateTransform(90).Value.Transform(new Point(1, 0));
        await Assert.That(Math.Abs(point.X)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(point.Y - 1)).IsLessThan(Tolerance);
    }

    /// <summary>A skew of forty five degrees shifts x by y.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SkewShiftsByAngleTangent()
    {
        var point = new SkewTransform(45, 0).Value.Transform(new Point(1, 1));
        await Assert.That(Math.Abs(point.X - 2)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(point.Y - 1)).IsLessThan(Tolerance);
    }

    /// <summary>A matrix transform applies its six coefficients.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatrixTransformAppliesCoefficients()
    {
        var point = new MatrixTransform(1, 0, 0, 2, 5, 6).Value.Transform(new Point(1, 1));
        await Assert.That(point).IsEqualTo(new Point(6, 8));
    }

    /// <summary>A transform group applies its children in order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GroupAppliesChildrenInOrder()
    {
        var scaleThenTranslate = new TransformGroup();
        scaleThenTranslate.Children.Add(new ScaleTransform(2, 2));
        scaleThenTranslate.Children.Add(new TranslateTransform(1, 0));
        await Assert.That(scaleThenTranslate.Value.Transform(new Point(1, 1))).IsEqualTo(new Point(3, 2));

        var translateThenScale = new TransformGroup();
        translateThenScale.Children.Add(new TranslateTransform(1, 0));
        translateThenScale.Children.Add(new ScaleTransform(2, 2));
        await Assert.That(translateThenScale.Value.Transform(new Point(1, 1))).IsEqualTo(new Point(4, 2));
    }

    /// <summary>The inverse of a translation maps the translated point back to the origin.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InverseReversesTranslation()
    {
        var inverse = new TranslateTransform(3, 4).Inverse;
        await Assert.That(inverse is not null).IsTrue();
        await Assert.That(inverse!.TryTransform(new Point(3, 4), out var result)).IsTrue();
        await Assert.That(result).IsEqualTo(new Point(0, 0));
    }

    /// <summary>Transforming the bounds of a rotated rectangle uses the bounds of its corners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TransformBoundsUsesRotatedCorners()
    {
        var bounds = new RotateTransform(90).TransformBounds(new Rect(0, 0, 2, 1));
        await Assert.That(Math.Abs(bounds.X + 1)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(bounds.Width - 1)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(bounds.Height - 2)).IsLessThan(Tolerance);
    }

    /// <summary>The identity transform leaves points unchanged and matrix parsing reads the offset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IdentityAndParseBehave()
    {
        await Assert.That(Transform.Identity.Value.IsIdentity).IsTrue();
        await Assert.That(Transform.Parse("1,0,0,1,7,8").Value.OffsetX).IsEqualTo(7);
    }

    /// <summary>A transform collection holds transformations in insertion order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionKeepsOrder()
    {
        var first = new TranslateTransform(1, 0);
        var second = new ScaleTransform(2, 2);
        var collection = new TransformCollection { first, second };
        await Assert.That(collection.Count).IsEqualTo(2);
        await Assert.That(collection.IndexOf(second)).IsEqualTo(1);
        await Assert.That(collection.Contains(first)).IsTrue();
        _ = collection.Remove(first);
        await Assert.That(collection[0]).IsSameReferenceAs(second);
    }
}
