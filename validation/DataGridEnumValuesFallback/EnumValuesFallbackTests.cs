// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace RPF.DataGridEnumValuesFallback.Tests;

/// <summary>Checks the default enum column fallback.</summary>
public sealed class EnumValuesFallbackTests
{
    /// <summary>An enum without a registry entry.</summary>
    public enum Choice
    {
        /// <summary>The first value.</summary>
        First,
        /// <summary>The second value.</summary>
        Second,
    }

    /// <summary>Unregistered enum values retain their runtime array type and ordering.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredEnumUsesRuntimeValues()
    {
        await Assert.That(DataGridEnumValuesRegistry.DynamicCodeFallbackEnabled).IsTrue();
        var values = DataGridEnumValuesRegistry.GetValues(typeof(Choice));
        await Assert.That(values.GetType()).IsEqualTo(typeof(Choice[]));
        await Assert.That(((Choice[])values).SequenceEqual(Enum.GetValues<Choice>())).IsTrue();
    }
}
