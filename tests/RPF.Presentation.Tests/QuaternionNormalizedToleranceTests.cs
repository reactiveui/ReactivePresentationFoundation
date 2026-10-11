// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF's strict quaternion normalization tolerance.</summary>
public sealed class QuaternionNormalizedToleranceTests
{
    /// <summary>A scalar whose squared magnitude is inside WPF's tolerance.</summary>
    private const double Inside = 1.0000000000000009;

    /// <summary>A scalar whose squared magnitude is exactly at WPF's tolerance.</summary>
    private const double Boundary = 1.0000000000000011;

    /// <summary>Only magnitudes strictly inside the tolerance count as normalized.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BoundaryIsExcluded()
    {
        await Assert.That(new Quaternion(0, 0, 0, Inside).IsNormalized).IsTrue();
        await Assert.That(new Quaternion(0, 0, 0, Boundary).IsNormalized).IsFalse();
        await Assert.That(Quaternion.Identity.IsNormalized).IsTrue();
        await Assert.That(new Quaternion(0, 0, 0, double.NaN).IsNormalized).IsFalse();
    }
}
