// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks inclusive point containment at floating-point boundaries.</summary>
public sealed class Rect3DPointContainmentTests
{
    /// <summary>Infinite upper bounds include positive infinity on each axis.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InfiniteUpperEdgesAreContained()
    {
        const double infinity = double.PositiveInfinity;
        var bounds = new Rect3D(0, 0, 0, infinity, infinity, infinity);
        await Assert.That(bounds.Contains(infinity, 0, 0)).IsTrue();
        await Assert.That(bounds.Contains(0, infinity, 0)).IsTrue();
        await Assert.That(bounds.Contains(new Point3D(0, 0, infinity))).IsTrue();
        await Assert.That(bounds.Contains(double.NaN, 0, 0)).IsFalse();
    }

    /// <summary>Containment compares against the upper edge even when subtraction loses precision.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LargeFiniteExtentDoesNotIncludeValuesBeyondItsUpperEdge()
    {
        var bounds = new Rect3D(-double.MaxValue, 0, 0, double.MaxValue, 1, 1);
        await Assert.That(bounds.Contains(0, 0, 0)).IsTrue();
        await Assert.That(bounds.Contains(1, 0, 0)).IsFalse();
    }
}
