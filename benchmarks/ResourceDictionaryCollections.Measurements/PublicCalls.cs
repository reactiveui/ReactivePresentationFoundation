// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;

namespace ResourceDictionaryCollections.Measurements;

/// <summary>Runs fixed ordinary operations before and after correcting the getter ABI.</summary>
public static class PublicCalls
{
    /// <summary>Measures real getter reads, collection reads, lookup and paired collection mutations.</summary>
    /// <returns>The genuine host success marker after final state validation.</returns>
    public static int Ordinary()
    {
        var owner = new ResourceDictionary();
        var value = new object();
        var child = new ResourceDictionary { ["entry"] = value };
        var extra = new ResourceDictionary();
        var getter = typeof(ResourceDictionary).GetProperty("MergedDictionaries")!.GetMethod!.CreateDelegate<Func<ResourceDictionary, object>>();
        var collection = (Collection<ResourceDictionary>)getter(owner);
        collection.Add(child);
        var local = new ResourceDictionary { ["entry"] = value };
        Measure("getter-delegate", () => GC.KeepAlive(getter(owner)));
        Measure("collection-read", () => GC.KeepAlive(collection[collection.Count - 1]));
        Measure("local-lookup", () => GC.KeepAlive(local["entry"]));
        Measure("merged-lookup", () => GC.KeepAlive(owner["entry"]));
        Measure("add-remove-pair", () => { collection.Add(extra); collection.RemoveAt(1); });
        return collection.Count == 1 && ReferenceEquals(collection[0], child) && ReferenceEquals(owner["entry"], value) ? 31 : 1;
    }

    /// <summary>Measures bounded actual operations after a fixed warmup.</summary>
    /// <param name="name">The workload name.</param>
    /// <param name="operation">The already constructed typed operation.</param>
    private static void Measure(string name, Action operation)
    {
        const int Warmup = 256;
        const int Iterations = 16384;
        for (var i = 0; i < Warmup; i++) operation();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var i = 0; i < Iterations; i++) operation();
        var elapsed = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"MERGED-COLLECTION-MEASURE {name} iterations={Iterations} bytes={allocated} bytesPerOp={(double)allocated / Iterations} ticks={elapsed} frequency={Stopwatch.Frequency}"));
    }
}
