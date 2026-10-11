// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace Matrix3DProjectiveOracle;

/// <summary>Checks the native WPF behavior of projective transforms.</summary>
public class Matrix3DProjectiveTests
{
    /// <summary>Input X coordinate.</summary>
    private const double Two = 2;

    /// <summary>Input Y coordinate.</summary>
    private const double Four = 4;

    /// <summary>Positive W fixture.</summary>
    private const double Eight = 8;

    /// <summary>Expected projected X coordinate.</summary>
    private const double Quarter = 0.25;

    /// <summary>Expected projected Y coordinate.</summary>
    private const double Half = 0.5;

    /// <summary>Number of array fixtures.</summary>
    private const int Count = 3;

    /// <summary>Checks positive, negative and zero homogeneous coordinates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointTransformProjectsHomogeneousCoordinates()
    {
        var matrix = Projection();
        await Assert.That(matrix.Transform(new Point3D(Two, Four, Eight))).IsEqualTo(new(Quarter, Half, 1));
        await Assert.That(matrix.Transform(new Point3D(Two, Four, -Two))).IsEqualTo(new(-1, -Two, 1));
        var zero = matrix.Transform(new Point3D(Two, 0, 0));
        await Assert.That(double.IsPositiveInfinity(zero.X)).IsTrue();
        await Assert.That(double.IsNaN(zero.Y)).IsTrue();
        await Assert.That(double.IsNaN(zero.Z)).IsTrue();
    }

    /// <summary>Checks point arrays are transformed in place and null arrays are accepted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ArrayTransformsAcceptNullAndProjectPoints()
    {
        var matrix = Projection();
        Point3D[] points = [new(Two, Four, Eight), new(Two, Four, -Two), new(Two, 0, 0)];
        matrix.Transform(points);
        await Assert.That(points[0]).IsEqualTo(new(Quarter, Half, 1));
        await Assert.That(points[1]).IsEqualTo(new(-1, -Two, 1));
        await Assert.That(double.IsPositiveInfinity(points[2].X)).IsTrue();
        await Assert.That(double.IsNaN(points[2].Y)).IsTrue();
        await Assert.That(double.IsNaN(points[2].Z)).IsTrue();

        matrix.Transform((Point3D[])null!);
        matrix.Transform((Point4D[])null!);
        matrix.Transform((Vector3D[])null!);
        await Assert.That(points.Length).IsEqualTo(Count);
    }

    /// <summary>Checks that TryTransform succeeds even when homogeneous W is zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MatrixTransformTryTransformSucceedsForProjectivePoints()
    {
        var transform = new MatrixTransform3D(Projection());
        await Assert.That(transform.TryTransform(new(Two, Four, -Two), out var negative)).IsTrue();
        await Assert.That(negative).IsEqualTo(new(-1, -Two, 1));
        GeneralTransform3D general = transform;
        await Assert.That(general.TryTransform(new(Two, 0, 0), out var zero)).IsTrue();
        await Assert.That(double.IsPositiveInfinity(zero.X)).IsTrue();
        await Assert.That(double.IsNaN(zero.Y)).IsTrue();
        await Assert.That(double.IsNaN(zero.Z)).IsTrue();
    }

    /// <summary>Checks that explicit identity performs arithmetic on infinite coordinates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IdentityTransformsPreserveDistinguishedIdentityBehavior()
    {
        Matrix3D distinguished = default;
        var explicitIdentity = ExplicitIdentity();
        Point3D point = new(double.PositiveInfinity, 1, Two);
        Vector3D vector = new(double.PositiveInfinity, 1, Two);
        Point4D homogeneous = new(double.PositiveInfinity, 1, Two, 1);

        var defaultPoint = distinguished.Transform(point);
        var defaultVector = distinguished.Transform(vector);
        var defaultHomogeneous = distinguished.Transform(homogeneous);
        await Assert.That(defaultPoint.Y).IsEqualTo(1);
        await Assert.That(defaultPoint.Z).IsEqualTo(Two);
        await Assert.That(defaultVector.Y).IsEqualTo(1);
        await Assert.That(defaultVector.Z).IsEqualTo(Two);
        await Assert.That(defaultHomogeneous.Y).IsEqualTo(1);
        await Assert.That(defaultHomogeneous.Z).IsEqualTo(Two);
        await Assert.That(defaultHomogeneous.W).IsEqualTo(1);

        var explicitPoint = explicitIdentity.Transform(point);
        var explicitVector = explicitIdentity.Transform(vector);
        var explicitHomogeneous = explicitIdentity.Transform(homogeneous);
        await Assert.That(double.IsPositiveInfinity(explicitPoint.X)).IsTrue();
        await Assert.That(double.IsNaN(explicitPoint.Y)).IsTrue();
        await Assert.That(double.IsNaN(explicitPoint.Z)).IsTrue();
        await Assert.That(double.IsPositiveInfinity(explicitVector.X)).IsTrue();
        await Assert.That(double.IsNaN(explicitVector.Y)).IsTrue();
        await Assert.That(double.IsNaN(explicitVector.Z)).IsTrue();
        await Assert.That(double.IsPositiveInfinity(explicitHomogeneous.X)).IsTrue();
        await Assert.That(double.IsNaN(explicitHomogeneous.Y)).IsTrue();
        await Assert.That(double.IsNaN(explicitHomogeneous.Z)).IsTrue();
        await Assert.That(double.IsNaN(explicitHomogeneous.W)).IsTrue();
    }

    /// <summary>Checks the sign of zero survives only the distinguished identity fast path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IdentityTransformsDistinguishNegativeZero()
    {
        Matrix3D distinguished = default;
        var explicitIdentity = ExplicitIdentity();
        var negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
        Point3D point = new(negativeZero, 0, 0);
        Vector3D vector = new(negativeZero, 0, 0);
        Point4D homogeneous = new(negativeZero, 0, 0, 1);

        await Assert.That(BitConverter.DoubleToInt64Bits(distinguished.Transform(point).X)).IsEqualTo(long.MinValue);
        await Assert.That(BitConverter.DoubleToInt64Bits(distinguished.Transform(vector).X)).IsEqualTo(long.MinValue);
        await Assert.That(BitConverter.DoubleToInt64Bits(distinguished.Transform(homogeneous).X)).IsEqualTo(long.MinValue);
        await Assert.That(BitConverter.DoubleToInt64Bits(explicitIdentity.Transform(point).X)).IsEqualTo(0L);
        await Assert.That(BitConverter.DoubleToInt64Bits(explicitIdentity.Transform(vector).X)).IsEqualTo(0L);
        await Assert.That(BitConverter.DoubleToInt64Bits(explicitIdentity.Transform(homogeneous).X)).IsEqualTo(0L);
    }

    /// <summary>Checks that querying identity caches the distinguished identity state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsIdentityCachesTheDistinguishedIdentity()
    {
        var matrix = ExplicitIdentity();
        await Assert.That(matrix.IsIdentity).IsTrue();
        var point = matrix.Transform(new Point3D(double.PositiveInfinity, 1, Two));
        await Assert.That(double.IsPositiveInfinity(point.X)).IsTrue();
        await Assert.That(point.Y).IsEqualTo(1);
        await Assert.That(point.Z).IsEqualTo(Two);
    }

    /// <summary>Checks that same-value setters materialize identity and SetIdentity restores the fast path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IdentitySettersMaterializeAndSetIdentityResets()
    {
        Matrix3D diagonal = default;
        diagonal.M11 = 1;
        Matrix3D offDiagonal = default;
        offDiagonal.M12 = 0;
        Point3D input = new(double.PositiveInfinity, 1, Two);
        await Assert.That(double.IsNaN(diagonal.Transform(input).Y)).IsTrue();
        await Assert.That(double.IsNaN(offDiagonal.Transform(input).Y)).IsTrue();

        diagonal.SetIdentity();
        await Assert.That(diagonal.Transform(input).Y).IsEqualTo(1);
        await Assert.That(diagonal.IsIdentity).IsTrue();
        diagonal.M11 = 1;
        await Assert.That(double.IsNaN(diagonal.Transform(input).Y)).IsTrue();
    }

    /// <summary>Checks materializing a cached identity resets unmodified negative-zero fields.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetterResetsCachedIdentityComponents()
    {
        var matrix = ExplicitIdentity();
        matrix.M12 = BitConverter.Int64BitsToDouble(long.MinValue);
        await Assert.That(matrix.IsIdentity).IsTrue();
        await Assert.That(BitConverter.DoubleToInt64Bits(matrix.M12)).IsEqualTo(long.MinValue);
        matrix.M11 = 1;
        await Assert.That(BitConverter.DoubleToInt64Bits(matrix.M12)).IsEqualTo(0L);
    }

    /// <summary>Checks that IsAffine does not cache identity and identity caching affects only the copy read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IdentityCachingIsLocalAndIsAffineDoesNotCache()
    {
        var original = ExplicitIdentity();
        var copy = original;
        Point3D input = new(double.PositiveInfinity, 1, Two);
        await Assert.That(original.IsAffine).IsTrue();
        await Assert.That(double.IsNaN(original.Transform(input).Y)).IsTrue();
        await Assert.That(copy.IsIdentity).IsTrue();
        await Assert.That(copy.Transform(input).Y).IsEqualTo(1);
        await Assert.That(double.IsNaN(original.Transform(input).Y)).IsTrue();
    }

    /// <summary>Checks matrix multiplication bypasses arithmetic only for distinguished identity.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MatrixMultiplicationDistinguishesIdentityStorage()
    {
        Matrix3D distinguished = default;
        var explicitIdentity = ExplicitIdentity();
        var nonFinite = Matrix3D.Identity;
        nonFinite.M11 = double.PositiveInfinity;
        var leftFast = distinguished * nonFinite;
        var rightFast = nonFinite * distinguished;
        var leftArithmetic = explicitIdentity * nonFinite;
        var rightArithmetic = nonFinite * explicitIdentity;
        await Assert.That(leftFast.M21).IsEqualTo(0);
        await Assert.That(rightFast.M12).IsEqualTo(0);
        await Assert.That(double.IsNaN(leftArithmetic.M21)).IsTrue();
        await Assert.That(double.IsNaN(rightArithmetic.M12)).IsTrue();
    }

    /// <summary>Checks inversion preserves signed-zero storage when identity is cached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvertPreservesCachedIdentityComponents()
    {
        var matrix = ExplicitIdentity();
        matrix.M12 = BitConverter.Int64BitsToDouble(long.MinValue);
        await Assert.That(matrix.IsIdentity).IsTrue();
        matrix.Invert();
        await Assert.That(BitConverter.DoubleToInt64Bits(matrix.M12)).IsEqualTo(long.MinValue);
    }

    /// <summary>Checks formatting caches identity while GetHashCode preserves the current state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FormattingCachesIdentityButHashCodeDoesNot()
    {
        Point3D input = new(double.PositiveInfinity, 1, Two);
        var defaultFormat = ExplicitIdentity();
        await Assert.That(FormatValue(ref defaultFormat)).IsEqualTo("Identity");
        await Assert.That(defaultFormat.Transform(input).Y).IsEqualTo(1);

        var providerFormat = ExplicitIdentity();
        await Assert.That(providerFormat.ToString(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo("Identity");
        await Assert.That(providerFormat.Transform(input).Y).IsEqualTo(1);

        var hashed = ExplicitIdentity();
        await Assert.That(hashed.GetHashCode()).IsEqualTo(0);
        await Assert.That(double.IsNaN(hashed.Transform(input).Y)).IsTrue();
    }

    /// <summary>Checks each remaining diagonal component participates in identity detection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsIdentityRejectsDifferentDiagonalComponents()
    {
        var m22 = Matrix3D.Identity;
        m22.M22 = Two;
        var m33 = Matrix3D.Identity;
        m33.M33 = Two;
        var m44 = Matrix3D.Identity;
        m44.M44 = Two;
        await Assert.That(m22.IsIdentity).IsFalse();
        await Assert.That(m33.IsIdentity).IsFalse();
        await Assert.That(m44.IsIdentity).IsFalse();
    }

    /// <summary>Checks invariant formatted output for a nonidentity matrix.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FormattableFormatsNonIdentityWithInvariantCulture()
    {
        var matrix = Matrix3D.Identity;
        matrix.M22 = Two;
        IFormattable formattable = matrix;
        var formatted = formattable.ToString(null, System.Globalization.CultureInfo.InvariantCulture);
        await Assert.That(formatted).IsEqualTo("1,0,0,0,0,2,0,0,0,0,1,0,0,0,0,1");
    }

    /// <summary>Invokes the value type's parameterless formatting method without boxing.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to format.</param>
    /// <returns>The formatted value.</returns>
    private static string FormatValue<T>(ref T value)
        where T : struct => value.ToString()!;

    /// <summary>Constructs an identity matrix without marking it as distinguished.</summary>
    /// <returns>The explicitly constructed matrix.</returns>
    private static Matrix3D ExplicitIdentity() => new(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);

    /// <summary>Creates a matrix with W equal to the input Z coordinate.</summary>
    /// <returns>The projective matrix.</returns>
    private static Matrix3D Projection()
    {
        var matrix = Matrix3D.Identity;
        matrix.M34 = 1;
        matrix.M44 = 0;
        return matrix;
    }
}
