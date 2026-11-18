// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks the calculated extents of unions at floating-point boundaries.</summary>
public sealed class Rect3DUnionPrecisionTests
{
    /// <summary>A coordinate where adding one rounds to the original value.</summary>
    private const double LargeCoordinate = 1e16;

    /// <summary>Each extent follows its rounded endpoints, including the static overload.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LargeCoordinatesUseRoundedEndpoints()
    {
        var bounds = new Rect3D(LargeCoordinate, LargeCoordinate, LargeCoordinate, 1, 1, 1);
        var united = Rect3D.Union(bounds, bounds);
        await Assert.That(united.SizeX).IsEqualTo(0);
        await Assert.That(united.SizeY).IsEqualTo(0);
        await Assert.That(united.SizeZ).IsEqualTo(0);
        await Assert.That(united.X).IsEqualTo(LargeCoordinate);
        bounds.Union(new Point3D(LargeCoordinate, LargeCoordinate, LargeCoordinate));
        await Assert.That(bounds.SizeX).IsEqualTo(0);
    }

    /// <summary>Ordinary disjoint bounds still produce their enclosing extents.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FiniteDisjointBoundsAreEnclosed()
    {
        const double farEdge = 3;
        var bounds = new Rect3D(0, 0, 0, 1, 1, 1);
        bounds.Union(new Rect3D(farEdge, farEdge, farEdge, 1, 1, 1));
        await Assert.That(bounds.SizeX).IsEqualTo(farEdge + 1);
        await Assert.That(bounds.SizeY).IsEqualTo(farEdge + 1);
        await Assert.That(bounds.SizeZ).IsEqualTo(farEdge + 1);
    }

    /// <summary>Infinite point coordinates produce NaN extents when treated as two identical endpoints.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InfinitePointProducesNaNOnItsAxis()
    {
        const double infinity = double.PositiveInfinity;
        var x = Rect3D.Union(Rect3D.Empty, new Point3D(infinity, 0, 0));
        var y = Rect3D.Union(Rect3D.Empty, new Point3D(0, -infinity, 0));
        var z = Rect3D.Union(Rect3D.Empty, new Point3D(0, 0, infinity));
        await Assert.That(double.IsNaN(x.SizeX)).IsTrue();
        await Assert.That(x.SizeY).IsEqualTo(0);
        await Assert.That(double.IsNaN(y.SizeY)).IsTrue();
        await Assert.That(double.IsNaN(z.SizeZ)).IsTrue();
        var finite = new Rect3D(0, 0, 0, 1, 1, 1);
        finite.Union(new Point3D(infinity, 0, 0));
        await Assert.That(double.IsNaN(finite.SizeX)).IsTrue();
    }
}
