// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Shares short single-face layouts between measure, shaping and rendering.</summary>
internal sealed partial class SkiaTextLayout
{
    /// <summary>The number of complete layouts retained in insertion order.</summary>
    private const int RetainedLayoutCount = 128;

    /// <summary>The largest text or feature string stored by a layout key.</summary>
    private const int MaximumRetainedTextLength = 128;

    /// <summary>The largest glyph array referenced by a retained layout.</summary>
    private const int MaximumRetainedGlyphs = 256;

    /// <summary>Protects the published immutable layouts, not font discovery or shaping.</summary>
    private static readonly FontCacheLock LayoutGate = new();

    /// <summary>Indexes the complete layout by its resolved native face and shaping inputs.</summary>
    private static readonly Dictionary<LayoutKey, SkiaTextLayout> Layouts = [];

    /// <summary>Bounds retention even when applications display a stream of distinct text.</summary>
    private static readonly Queue<LayoutKey> LayoutOrder = new();

    /// <summary>Whether layout used only the primary face, without fallback dependency or temporary face ownership.</summary>
    private bool _isSinglePrimaryRun;

    /// <summary>Whether other callers can reuse this layout and its cluster positions.</summary>
    private bool _isRetained;

    /// <summary>The privately retained logical cluster positions, when requested by a caller.</summary>
    private List<TextCluster>? _retainedClusters;

    /// <summary>Gets whether this immutable layout is safe and small enough to retain.</summary>
    private bool CanRetain => _isSinglePrimaryRun && _runs[0].Result.Codepoints.Length <= MaximumRetainedGlyphs;

    /// <summary>Gets a retained complete layout.</summary>
    /// <param name="key">The shaping inputs.</param>
    /// <returns>The immutable layout, or null on a miss.</returns>
    private static SkiaTextLayout? FindLayout(in LayoutKey key)
    {
        lock (LayoutGate)
        {
            return Layouts.GetValueOrDefault(key);
        }
    }

    /// <summary>Publishes an immutable layout or reuses a concurrent result.</summary>
    /// <param name="key">The shaping inputs.</param>
    /// <param name="layout">The newly shaped primary-face layout.</param>
    /// <returns>The layout to use.</returns>
    private static SkiaTextLayout RetainLayout(in LayoutKey key, SkiaTextLayout layout)
    {
        lock (LayoutGate)
        {
            if (Layouts.TryGetValue(key, out var published))
            {
                return published;
            }

            if (Layouts.Count == RetainedLayoutCount)
            {
                _ = Layouts.Remove(LayoutOrder.Dequeue());
            }

            layout._isRetained = true;
            Layouts.Add(key, layout);
            LayoutOrder.Enqueue(key);
            return layout;
        }
    }

    /// <summary>Shapes using the already resolved primary face.</summary>
    /// <param name="text">The complete text run.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="request">The font request used when finding fallback faces.</param>
    /// <param name="resolved">The resolved primary face and adjustments.</param>
    /// <param name="options">The shaping options.</param>
    /// <returns>The newly shaped layout.</returns>
    private static SkiaTextLayout CreateUncached(string text, double fontSize, Typeface request, SkiaResolvedFont resolved, in RPF.Media.TextShapingOptions options)
    {
        var layout = new SkiaTextLayout();
        try
        {
            layout._features = SkiaFeatureParser.Parse(options.Features);
            layout._featureKey = layout._features is null ? null : options.Features;
            layout._language = options.Language;
            layout._displayScale = options.DisplayPixelsPerDip;
            layout.Initialize(text, fontSize, request, resolved, options.IsRightToLeft);
            return layout;
        }
        catch
        {
            layout.Dispose();
            throw;
        }
    }

    /// <summary>Builds the logical cluster positions for a shaped run.</summary>
    /// <param name="text">The text that was shaped.</param>
    /// <returns>The UTF-16 clusters in logical order.</returns>
    private List<TextCluster> BuildClusters(string text)
    {
        var clusters = new List<TextCluster>();
        foreach (var run in _runs)
        {
            var offsets = Utf8OffsetMap.Create(text.AsSpan(run.Start, run.Length));
            var positions = new SortedDictionary<int, ClusterBounds>();
            for (var index = 0; index < run.Result.Clusters.Length; index++)
            {
                var start = offsets[(int)run.Result.Clusters[index]];
                var x = run.Result.Points[index].X;
                var end = index + 1 < run.Result.Points.Length ? run.Result.Points[index + 1].X : run.Result.Width;
                if (positions.TryGetValue(start, out var bounds))
                {
                    positions[start] = new(Math.Min(bounds.Start, x), Math.Max(bounds.End, end));
                }
                else
                {
                    positions.Add(start, new(x, end));
                }
            }

            var logical = new List<KeyValuePair<int, ClusterBounds>>(positions);
            for (var index = 0; index < logical.Count; index++)
            {
                var entry = logical[index];
                var end = index + 1 < logical.Count ? logical[index + 1].Key : run.Length;
                clusters.Add(new(run.Start + entry.Key, end - entry.Key, run.X + entry.Value.Start, Math.Max(0, entry.Value.End - entry.Value.Start), IsRightToLeft));
            }
        }

        return clusters;
    }

    /// <summary>Identifies a short layout that does not consult fallback.</summary>
    /// <param name="Text">The complete run.</param>
    /// <param name="FontSize">The font size.</param>
    /// <param name="Font">The native face and style adjustments.</param>
    /// <param name="Shaping">The optional direction override and the OpenType feature string.</param>
    /// <param name="Context">The language of the text and the display scale of its advances.</param>
    private readonly record struct LayoutKey(
        string Text,
        double FontSize,
        SkiaResolvedFont Font,
        (bool? Direction, string? Features) Shaping,
        (string? Language, double DisplayScale) Context);
}
