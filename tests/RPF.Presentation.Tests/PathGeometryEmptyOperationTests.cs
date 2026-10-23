// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks WPF's early returns for empty path operations.</summary>
public sealed class PathGeometryEmptyOperationTests
{
    /// <summary>Appending an empty source does not touch even a frozen destination.</summary>
    /// <param name="frozen">Whether to freeze the destination.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AddingEmptyGeometryDoesNotCreateFigures(bool frozen)
    {
        PathGeometry destination = new() { Figures = null! };
        if (frozen)
        {
            destination.Freeze();
        }

        destination.AddGeometry(new PathGeometry());
        destination.AddGeometry(new GeometryGroup());
        await Assert.That(destination.Figures).IsNull();
    }

    /// <summary>Empty paths return zero vectors before inspecting the progress argument.</summary>
    /// <param name="progress">The fraction supplied by the caller.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    [Arguments(-1D)]
    [Arguments(0D)]
    [Arguments(1D)]
    public async Task EmptyLengthQueryReturnsZero(double progress)
    {
        PathGeometry path = new();
        path.GetPointAtFractionLength(progress, out Point point, out Point tangent);
        await Assert.That(point).IsEqualTo(default(Point));
        await Assert.That(tangent).IsEqualTo(default(Point));
    }
}
