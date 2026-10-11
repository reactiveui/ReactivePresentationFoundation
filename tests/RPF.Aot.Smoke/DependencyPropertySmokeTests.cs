// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Smoke;

/// <summary>Exercises dependency property registration and validation in the RPF Native AOT smoke application.</summary>
public sealed class DependencyPropertySmokeTests
{
    /// <summary>The count assigned through the CLR property wrapper.</summary>
    private const int AssignedCount = 7;

    /// <summary>The largest value that the bounded property's validation callback accepts.</summary>
    private const int AcceptedBoundedValue = 9;

    /// <summary>A value that the bounded property's validation callback rejects.</summary>
    private const int RejectedBoundedValue = AcceptedBoundedValue + 1;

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

    /// <summary>Checks that a value of the wrong CLR type is rejected with an argument exception and the stored value is kept.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetValueRejectsWrongTypeAndKeepsStoredValue()
    {
        var owner = new SmokeOwner { Count = AssignedCount };
        await Assert.That(() => owner.SetValue(SmokeOwner.CountProperty, "not a count")).ThrowsExactly<ArgumentException>();
        await Assert.That(owner.Count).IsEqualTo(AssignedCount);
    }

    /// <summary>Checks that a value rejected by the validation callback raises an argument exception and the stored value is kept.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetValueRejectsValueFailingValidateValueCallback()
    {
        var owner = new SmokeOwner { Bounded = AcceptedBoundedValue };
        await Assert.That(() => owner.SetValue(SmokeOwner.BoundedProperty, RejectedBoundedValue)).ThrowsExactly<ArgumentException>();
        await Assert.That(owner.Bounded).IsEqualTo(AcceptedBoundedValue);
    }
}
