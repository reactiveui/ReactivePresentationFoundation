// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks the constructors and geometry bounds of WPF primitive geometries.</summary>
public sealed class GeometryPrimitiveParityTests
{
    /// <summary>The 2 sample value used by geometry assertions.</summary>
    private const int SampleInt2 = 2;

    /// <summary>The 8 sample value used by geometry assertions.</summary>
    private const int SampleInt8 = 8;

    /// <summary>The 9 sample value used by geometry assertions.</summary>
    private const int SampleInt9 = 9;

    /// <summary>The 3 sample value used by geometry assertions.</summary>
    private const int SampleInt3 = 3;

    /// <summary>The 4 sample value used by geometry assertions.</summary>
    private const int SampleInt4 = 4;

    /// <summary>The 12 sample value used by geometry assertions.</summary>
    private const int SampleInt12 = 12;

    /// <summary>The 10 sample value used by geometry assertions.</summary>
    private const int SampleInt10 = 10;

    /// <summary>The 5 sample value used by geometry assertions.</summary>
    private const int SampleInt5 = 5;

    /// <summary>The 7 sample value used by geometry assertions.</summary>
    private const int SampleInt7 = 7;

    /// <summary>The 6 sample value used by geometry assertions.</summary>
    private const int SampleInt6 = 6;

    /// <summary>The 11 sample value used by geometry assertions.</summary>
    private const int SampleInt11 = 11;

    /// <summary>Primitive geometry constructors preserve their values and typed clones.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorsAndTypedClonesPreservePrimitiveValues()
    {
        var line = new LineGeometry(new(1, SampleInt2), new(SampleInt8, SampleInt9));
        var rectangle = new RectangleGeometry(new(SampleInt3, SampleInt4, SampleInt12, SampleInt10), SampleInt2, 1);
        var ellipse = new EllipseGeometry(new(SampleInt5, SampleInt7), SampleInt3, SampleInt2);

        await Assert.That(line.Bounds).IsEqualTo(new(1, SampleInt2, SampleInt7, SampleInt7));
        await Assert.That(rectangle.Bounds).IsEqualTo(new(SampleInt3, SampleInt4, SampleInt12, SampleInt10));
        await Assert.That(ellipse.Bounds).IsEqualTo(new(SampleInt2, SampleInt5, SampleInt6, SampleInt4));
        await Assert.That(line.Clone().StartPoint).IsEqualTo(line.StartPoint);
        await Assert.That(rectangle.CloneCurrentValue().RadiusY).IsEqualTo(1D);
        await Assert.That(ellipse.Clone().Center).IsEqualTo(ellipse.Center);
        await Assert.That(line.IsEmpty()).IsFalse();
        await Assert.That(line.MayHaveCurves()).IsFalse();
        await Assert.That(rectangle.MayHaveCurves()).IsTrue();
        await Assert.That(ellipse.MayHaveCurves()).IsTrue();
    }

    /// <summary>Transform-taking constructors apply the transform when calculating bounds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TransformConstructorsApplyAffineBounds()
    {
        var translate = new MatrixTransform(1, 0, 0, 1, SampleInt10, -SampleInt2);
        var line = new LineGeometry(new(1, SampleInt2), new(SampleInt8, SampleInt9), translate);
        var rectangle = new RectangleGeometry(new(1, SampleInt2, SampleInt8, SampleInt6), 0, 0, translate);
        var ellipse = new EllipseGeometry(new(1, SampleInt2), SampleInt4, SampleInt3, translate);

        await Assert.That(line.Bounds).IsEqualTo(new(SampleInt11, 0, SampleInt7, SampleInt7));
        await Assert.That(rectangle.Bounds).IsEqualTo(new(SampleInt11, 0, SampleInt8, SampleInt6));
        await Assert.That(ellipse.Bounds).IsEqualTo(new(SampleInt7, -SampleInt3, SampleInt8, SampleInt6));
    }

    /// <summary>The bounds constructor rejects the empty rectangle as WPF does.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EllipseBoundsConstructorRejectsEmptyRect()
    {
        await Assert.That(static () => new EllipseGeometry(Rect.Empty)).Throws<ArgumentException>();
    }
}
