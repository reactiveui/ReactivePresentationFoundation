// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Smoke;

/// <summary>Exercises dependency property registration after Native AOT publication.</summary>
public sealed class DependencyPropertySmokeTests
{
    /// <summary>The count assigned through the CLR property wrapper.</summary>
    private const int AssignedCount = 7;

    /// <summary>Checks that assigned values round-trip through the property system.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredPropertyRoundTripsValues()
    {
        var owner = new SmokeOwner();
        await Assert.That(owner.Count).IsEqualTo(0);
        owner.Count = AssignedCount;
        await Assert.That(owner.Count).IsEqualTo(AssignedCount);
        await Assert.That(owner.GetValue(SmokeOwner.CountProperty)).IsEqualTo(AssignedCount);
        await Assert.That(SmokeOwner.CountProperty.Name).IsEqualTo("Count");
        await Assert.That(SmokeOwner.CountProperty.PropertyType).IsEqualTo(typeof(int));
    }
}
