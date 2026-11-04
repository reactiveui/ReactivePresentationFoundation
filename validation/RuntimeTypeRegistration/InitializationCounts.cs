// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.RuntimeRegistration.Tests;

/// <summary>Keeps observable constructor counts outside the types whose initialization is being tested.</summary>
internal static class InitializationCounts
{
    /// <summary>Identifies the deliberately failed constructor.</summary>
    internal const string FailureMessage = "owner failed";

    /// <summary>Stores per-owner counts outside the owners being initialized.</summary>
    private static readonly ConcurrentDictionary<string, int> Counts = new(StringComparer.Ordinal);

    /// <summary>Reads the number of constructor executions for an owner.</summary>
    /// <param name="name">The exact owner name.</param>
    /// <returns>The constructor execution count.</returns>
    internal static int Get(string name) => Counts.TryGetValue(name, out var count) ? count : 0;

    /// <summary>Records a single constructor execution.</summary>
    /// <param name="name">The exact owner name.</param>
    internal static void Record(string name) => _ = Counts.AddOrUpdate(name, 1, static (_, count) => count + 1);

    /// <summary>Produces the failure whose cached CLR behavior the test observes.</summary>
    internal static void Fail()
    {
        Record("Failing");
        throw new InvalidOperationException(FailureMessage);
    }
}
