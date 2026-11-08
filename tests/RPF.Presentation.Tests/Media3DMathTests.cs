// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Provides Media3DMathTests analytical fixtures.</summary>
public sealed class Media3DMathTests
{
    /// <summary>The independently specified X coordinate of the culture fixture.</summary>
    private const double CultureFixtureX = 1.5;

    /// <summary>The independently specified Y coordinate of the culture fixture.</summary>
    private const double CultureFixtureY = -2.25;

    /// <summary>The independently specified Z coordinate of the culture fixture.</summary>
    private const double CultureFixtureZ = 3.125;

    /// <summary>The independently calculated Z coordinate after centered half scaling.</summary>
    private const double ExpectedCenteredZ = 6.5;

    /// <summary>The exact French representation of the independently specified point.</summary>
    private const string FrenchPointRepresentation = "1,5;-2,25;3,125";

    /// <summary>The exact invariant representation of the independently specified point.</summary>
    private const string InvariantPointRepresentation = "1.5,-2.25,3.125";

    /// <summary>The invariant identity representation.</summary>
    private const string IdentityRepresentation = "Identity";

    /// <summary>The X coordinate projected by the positive W fixture.</summary>
    private const double QuarterProjection = 0.25;

    /// <summary>The independently selected TinyVectorX fixture value.</summary>
    private const double TinyVectorX = 3e-300;

    /// <summary>The independently selected TinyVectorY fixture value.</summary>
    private const double TinyVectorY = 4e-300;

    /// <summary>The independently selected FixtureThree fixture value.</summary>
    private const int FixtureThree = 3;

    /// <summary>The independently selected FixtureFour fixture value.</summary>
    private const int FixtureFour = 4;

    /// <summary>The independently selected FixtureFive fixture value.</summary>
    private const int FixtureFive = 5;

    /// <summary>The independently selected FixtureSix fixture value.</summary>
    private const int FixtureSix = 6;

    /// <summary>The independently selected FixtureSeven fixture value.</summary>
    private const int FixtureSeven = 7;

    /// <summary>The independently selected FixtureEight fixture value.</summary>
    private const int FixtureEight = 8;

    /// <summary>The independently selected FixtureTen fixture value.</summary>
    private const int FixtureTen = 10;

    /// <summary>The independently selected FixtureTwelve fixture value.</summary>
    private const int FixtureTwelve = 12;

    /// <summary>The independently selected FixtureTwenty fixture value.</summary>
    private const int FixtureTwenty = 20;

    /// <summary>The independently selected FixtureTwentyTwo fixture value.</summary>
    private const int FixtureTwentyTwo = 22;

    /// <summary>The independently selected TinyScaleX fixture value.</summary>
    private const double TinyScaleX = 1e-200;

    /// <summary>The independently selected FixtureTwentySix fixture value.</summary>
    private const int FixtureTwentySix = 26;

    /// <summary>The independently selected FixtureThirty fixture value.</summary>
    private const int FixtureThirty = 30;

    /// <summary>The independently selected FixtureFortyTwo fixture value.</summary>
    private const int FixtureFortyTwo = 42;

    /// <summary>The independently selected EighthTurnDegrees fixture value.</summary>
    private const int EighthTurnDegrees = 45;

    /// <summary>The independently selected FixtureSixtySix fixture value.</summary>
    private const int FixtureSixtySix = 66;

    /// <summary>The independently selected QuarterTurnDegrees fixture value.</summary>
    private const int QuarterTurnDegrees = 90;

    /// <summary>The independently selected FixtureUnsupportedNumericValue fixture value.</summary>
    private const int FixtureUnsupportedNumericValue = 123;

    /// <summary>The independently selected FixtureOneHundredThirtyTwo fixture value.</summary>
    private const int FixtureOneHundredThirtyTwo = 132;

    /// <summary>The independently selected HugeVectorX fixture value.</summary>
    private const double HugeVectorX = 3e300;

    /// <summary>The independently selected HugeVectorY fixture value.</summary>
    private const double HugeVectorY = 4e300;

    /// <summary>The independently selected TinyScaleY fixture value.</summary>
    private const double TinyScaleY = 2e-200;

    /// <summary>The independently selected TinyScaleZ fixture value.</summary>
    private const double TinyScaleZ = 4e-200;

    /// <summary>The independently selected AssertionTolerance fixture value.</summary>
    private const double AssertionTolerance = 1e-12;

    /// <summary>The independently selected HalfInterpolation fixture value.</summary>
    private const double HalfInterpolation = 0.5;

    /// <summary>The independently selected NormalizedVectorX fixture value.</summary>
    private const double NormalizedVectorX = 0.6;

    /// <summary>The independently selected NormalizedVectorY fixture value.</summary>
    private const double NormalizedVectorY = 0.8;

    /// <summary>The independently selected FixtureTwo fixture value.</summary>
    private const int FixtureTwo = 2;

    /// <summary>Verifies append and prepend respect row vectors.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AppendAndPrependRespectRowVectors()
    {
        var appended = Matrix3D.Identity;

        appended.Translate(new(FixtureTen, FixtureTwenty, FixtureThirty));
        appended.Scale(new(FixtureTwo, FixtureThree, FixtureFour));

        await Assert.That(appended.Transform(new Point3D(1, FixtureTwo, FixtureThree))).IsEqualTo(new(FixtureTwentyTwo, FixtureSixtySix, FixtureOneHundredThirtyTwo));

        var prepended = Matrix3D.Identity;

        prepended.Translate(new(FixtureTen, FixtureTwenty, FixtureThirty));
        prepended.ScalePrepend(new(FixtureTwo, FixtureThree, FixtureFour));

        await Assert.That(prepended.Transform(new Point3D(1, FixtureTwo, FixtureThree))).IsEqualTo(new(FixtureTwelve, FixtureTwentySix, FixtureFortyTwo));

        await Assert.That(prepended.Transform(new Vector3D(1, FixtureTwo, FixtureThree))).IsEqualTo(new(FixtureTwo, FixtureSix, FixtureTwelve));
    }

    /// <summary>Verifies centered rotation and scale preserve center.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CenteredRotationAndScalePreserveCenter()
    {
        Point3D center = new(FixtureFour, FixtureFive, FixtureSix);

        var matrix = Matrix3D.Identity;

        matrix.RotateAt(new(new Vector3D(0, 0, 1), QuarterTurnDegrees), center);

        await Close(center, matrix.Transform(center));
        await Close(new(FixtureFour, FixtureSix, FixtureSix), matrix.Transform(new Point3D(FixtureFive, FixtureFive, FixtureSix)));

        matrix = Matrix3D.Identity;
        matrix.ScaleAt(new(-FixtureTwo, FixtureThree, HalfInterpolation), center);

        await Close(center, matrix.Transform(center));
        await Close(new(FixtureTwo, FixtureEight, ExpectedCenteredZ), matrix.Transform(new Point3D(FixtureFive, FixtureSix, FixtureSeven)));
    }

    /// <summary>Verifies default identity materializes only on mutation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultIdentityMaterializesOnlyOnMutation()
    {
        Matrix3D matrix = default;

        Quaternion quaternion = default;

        await Assert.That(matrix.IsIdentity).IsTrue();
        await Assert.That(matrix.M44).IsEqualTo(1);
        await Assert.That(quaternion.W).IsEqualTo(1);

        matrix.OffsetX = FixtureSeven;
        quaternion.X = FixtureTwo;

        await Assert.That(matrix.M11).IsEqualTo(1);
        await Assert.That(matrix.M22).IsEqualTo(1);
        await Assert.That(matrix.M33).IsEqualTo(1);

        await Assert.That(quaternion.W).IsEqualTo(1);

        await Assert.That(matrix.Transform(new Point3D(1, FixtureTwo, FixtureThree))).IsEqualTo(new(FixtureEight, FixtureTwo, FixtureThree));

        await Assert.That(Matrix3D.Identity.ToString(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo(IdentityRepresentation);
        await Assert.That(Quaternion.Identity.ToString(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo(IdentityRepresentation);
    }

    /// <summary>Verifies WPF's cached identity state and its observable floating-point effects.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MaterializedIdentityCachesOnlyWhenIdentityIsInspected()
    {
        var identity = Matrix3D.Identity;
        var materialized = identity;
        materialized.M12 = -0.0;
        var copy = materialized;
        var point = new Point3D(double.PositiveInfinity, 0, 0);
        var vector = new Vector3D(double.PositiveInfinity, 0, 0);
        var homogeneousPoint = new Point4D(double.PositiveInfinity, 0, 0, 1);

        await Assert.That(materialized.IsAffine).IsTrue();
        await Assert.That(double.IsPositiveInfinity(identity.Transform(point).X)).IsTrue();
        await Assert.That(identity.Transform(point).Y).IsEqualTo(0);
        await Assert.That(double.IsNaN(materialized.Transform(point).Y)).IsTrue();
        await Assert.That(double.IsNaN(materialized.Transform(vector).Y)).IsTrue();
        await Assert.That(double.IsNaN(materialized.Transform(homogeneousPoint).W)).IsTrue();
        await Assert.That(identity.HasInverse).IsTrue();
        await Assert.That(identity.GetHashCode()).IsEqualTo(0);
        await Assert.That(materialized.GetHashCode()).IsEqualTo(0);

        Point3D[] points = [point];
        Vector3D[] vectors = [vector];
        Point4D[] homogeneousPoints = [homogeneousPoint];
        materialized.Transform(points);
        materialized.Transform(vectors);
        materialized.Transform(homogeneousPoints);
        await Assert.That(double.IsNaN(points[0].Y)).IsTrue();
        await Assert.That(double.IsNaN(vectors[0].Y)).IsTrue();
        await Assert.That(double.IsNaN(homogeneousPoints[0].W)).IsTrue();

        var isIdentity = materialized.IsIdentity;
        await Assert.That(isIdentity).IsTrue();
        await Assert.That(double.IsNegative(materialized.M12)).IsTrue();
        materialized.Invert();
        await Assert.That(double.IsNegative(materialized.M12)).IsTrue();
        await Assert.That(materialized.Transform(point).Y).IsEqualTo(0);
        await Assert.That(materialized.Transform(vector).Y).IsEqualTo(0);
        await Assert.That(materialized.Transform(homogeneousPoint).W).IsEqualTo(1);
        await Assert.That(double.IsNaN(copy.Transform(point).Y)).IsTrue();

        materialized.M11 = 1;
        await Assert.That(double.IsNegative(materialized.M12)).IsFalse();
        await Assert.That(double.IsNaN(materialized.Transform(point).Y)).IsTrue();
        materialized.SetIdentity();
        await Assert.That(materialized.Transform(point).Y).IsEqualTo(0);

        await Assert.That(copy.ToString(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo(IdentityRepresentation);
        await Assert.That(copy.Transform(point).Y).IsEqualTo(0);

        var formatted = identity;
        formatted.M11 = 1;
        await Assert.That(FormatValue(ref formatted)).IsEqualTo(IdentityRepresentation);
        await Assert.That(formatted.Transform(point).Y).IsEqualTo(0);

        var explicitIdentity = identity;
        explicitIdentity.M11 = 1;
        var infiniteMatrix = identity;
        infiniteMatrix.M11 = double.PositiveInfinity;
        var product = explicitIdentity * infiniteMatrix;
        await Assert.That(double.IsNaN(product.M21)).IsTrue();
        await Assert.That((identity * infiniteMatrix).M21).IsEqualTo(0);
    }

    /// <summary>Verifies empty bounds and inclusive edges remain distinct from zero size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyBoundsAndInclusiveEdgesRemainDistinctFromZeroSize()
    {
        var empty = Rect3D.Empty;
        await Assert.That(empty.IsEmpty).IsTrue();
        await Assert.That(default(Rect3D).IsEmpty).IsFalse();

        await Assert.That(empty.Contains(default(Point3D))).IsFalse();
        empty.Union(new Point3D(FixtureTwo, FixtureThree, FixtureFour));

        await Assert.That(empty).IsEqualTo(new(FixtureTwo, FixtureThree, FixtureFour, 0, 0, 0));

        var box = new Rect3D(0, 0, 0, FixtureTwo, FixtureThree, FixtureFour);

        await Assert.That(box.Contains(new Point3D(FixtureTwo, FixtureThree, FixtureFour))).IsTrue();

        await Assert.That(Rect3D.Intersect(box, new(FixtureTwo, 1, 1, FixtureThree, 1, 1))).IsEqualTo(new(FixtureTwo, 1, 1, 0, 1, 1));

        await Assert.That(Rect3D.Union(box, Rect3D.Empty)).IsEqualTo(box);

        await Assert.That(Rect3D.Parse("Empty").IsEmpty).IsTrue();
        await Assert.That(Size3D.Parse("Empty").IsEmpty).IsTrue();

        await Assert.That(static () => new Size3D(-1, FixtureTwo, FixtureThree)).Throws<ArgumentException>();

        await Assert.That(static () =>
        {
            var value = Rect3D.Empty;
            value.X = 0;
        }).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies NaN value equality separately from operator inequality.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EqualityDistinguishesNaNOperatorFromValueEquals()
    {
        var a = new Point3D(double.NaN, 0, 0);
        var b = new Point3D(double.NaN, 0, 0);

        await Assert.That(a.Equals(b)).IsTrue();
        await Assert.That(a == b).IsFalse();
        await Assert.That(b.GetHashCode()).IsEqualTo(a.GetHashCode());

        var explicitIdentity = new Matrix3D(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);

        await Assert.That(explicitIdentity.GetHashCode()).IsEqualTo(Matrix3D.Identity.GetHashCode());
    }

    /// <summary>Verifies extreme finite scale inverse avoids determinant underflow.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExtremeFiniteScaleInverseAvoidsDeterminantUnderflow()
    {
        var matrix = Matrix3D.Identity;
        matrix.Scale(new(TinyScaleX, TinyScaleY, TinyScaleZ));

        await Assert.That(matrix.HasInverse).IsTrue();
        var inverse = matrix;
        inverse.Invert();

        await Close(new(1, FixtureTwo, FixtureThree), inverse.Transform(matrix.Transform(new Point3D(1, FixtureTwo, FixtureThree))));
    }

    /// <summary>Verifies general inverse and singular failure are meaningful.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneralInverseAndSingularFailureAreMeaningful()
    {
        var matrix = new Matrix3D(FixtureTwo, 1, 0, 1, 0, FixtureThree, 1, 0, 1, 0, FixtureFour, 1, FixtureFive, FixtureSix, FixtureSeven, FixtureTwo);

        await Assert.That(matrix.HasInverse).IsTrue();
        var inverse = matrix;
        inverse.Invert();

        Point4D point = new(FixtureTwo, FixtureThree, FixtureFive, FixtureSeven);
        var restored = inverse.Transform(matrix.Transform(point));

        await Close(point.X, restored.X);
        await Close(point.Y, restored.Y);
        await Close(point.Z, restored.Z);
        await Close(point.W, restored.W);

        var singular = Matrix3D.Identity;
        singular.Scale(new(1, 0, 1));

        await Assert.That(singular.HasInverse).IsFalse();
        var original = singular;

        await Assert.That(() => singular.Invert()).Throws<InvalidOperationException>();
        await Assert.That(singular).IsEqualTo(original);
    }

    /// <summary>Verifies invariant parse and culture aware formatting have explicit separators.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvariantParseAndCultureAwareFormattingHaveExplicitSeparators()
    {
        var point = new Point3D(CultureFixtureX, CultureFixtureY, CultureFixtureZ);

        await Assert.That(Point3D.Parse("1.5, -2.25 3.125")).IsEqualTo(point);

        await Assert.That(point.ToString(System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))).IsEqualTo(FrenchPointRepresentation);

        await Assert.That(point.ToString(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo(InvariantPointRepresentation);

        var converter = TypeDescriptor.GetConverter(typeof(Point3D));

        await Assert.That(converter).IsTypeOf<Point3DConverter>();

        var french = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");

        // Conversion parses invariant text even when a formatting culture is supplied.
        await Assert.That(converter.ConvertFrom(null, french, InvariantPointRepresentation)).IsEqualTo(point);

        await Assert.That(() => converter.ConvertFrom(null, french, FrenchPointRepresentation)).Throws<FormatException>();

        await Assert.That(converter.ConvertTo(null, french, point, typeof(string))).IsEqualTo(FrenchPointRepresentation);

        await Assert.That(() => converter.ConvertFrom(FixtureUnsupportedNumericValue)).Throws<NotSupportedException>();

        await Assert.That(static () => Point3D.Parse("1,,2,3")).Throws<FormatException>();

        await Assert.That(static () => Point3D.Parse("1,2,3,")).Throws<FormatException>();

        await Assert.That(static () => Point3D.Parse("1,2,3,4")).Throws<FormatException>();
    }

    /// <summary>Verifies normalize handles huge and tiny finite vectors.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NormalizeHandlesHugeAndTinyFiniteVectors()
    {
        var huge = new Vector3D(HugeVectorX, HugeVectorY, 0);
        huge.Normalize();
        await Close(NormalizedVectorX, huge.X);
        await Close(NormalizedVectorY, huge.Y);

        var tiny = new Vector3D(TinyVectorX, TinyVectorY, 0);
        tiny.Normalize();
        await Close(NormalizedVectorX, tiny.X);
        await Close(NormalizedVectorY, tiny.Y);

        await Assert.That(Vector3D.CrossProduct(new(1, 0, 0), new(0, 1, 0))).IsEqualTo(new(0, 0, 1));

        await Close(QuarterTurnDegrees, Vector3D.AngleBetween(new(1, 0, 0), new(0, 1, 0)));
    }

    /// <summary>Verifies projective points and homogeneous coordinates follow WPF behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Point3DProjectionDividesByHomogeneousCoordinate()
    {
        var projection = Matrix3D.Identity;
        projection.M34 = 1;
        projection.M44 = 0;

        await Assert.That(projection.Transform(new Point4D(FixtureTwo, FixtureFour, FixtureEight, 1))).IsEqualTo(new(FixtureTwo, FixtureFour, FixtureEight, FixtureEight));

        await Assert.That(projection.Transform(new Point3D(FixtureTwo, FixtureFour, FixtureEight))).IsEqualTo(new(QuarterProjection, HalfInterpolation, 1));

        Point3D[] points = [new(FixtureTwo, FixtureFour, FixtureEight), new(FixtureTwo, FixtureFour, -FixtureEight), new(1, 0, 0)];

        projection.Transform(points);
        await Assert.That(points[0]).IsEqualTo(new(QuarterProjection, HalfInterpolation, 1));
        await Assert.That(points[1]).IsEqualTo(new(-QuarterProjection, -HalfInterpolation, 1));
        await Assert.That(double.IsPositiveInfinity(points[2].X)).IsTrue();
        await Assert.That(double.IsNaN(points[2].Y)).IsTrue();
        await Assert.That(double.IsNaN(points[2].Z)).IsTrue();

        var transform = new MatrixTransform3D(projection);
        await Assert.That(transform.TryTransform(new(FixtureTwo, FixtureFour, -FixtureEight), out var result)).IsTrue();
        await Assert.That(result).IsEqualTo(points[1]);
        await Assert.That(transform.TryTransform(new(1, 0, 0), out var zeroWResult)).IsTrue();
        await Assert.That(double.IsPositiveInfinity(zeroWResult.X)).IsTrue();
        await Assert.That(double.IsNaN(zeroWResult.Y)).IsTrue();
        await Assert.That(double.IsNaN(zeroWResult.Z)).IsTrue();

        projection.Transform((Point3D[]?)null);
        projection.Transform((Point4D[]?)null);
        projection.Transform((Vector3D[]?)null);
        transform.Transform((Point3D[]?)null);
        transform.Transform((Point4D[]?)null);
        transform.Transform((Vector3D[]?)null);
    }

    /// <summary>Verifies quaternion slerp uses degrees and shortest arc.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuaternionSlerpUsesDegreesAndShortestArc()
    {
        var start = new Quaternion(new Vector3D(0, 0, 1), 0);

        var end = new Quaternion(new Vector3D(0, 0, 1), QuarterTurnDegrees);

        var half = Quaternion.Slerp(start, end, HalfInterpolation);

        await Close(EighthTurnDegrees, half.Angle);
        await Assert.That(half.IsNormalized).IsTrue();

        var rotation = Matrix3D.Identity;
        rotation.Rotate(half);

        await Close(new(Math.Sqrt(HalfInterpolation), Math.Sqrt(HalfInterpolation), 0), rotation.Transform(new Point3D(1, 0, 0)));

        var oppositeSign = new Quaternion(-end.X, -end.Y, -end.Z, -end.W);

        var same = Quaternion.Slerp(end, oppositeSign, HalfInterpolation);

        await Close(QuarterTurnDegrees, same.Angle);
    }

    /// <summary>Formats a value in place without boxing it.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to format.</param>
    /// <returns>The formatted value.</returns>
    private static string FormatValue<T>(ref T value)
        where T : struct => value.ToString()!;

    /// <summary>Asserts that the independently computed values agree within the fixture tolerance.</summary>
    /// <param name="expected">The input expected.</param>
    /// <param name="actual">The input actual.</param>
    /// <param name="tolerance">The input tolerance.</param>
    /// <returns>The computed mathematical result.</returns>
    private static async Task Close(double expected, double actual, double tolerance = AssertionTolerance) => await Assert.That(Math.Abs(expected - actual) <= tolerance).IsTrue();

    /// <summary>Asserts that the independently computed values agree within the fixture tolerance.</summary>
    /// <param name="expected">The input expected.</param>
    /// <param name="actual">The input actual.</param>
    /// <returns>The computed mathematical result.</returns>
    private static async Task Close(Point3D expected, Point3D actual)
    {
        await Close(expected.X, actual.X);
        await Close(expected.Y, actual.Y);
        await Close(expected.Z, actual.Z);
    }
}
