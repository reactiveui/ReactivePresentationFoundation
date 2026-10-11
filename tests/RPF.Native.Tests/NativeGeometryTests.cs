// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Native.Tests;

/// <summary>NativeGeometryTests verifies native rendering behavior.</summary>
public sealed class NativeGeometryTests
{
    /// <summary>Checks the loaded ABI and advertised geometry-only capability.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReportsGeometryOnly()
    {
        await Assert.That(NativeGeometry.AbiVersion).IsEqualTo(1U);
        await Assert.That(NativeGeometry.Capabilities).IsEqualTo(1U);
    }

    /// <summary>Checks rectangle edge, empty rectangle, and invalid point behavior.</summary>
    /// <param name = "width">Rectangle width.</param>
    /// <param name = "height">Rectangle height.</param>
    /// <param name = "px">Point horizontal coordinate.</param>
    /// <param name = "py">Point vertical coordinate.</param>
    /// <param name = "expected">Expected native status.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(10D, 10D, 0D, 0D, 1)]
    [Arguments(10D, 10D, 9D, 9D, 1)]
    [Arguments(10D, 10D, 10D, 0D, 0)]
    [Arguments(10D, 10D, 0D, 10D, 0)]
    [Arguments(10D, 10D, -1D, 0D, 0)]
    [Arguments(0D, 10D, 0D, 0D, 0)]
    [Arguments(-1D, 10D, 0D, 0D, -1)]
    [Arguments(10D, -1D, 0D, 0D, -1)]
    [Arguments(10D, 10D, double.NaN, 0D, -1)]
    [Arguments(10D, 10D, 0D, double.PositiveInfinity, -1)]
    public async Task ContainsHonorsGeometry(double width, double height, double px, double py, int expected) =>
        await Assert.That(NativeGeometry.Contains(0, 0, width, height, px, py)).IsEqualTo(expected);

    /// <summary>Rejects overflowing rectangle bounds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RejectsOverflowingBounds() => await Assert.That(NativeGeometry.Contains(double.MaxValue, 0, double.MaxValue, 1, 0, 0)).IsEqualTo(-1);
}
