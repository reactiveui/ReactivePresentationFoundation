// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Converters;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises affine composition, inversion, value semantics and text conversion.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Globalization", "CA1305", Justification = "The public invariant Parse(string) contract is deliberately under test.")]
public sealed partial class MatrixContractsTests
{
    /// <summary>The identity serialization token.</summary>
    private const string IdentityToken = "Identity";

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Two = 2;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Three = 3;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Four = 4;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Eight = 8;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Fifteen = 15;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Five = 5;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Seven = 7;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Six = 6;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Thirteen = 13;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Nine = 9;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double QuarterTurn = 90;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double NegativeTwo = -2;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Thirty = 30;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double FortyFive = 45;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double NegativeOne = -1;

    /// <summary>A distinguishable affine fixture component.</summary>
    private const double Twelve = 12;

    /// <summary>The invariant matrix fixture text.</summary>
    private const string InvariantMatrixText = "1.5,0,0,2,3,4";

    /// <summary>A tolerance for trigonometric roundoff.</summary>
    private const double Tolerance = 1e-12;

    /// <summary>A determinant below the WPF invertibility threshold.</summary>
    private const double NearSingular = 1e-16;

    /// <summary>A coefficient magnitude exposing floating-point addition order.</summary>
    private const double CancellationScale = 1e16;

    /// <summary>Identity is the default value and coefficient setters materialize it independently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultIdentityAndMutationPreserveCopies()
    {
        var original = default(Matrix);
        var changed = original;
        changed.M12 = Two;
        await Assert.That(original).IsEqualTo(Matrix.Identity);
        await Assert.That(original.Determinant).IsEqualTo(1);
        await Assert.That(original.HasInverse).IsTrue();
        await Assert.That(changed).IsEqualTo(new(1, Two, 0, 1, 0, 0));
        changed.SetIdentity();
        await Assert.That(changed.IsIdentity).IsTrue();
        await Assert.That(new Matrix(1, 0, 0, 1, 0, 0).ToString()).IsEqualTo(IdentityToken);
    }

    /// <summary>Append and prepend order produce different displacement images.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositionUsesRowVectorOrder()
    {
        var translation = new Matrix(1, 0, 0, 1, Three, Four);
        var scaling = new Matrix(Two, 0, 0, Three, 0, 0);
        var append = translation;
        append.Append(scaling);
        var prepend = translation;
        prepend.Prepend(scaling);
        await Assert.That(append.Transform(new Point(1, 1))).IsEqualTo(new(Eight, Fifteen));
        await Assert.That(prepend.Transform(new Point(1, 1))).IsEqualTo(new(Five, Seven));
        await Assert.That(append).IsEqualTo(translation * scaling);
        await Assert.That(prepend).IsEqualTo(Matrix.Multiply(scaling, translation));
    }

    /// <summary>General affine inverses undo translations and cross-axis coefficients.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InverseRestoresPointsAndSingularMatricesThrow()
    {
        var matrix = new Matrix(Two, 1, Three, Four, Five, Six);
        var inverse = matrix;
        inverse.Invert();
        var restored = inverse.Transform(matrix.Transform(new Point(Seven, Eight)));
        await Assert.That(Math.Abs(restored.X - Seven) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(restored.Y - Eight) < Tolerance).IsTrue();
        var singular = new Matrix(1, Two, Two, Four, 0, 0);
        await Assert.That(singular.HasInverse).IsFalse();
        await Assert.That(() => singular.Invert()).Throws<InvalidOperationException>();
        await Assert.That(new Matrix(NearSingular, 0, 0, 1, 0, 0).HasInverse).IsFalse();
        await Assert.That(new Matrix(double.NaN, 0, 0, 1, 0, 0).HasInverse).IsTrue();
    }

    /// <summary>Vector transforms omit translation and array overloads mutate elements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointsAndVectorsHaveDistinctTranslationContracts()
    {
        var matrix = new Matrix(Two, 1, Three, Four, Five, Six);
        Point[] points = [new(1, Two), new(0, 0)];
        Vector[] vectors = [new(1, Two), new(0, 0)];
        matrix.Transform(points);
        matrix.Transform(vectors);
        await Assert.That(points[0]).IsEqualTo(new(Thirteen, Fifteen));
        await Assert.That(points[1]).IsEqualTo(new(Five, Six));
        await Assert.That(vectors[0]).IsEqualTo(new(Eight, Nine));
        await Assert.That(vectors[1]).IsEqualTo(default(Vector));
        matrix.Transform((Point[])null!);
        matrix.Transform((Vector[])null!);
    }

    /// <summary>Offset-first evaluation preserves the observable rounding of general affine point transforms.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointTransformPreservesOffsetFirstRounding()
    {
        var matrix = new Matrix(1, 1, 1, 1, CancellationScale, -CancellationScale);
        var transformed = matrix.Transform(new Point(CancellationScale, 1));
        await Assert.That(transformed.X).IsEqualTo(Two * CancellationScale);
        await Assert.That(transformed.Y).IsEqualTo(1);
    }

    /// <summary>Centered transformations leave the center fixed and reflect other points correctly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenteredRotationAndScalingPreserveCenter()
    {
        var rotation = Matrix.Identity;
        rotation.RotateAt(QuarterTurn, Three, Four);
        var center = rotation.Transform(new Point(Three, Four));
        var rotated = rotation.Transform(new Point(Four, Four));
        await Assert.That(Math.Abs(center.X - Three) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(center.Y - Four) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(rotated.X - Three) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(rotated.Y - Five) < Tolerance).IsTrue();
        var scale = Matrix.Identity;
        scale.ScaleAt(NegativeTwo, Three, Three, Four);
        await Assert.That(scale.Transform(new Point(Three, Four))).IsEqualTo(new(Three, Four));
        await Assert.That(scale.Transform(new Point(Four, Five))).IsEqualTo(new(1, Seven));
    }

    /// <summary>Prepend convenience methods match the corresponding composed matrices.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrependConvenienceMethodsMatchComposition()
    {
        var matrix = new Matrix(Two, 1, Three, Four, Five, Six);
        var operation = Matrix.Identity;
        operation.Rotate(Thirty);
        var changed = matrix;
        changed.RotatePrepend(Thirty);
        await Assert.That(changed).IsEqualTo(operation * matrix);
        operation.SetIdentity();
        operation.ScaleAt(Two, Three, Four, Five);
        changed = matrix;
        changed.ScaleAtPrepend(Two, Three, Four, Five);
        await Assert.That(changed).IsEqualTo(operation * matrix);
        operation.SetIdentity();
        operation.Translate(Two, Three);
        changed = matrix;
        changed.TranslatePrepend(Two, Three);
        await Assert.That(changed).IsEqualTo(operation * matrix);
        operation.SetIdentity();
        operation.Skew(Thirty, 0);
        changed = matrix;
        changed.SkewPrepend(Thirty, 0);
        await Assert.That(changed).IsEqualTo(operation * matrix);
    }

    /// <summary>Skew angles are degrees and positive angles displace the requested axis.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkewUsesDegreesAndNumericEqualityPreservesNaNs()
    {
        var skew = Matrix.Identity;
        skew.Skew(FortyFive, 0);
        var result = skew.Transform(new Point(0, 1));
        await Assert.That(Math.Abs(result.X - 1) < Tolerance).IsTrue();
        await Assert.That(result.Y).IsEqualTo(1);
        var first = new Matrix(double.NaN, 0, 0, 1, 0, 0);
        var second = first;
        await Assert.That(first == second).IsFalse();
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(Matrix.Identity.Transform(new Point(double.NaN, Three)).Y).IsEqualTo(Three);
    }

    /// <summary>Rectangle transforms enclose four corners and preserve empty bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectanglesUseTransformedAxisAlignedBounds()
    {
        var matrix = new Matrix(1, 1, 1, NegativeOne, Two, Three);
        var rect = new Rect(0, 0, Two, Four);
        await Assert.That(Rect.Transform(rect, matrix)).IsEqualTo(new(Two, NegativeOne, Six, Six));
        var reflection = new Matrix(NegativeTwo, 0, 0, Three, Five, Six);
        rect.Transform(reflection);
        await Assert.That(rect).IsEqualTo(new(1, Six, Four, Twelve));
        await Assert.That(Rect.Transform(Rect.Empty, matrix)).IsEqualTo(Rect.Empty);
    }

    /// <summary>A zero-valued off-diagonal setter keeps WPF's general arithmetic path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleTransformRetainsMatrixClassification()
    {
        var matrix = Matrix.Identity;
        matrix.M12 = 0;
        var result = Rect.Transform(new(0, 0, double.PositiveInfinity, 1), matrix);
        await Assert.That(double.IsNaN(result.Y)).IsTrue();
        await Assert.That(double.IsNaN(result.Height)).IsTrue();
        await Assert.That(double.IsPositiveInfinity(result.Width)).IsTrue();
    }

    /// <summary>A reflected zero-width rectangle retains WPF's negative zero width.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleReflectionPreservesNegativeZero()
    {
        var result = Rect.Transform(new(0, 0, 0, 1), new(NegativeOne, 0, 0, 1, 0, 0));
        await Assert.That(double.IsNegative(result.X)).IsTrue();
        await Assert.That(double.IsNegative(result.Width)).IsTrue();
        await Assert.That(result.Height).IsEqualTo(1);
    }

    /// <summary>Converters read invariant coefficients and format according to the requested culture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextContractsPreserveIdentityAndCulture()
    {
        var matrix = Matrix.Parse(InvariantMatrixText);
        var converter = TypeDescriptor.GetConverter(typeof(Matrix));
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        await Assert.That(converter.ConvertFromString(null, culture, InvariantMatrixText)).IsEqualTo(matrix);
        await Assert.That(converter.ConvertToString(null, culture, matrix)).IsEqualTo("1,5;0;0;2;3;4");
        var serializer = new MatrixValueSerializer();
        await Assert.That(serializer.ConvertToString(matrix, null)).IsEqualTo(InvariantMatrixText);
        await Assert.That(serializer.ConvertFromString(IdentityToken, null)).IsEqualTo(Matrix.Identity);
        await Assert.That(Matrix.Parse(IdentityToken)).IsEqualTo(default(Matrix));
        await Assert.That(static () => Matrix.Parse("1,,0,0,1,0,0")).Throws<InvalidOperationException>();
        await Assert.That(static () => Matrix.Parse("1,0,0,1,0")).Throws<InvalidOperationException>();
        await Assert.That(static () => Matrix.Parse(null!)).Throws<InvalidOperationException>();
        await Assert.That(() => serializer.ConvertFromString(null!, null)).Throws<NotSupportedException>();
    }
}
