// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ResourceValueHooks.Measurements;

/// <summary>Measures identical typed resource requests on independently staged runtimes.</summary>
public static class PublicCalls
{
    /// <summary>Measures ordinary operations supported by both runtimes.</summary>
    /// <returns>The host success marker.</returns>
    public static int Ordinary()
    {
        const int Iterations = 16384;
        var value = new object();
        var local = new ResourceDictionary { ["entry"] = value };
        var deep = new ResourceDictionary();
        var cursor = deep;
        for (var index = 0; index < 12; index++)
        {
            var child = new ResourceDictionary();
            AddMerged(cursor, child);
            cursor = child;
        }

        cursor["entry"] = value;
        var target = new TextBlock();
        target.Resources["text"] = "stable";
        target.SetResourceReference(TextBlock.TextProperty, "text");
        Measure("local", Iterations, () => local["entry"]);
        Measure("merged-depth12", Iterations, () => deep["entry"]);
        Measure("warm-dynamic", Iterations, () => target.GetValue(TextBlock.TextProperty));
        return 31;
    }

    /// <summary>Measures the operational override and actual cache permission consumers.</summary>
    /// <returns>The success marker or unsupported marker on the baseline.</returns>
    public static int Hooks()
    {
        const int Iterations = 4096;
        var dictionary = new HookDictionary();
        dictionary["text"] = "stored";
        if (!Equals(dictionary["text"], "substituted"))
        {
            Console.WriteLine("RESOURCE-HOOK-MEASURE unsupported: override dispatch absent");
            return 1;
        }

        var target = new TextBlock();
        AddMerged(target.Resources, dictionary);
        target.SetResourceReference(TextBlock.TextProperty, "text");
        Measure("hook-direct", Iterations, () => dictionary["text"]);
        Measure("hook-cache-true", Iterations, () => target.GetValue(TextBlock.TextProperty));
        dictionary.Cache = false;
        dictionary["text"] = "stored";
        Measure("hook-cache-false", Iterations, () => target.GetValue(TextBlock.TextProperty));
        return 31;
    }

    /// <summary>Stages collection setup around a preexisting return-type ABI difference.</summary>
    private static void AddMerged(ResourceDictionary owner, ResourceDictionary child) =>
        ((System.Collections.IList)typeof(ResourceDictionary).GetProperty("MergedDictionaries")!.GetValue(owner)!).Add(child);

    /// <summary>Runs a fixed warmup and reports actual thread allocation and elapsed ticks.</summary>
    private static void Measure(string name, int iterations, Func<object?> operation)
    {
        for (var index = 0; index < 128; index++)
        {
            GC.KeepAlive(operation());
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++)
        {
            GC.KeepAlive(operation());
        }

        var ticks = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"RESOURCE-HOOK-MEASURE {name} iterations={iterations} bytes={bytes} bytesPerOp={(double)bytes / iterations} ticks={ticks} frequency={Stopwatch.Frequency}"));
    }

    /// <summary>Uses the genuine protected WPF extension point.</summary>
    private sealed class HookDictionary : ResourceDictionary
    {
        /// <summary>Gets or sets permission to retain the transformed value.</summary>
        internal bool Cache { get; set; } = true;

        /// <inheritdoc/>
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            base.OnGettingValue(key, ref value, out canCache);
            value = "substituted";
            canCache = Cache;
        }
    }
}
