// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace MetadataCompatibilityFixture;

/// <summary>Measures repeated resolved metadata lookups without changing the behavior fixture.</summary>
public static class LookupProbe
{
    /// <summary>The measured lookup count.</summary>
    private const int Iterations = 4096;

    /// <summary>Returns allocated bytes only after checking every lookup resolves the same inherited metadata.</summary>
    /// <returns>The measured thread allocation.</returns>
    public static int Measure()
    {
        var property = DependencyProperty.Register("MetadataLookupAllocation", typeof(int), typeof(DependencyObject), new(1));
        var metadata = property.GetMetadata(typeof(FrameworkElement));
        for (var warmup = 0; warmup < Iterations; warmup++)
        {
            _ = property.GetMetadata(typeof(FrameworkElement));
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        var matching = 0;
        for (var index = 0; index < Iterations; index++)
        {
            matching += ReferenceEquals(property.GetMetadata(typeof(FrameworkElement)), metadata) ? 1 : 0;
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        return matching == Iterations ? checked((int)allocated) : -1;
    }
}
