// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace NameCompatibilityFixture;

/// <summary>Measures repeated Name getters and fallback name lookups without changing the behavior fixture.</summary>
public static class LookupProbe
{
    /// <summary>The measured lookup count.</summary>
    private const int Iterations = 4096;

    /// <summary>The observed element name.</summary>
    private const string LookupName = "LookupName";

    /// <summary>Returns allocated bytes only after checking every lookup resolves the same named element.</summary>
    /// <returns>The measured thread allocation.</returns>
    public static int Measure()
    {
        var element = new Border { Name = LookupName };
        for (var warmup = 0; warmup < Iterations; warmup++)
        {
            _ = element.Name;
            _ = element.FindName(LookupName);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        var matching = 0;
        for (var index = 0; index < Iterations; index++)
        {
            matching += element.Name == LookupName && ReferenceEquals(element.FindName(LookupName), element) ? 1 : 0;
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        return matching == Iterations ? checked((int)allocated) : -1;
    }
}
