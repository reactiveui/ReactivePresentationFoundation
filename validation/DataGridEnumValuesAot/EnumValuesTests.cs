// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace RPF.DataGridEnumValuesAot.Tests;

/// <summary>Checks typed enum arrays without dynamic array construction.</summary>
public sealed class EnumValuesTests
{
    /// <summary>Signed values and aliases exercise the runtime's ordering rules.</summary>
    public enum Choice
    {
        /// <summary>The zero value.</summary>
        Zero = 0,
        /// <summary>A positive value.</summary>
        Positive = 1,
        /// <summary>An alias.</summary>
        Alias = Positive,
        /// <summary>A negative value.</summary>
        Negative = -1,
    }

    /// <summary>An intentionally unregistered enum.</summary>
    public enum OtherChoice
    {
        /// <summary>The first value.</summary>
        First,
    }

    /// <summary>Registered values keep the exact array type, runtime ordering and independent copies.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredValuesMatchRuntime()
    {
        await Assert.That(System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        DataGridEnumValuesRegistration<Choice>.Register();
        DataGridEnumValuesRegistration<Choice>.Register();
        var first = DataGridEnumValuesRegistry.GetValues(typeof(Choice));
        var second = DataGridEnumValuesRegistry.GetValues(typeof(Choice));
        await Assert.That(first.GetType()).IsEqualTo(typeof(Choice[]));
        await Assert.That(((Choice[])first).SequenceEqual(Enum.GetValues<Choice>())).IsTrue();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        ((Choice[])first)[0] = Choice.Negative;
        await Assert.That(((Choice[])second).SequenceEqual(Enum.GetValues<Choice>())).IsTrue();
    }

    /// <summary>A missing enum registration fails explicitly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredEnumFails() =>
        await Assert.That(static () => DataGridEnumValuesRegistry.GetValues(typeof(OtherChoice))).Throws<InvalidOperationException>();
}
