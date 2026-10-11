// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Parses comma-separated HarfBuzz feature strings once per distinct text.</summary>
internal static class SkiaFeatureParser
{
    /// <summary>Bounds the number of distinct feature texts that are retained.</summary>
    private const int Capacity = 64;

    /// <summary>Synchronizes the parsed features.</summary>
    private static readonly FontCacheLock Gate = new();

    /// <summary>Stores parsed features by their text.</summary>
    private static readonly Dictionary<string, HarfBuzzSharp.Feature[]> Parsed = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Parses features, skipping entries HarfBuzz does not accept.</summary>
    /// <param name="features">The feature text, such as <c>dlig,ss01</c>.</param>
    /// <returns>The features, or null when there are none.</returns>
    internal static HarfBuzzSharp.Feature[]? Parse(string? features)
    {
        if (string.IsNullOrWhiteSpace(features))
        {
            return null;
        }

        lock (Gate)
        {
            if (Parsed.TryGetValue(features, out var cached))
            {
                return cached;
            }
        }

        List<HarfBuzzSharp.Feature> result = [];
        foreach (var entry in features.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (HarfBuzzSharp.Feature.TryParse(entry, out var feature))
            {
                result.Add(feature);
            }
        }

        var parsed = result.Count == 0 ? null : result.ToArray();
        lock (Gate)
        {
            if (parsed is not null && Parsed.Count < Capacity)
            {
                Parsed[features] = parsed;
            }
        }

        return parsed;
    }
}
