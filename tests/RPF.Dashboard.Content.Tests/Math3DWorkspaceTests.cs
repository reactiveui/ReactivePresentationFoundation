// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using OperationsDashboard.App;

namespace RPF.Dashboard.Content.Tests;

/// <summary>Checks the showcase's managed 3D mathematics example.</summary>
public sealed class Math3DWorkspaceTests
{
    /// <summary>The tolerance for calculated coordinates.</summary>
    private const double Tolerance = 1e-6;

    /// <summary>A quarter turn in degrees.</summary>
    private const double QuarterTurn = 90;

    /// <summary>Half a quarter turn in degrees.</summary>
    private const double HalfQuarterTurn = 45;

    /// <summary>The first expected coordinate.</summary>
    private const double Two = 2;

    /// <summary>The second expected coordinate.</summary>
    private const double Three = 3;

    /// <summary>The homogeneous vertical coordinate.</summary>
    private const double Four = 4;

    /// <summary>The third expected coordinate.</summary>
    private const double Five = 5;

    /// <summary>The fourth expected coordinate.</summary>
    private const double Six = 6;

    /// <summary>The fifth expected coordinate.</summary>
    private const double Seven = 7;

    /// <summary>The homogeneous depth in the perspective fixture.</summary>
    private const double Eight = 8;

    /// <summary>The first perspective-divided coordinate.</summary>
    private const double Quarter = 0.25;

    /// <summary>The second perspective-divided coordinate.</summary>
    private const double Half = 0.5;

    /// <summary>The lower bound of the near-parallel angle fixture in degrees.</summary>
    private const double NearParallelAngleLowerBound = 1.4e-14;

    /// <summary>The upper bound of the near-parallel angle fixture in degrees.</summary>
    private const double NearParallelAngleUpperBound = 1.45e-14;

    /// <summary>The sixth expected coordinate.</summary>
    private const double Twelve = 12;

    /// <summary>The seventh expected coordinate.</summary>
    private const double Thirteen = 13;

    /// <summary>The eighth expected coordinate.</summary>
    private const double Nineteen = 19;

    /// <summary>Centered rotation, array transformation, interpolation and inverse match independently calculated values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuarterTurnAndProjectiveRoundTrip()
    {
        var result = Math3DWorkspace.Calculate(QuarterTurn);
        await Assert.That(Math.Abs(result.Point.X - Two)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.Point.Y - Five)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.Vector.Y - Two)).IsLessThan(Tolerance);
        await Assert.That(result.Batch[0].X).IsEqualTo(Two);
        await Assert.That(result.Batch[0].Y).IsEqualTo(Six);
        await Assert.That(result.Batch[0].Z).IsEqualTo(Twelve);
        await Assert.That(Math.Abs(result.Halfway.Angle - HalfQuarterTurn)).IsLessThan(Tolerance);
        await Assert.That(result.HasInverse).IsTrue();
        await Assert.That(result.Projected.X).IsEqualTo(Seven);
        await Assert.That(result.Projected.Y).IsEqualTo(Thirteen);
        await Assert.That(result.Projected.Z).IsEqualTo(Nineteen);
        await Assert.That(result.Projected.W).IsEqualTo(Five);
        await Assert.That(Math.Abs(result.Restored.X - 1)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.Restored.Y - Two)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.Restored.Z - Three)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.Restored.W - 1)).IsLessThan(Tolerance);
    }

    /// <summary>Separate calculations do not share their mutable output arrays.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ArrayResultsAreIndependent()
    {
        var first = Math3DWorkspace.Calculate(0);
        var second = Math3DWorkspace.Calculate(0);
        first.Batch[0] = default;
        await Assert.That(ReferenceEquals(first.Batch, second.Batch)).IsFalse();
        await Assert.That(second.Batch[0].X).IsEqualTo(Two);
    }

    /// <summary>Three-dimensional projection divides by W while the four-dimensional result retains it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PerspectiveProjectionRetainsHomogeneousCoordinate()
    {
        var result = Math3DWorkspace.Calculate(0);
        await Assert.That(result.PerspectivePoint.X).IsEqualTo(Quarter);
        await Assert.That(result.PerspectivePoint.Y).IsEqualTo(Half);
        await Assert.That(result.PerspectivePoint.Z).IsEqualTo(1);
        await Assert.That(result.HomogeneousPoint.X).IsEqualTo(Two);
        await Assert.That(result.HomogeneousPoint.Y).IsEqualTo(Four);
        await Assert.That(result.HomogeneousPoint.Z).IsEqualTo(Eight);
        await Assert.That(result.HomogeneousPoint.W).IsEqualTo(Eight);
        await Assert.That(Math3DWorkspace.SubnormalVectorDivisionOverflows()).IsTrue();
        await Assert.That(Math3DWorkspace.NearParallelAngle()).IsGreaterThan(NearParallelAngleLowerBound);
        await Assert.That(Math3DWorkspace.NearParallelAngle()).IsLessThan(NearParallelAngleUpperBound);
    }

    /// <summary>The converter reads invariant text and the point formats with French separators.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PointConversionUsesInvariantInputAndFrenchOutput()
    {
        var point = Math3DWorkspace.ParsePoint("1.5,2.5,3.5");
        await Assert.That(Math3DWorkspace.FormatPointFrench(point)).IsEqualTo("1,5;2,5;3,5");
        await Assert.That(static () => Math3DWorkspace.ParsePoint("1,5;2,5;3,5")).Throws<FormatException>();
    }

    /// <summary>Unit cube boundaries are inclusive and empty bounds contain no bounds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BoundsIncludeTheirBoundaryAndExcludeEmpty()
    {
        await Assert.That(Math3DWorkspace.BoundsContain(0)).IsTrue();
        await Assert.That(Math3DWorkspace.BoundsContain(1)).IsTrue();
        await Assert.That(Math3DWorkspace.BoundsContain(Two)).IsFalse();
        await Assert.That(Math3DWorkspace.BoundsContainEmpty()).IsFalse();
        await Assert.That(Math3DWorkspace.EmptyContainsEmpty()).IsFalse();
        await Assert.That(Math3DWorkspace.UnboundedContainsInfinity()).IsTrue();
        await Assert.That(Math3DWorkspace.LargeCoordinateUnionWidth()).IsEqualTo(0);
        await Assert.That(Math3DWorkspace.InfinitePointUnionHasNaNWidth()).IsTrue();
        await Assert.That(Math3DWorkspace.IntersectionHasNegativeZeroWidth()).IsTrue();
    }
}
