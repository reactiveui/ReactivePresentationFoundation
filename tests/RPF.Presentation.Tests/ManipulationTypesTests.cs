// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies manipulation pivot and velocity value types.</summary>
public sealed class ManipulationTypesTests
{
    /// <summary>The pivot radius used by the constructor and setter checks.</summary>
    private const double PivotRadius = 6;

    /// <summary>The rotation velocity used by the velocity check.</summary>
    private const double AngularVelocity = 0.5;

    /// <summary>The pivot center used by the constructor and setter checks.</summary>
    private static readonly Point PivotCenter = new(4, 5);

    /// <summary>The translation velocity used by the velocity check.</summary>
    private static readonly Vector LinearVelocity = new(1, 0);

    /// <summary>The scale velocity used by the velocity check.</summary>
    private static readonly Vector ExpansionVelocity = new(0, 2);

    /// <summary>A default pivot has a zero center and radius, and both values remain writable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultPivotIsZeroAndWritable()
    {
        var pivot = new ManipulationPivot();
        await Assert.That(pivot.Center).IsEqualTo(default(Point));
        await Assert.That(pivot.Radius).IsEqualTo(0D);
        pivot.Center = PivotCenter;
        pivot.Radius = PivotRadius;
        await Assert.That(pivot.Center).IsEqualTo(PivotCenter);
        await Assert.That(pivot.Radius).IsEqualTo(PivotRadius);
    }

    /// <summary>The pivot constructor stores its center and radius.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PivotConstructorStoresCenterAndRadius()
    {
        var pivot = new ManipulationPivot(PivotCenter, PivotRadius);
        await Assert.That(pivot.Center).IsEqualTo(PivotCenter);
        await Assert.That(pivot.Radius).IsEqualTo(PivotRadius);
    }

    /// <summary>The velocity constructor stores the three manipulation velocities unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VelocitiesStoreLinearAngularAndExpansion()
    {
        var velocities = new ManipulationVelocities(LinearVelocity, AngularVelocity, ExpansionVelocity);
        await Assert.That(velocities.LinearVelocity).IsEqualTo(LinearVelocity);
        await Assert.That(velocities.AngularVelocity).IsEqualTo(AngularVelocity);
        await Assert.That(velocities.ExpansionVelocity).IsEqualTo(ExpansionVelocity);
    }
}
