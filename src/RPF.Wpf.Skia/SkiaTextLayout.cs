// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;

namespace RPF.Wpf.Skia;

/// <summary>Shares fallback selection and positioned glyphs across measurement and drawing.</summary>
internal sealed partial class SkiaTextLayout : IDisposable
{
    /// <summary>Bounds stack storage for temporary glyph data.</summary>
    private const int StackGlyphCapacity = 256;

    /// <summary>Owns temporary fallback faces after the process cache reaches capacity.</summary>
    private readonly List<SKTypeface> _ownedFaces = [];

    /// <summary>Stores shaped spans in logical text order.</summary>
    private readonly List<ShapedRun> _runs = [];

    /// <summary>Stores the maximum descent below the shared baseline.</summary>
    private float _descent;

    /// <summary>Stores the maximum interline leading.</summary>
    private float _leading;

    /// <summary>Stores the parsed OpenType features, or null for the defaults of the font.</summary>
    private HarfBuzzSharp.Feature[]? _features;

    /// <summary>Stores the canonical feature text that identifies the features in the shaping cache.</summary>
    private string? _featureKey;

    /// <summary>Initializes a new instance of the <see cref="SkiaTextLayout"/> class.</summary>
    private SkiaTextLayout()
    {
    }

    /// <summary>Gets the total shaped advance.</summary>
    internal double Width { get; private set; }

    /// <summary>Gets the common baseline offset.</summary>
    internal float Ascent { get; private set; }

    /// <summary>Gets the maximum font spacing.</summary>
    internal float Height { get; private set; }

    /// <summary>Gets or sets the original run direction.</summary>
    private bool IsRightToLeft { get; set; }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var face in _ownedFaces)
        {
            face.Dispose();
        }

        _ownedFaces.Clear();
    }

    /// <summary>Creates a layout and releases temporary faces if shaping fails.</summary>
    /// <param name="text">The complete text run.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="request">The requested font.</param>
    /// <param name="options">The direction and OpenType features; the default lets HarfBuzz guess the direction and keeps the font's features.</param>
    /// <returns>The owned layout.</returns>
    internal static SkiaTextLayout Create(string text, double fontSize, Typeface request, RPF.Media.TextShapingOptions options = default)
    {
        var layout = new SkiaTextLayout();
        try
        {
            layout._features = SkiaFeatureParser.Parse(options.Features);
            layout._featureKey = layout._features is null ? null : options.Features;
            layout.Initialize(text, fontSize, request, options.IsRightToLeft);
            return layout;
        }
        catch
        {
            layout.Dispose();
            throw;
        }
    }

    /// <summary>Projects native clusters into complete logical UTF-16 ranges.</summary>
    /// <param name="text">The original text.</param>
    /// <returns>The logical clusters with positioned advances.</returns>
    internal List<TextCluster> GetClusters(string text)
    {
        var clusters = new List<TextCluster>();
        foreach (var run in _runs)
        {
            var offsets = GetUtf8Offsets(text.AsSpan(run.Start, run.Length));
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

    /// <summary>Gets the glyph identifiers of every run, in run order and, within a run, in visual order.</summary>
    /// <returns>The glyph identifiers.</returns>
    internal List<uint> GetGlyphs()
    {
        List<uint> glyphs = [];
        foreach (var run in _runs)
        {
            glyphs.AddRange(run.Result.Codepoints);
        }

        return glyphs;
    }

    /// <summary>Computes visible glyph ink relative to the layout's top-left drawing origin.</summary>
    /// <param name="fontSize">The font size used by the positioned runs.</param>
    /// <returns>The union of visible glyph bounds, or an empty rectangle when no glyph paints ink.</returns>
    internal Rect GetInkBounds(double fontSize)
    {
        var capacity = GetMaximumGlyphCount();
        ushort[]? rentedGlyphs = null;
        SKRect[]? rentedBounds = null;
        Span<ushort> glyphBuffer = capacity <= StackGlyphCapacity ? stackalloc ushort[capacity] : rentedGlyphs = ArrayPool<ushort>.Shared.Rent(capacity);
        Span<SKRect> boundsBuffer = capacity <= StackGlyphCapacity ? stackalloc SKRect[capacity] : Span<SKRect>.Empty;
        try
        {
            if (capacity > StackGlyphCapacity)
            {
                rentedBounds = ArrayPool<SKRect>.Shared.Rent(capacity);
                boundsBuffer = rentedBounds;
            }

            var result = Rect.Empty;
            foreach (var run in _runs)
            {
                var count = run.Result.Codepoints.Length;
                if (count == 0)
                {
                    continue;
                }

                using var font = run.Font.CreateFont((float)fontSize);
                var glyphs = glyphBuffer[..count];
                CopyGlyphs(run, glyphs);
                var bounds = boundsBuffer[..count];
                font.GetGlyphWidths(glyphs, Span<float>.Empty, bounds);
                for (var index = 0; index < bounds.Length; index++)
                {
                    var ink = bounds[index];
                    if (ink.IsEmpty)
                    {
                        continue;
                    }

                    var position = run.Result.Points[index];
                    result.Union(new Rect(
                        run.X + position.X + ink.Left,
                        Ascent + position.Y + ink.Top,
                        ink.Width,
                        ink.Height));
                }
            }

            return result;
        }
        finally
        {
            if (rentedGlyphs is not null)
            {
                ArrayPool<ushort>.Shared.Return(rentedGlyphs);
            }

            if (rentedBounds is not null)
            {
                ArrayPool<SKRect>.Shared.Return(rentedBounds);
            }
        }
    }

    /// <summary>Draws the exact glyph positions used for measurement.</summary>
    /// <param name="canvas">The drawing surface.</param>
    /// <param name="x">The horizontal origin.</param>
    /// <param name="y">The top origin.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="paint">The foreground paint.</param>
    internal void Draw(SKCanvas canvas, float x, float y, float fontSize, SKPaint paint)
    {
        var capacity = GetMaximumGlyphCount();
        ushort[]? rentedGlyphs = null;
        Span<ushort> glyphBuffer = capacity <= StackGlyphCapacity ? stackalloc ushort[capacity] : rentedGlyphs = ArrayPool<ushort>.Shared.Rent(capacity);
        try
        {
            foreach (var run in _runs)
            {
                var count = run.Result.Codepoints.Length;
                if (count == 0)
                {
                    continue;
                }

                using var font = run.Font.CreateFont(fontSize);
                SkiaHintState.ApplyToFont(font);
                using var builder = new SKTextBlobBuilder();
                var glyphs = glyphBuffer[..count];
                CopyGlyphs(run, glyphs);
                builder.AddPositionedRun(glyphs, font, run.Result.Points);
                using var blob = builder.Build();
                canvas.DrawText(blob, x + (float)run.X, y + Ascent, paint);
            }
        }
        finally
        {
            if (rentedGlyphs is not null)
            {
                ArrayPool<ushort>.Shared.Return(rentedGlyphs);
            }
        }
    }

    /// <summary>Copies shaped glyph identifiers without changing checked conversion behavior.</summary>
    /// <param name="run">The positioned native run.</param>
    /// <param name="glyphs">The temporary glyph destination.</param>
    private static void CopyGlyphs(in ShapedRun run, Span<ushort> glyphs)
    {
        for (var index = 0; index < glyphs.Length; index++)
        {
            glyphs[index] = checked((ushort)run.Result.Codepoints[index]);
        }
    }

    /// <summary>Maps native UTF-8 clusters to UTF-16 offsets.</summary>
    /// <param name="text">The span's text.</param>
    /// <returns>The offset map.</returns>
    private static Dictionary<int, int> GetUtf8Offsets(ReadOnlySpan<char> text)
    {
        var offsets = new Dictionary<int, int>();
        var bytes = 0;
        var characters = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            offsets.Add(bytes, characters);
            bytes += rune.Utf8SequenceLength;
            characters += rune.Utf16SequenceLength;
        }

        offsets.Add(bytes, characters);
        return offsets;
    }

    /// <summary>Finds the scratch capacity shared by all runs without retaining drawing data during measurement.</summary>
    /// <returns>The largest shaped run's glyph count.</returns>
    private int GetMaximumGlyphCount()
    {
        var count = 0;
        foreach (var run in _runs)
        {
            count = Math.Max(count, run.Result.Codepoints.Length);
        }

        return count;
    }

    /// <summary>Builds a shaped layout.</summary>
    /// <param name="text">The complete text run.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="request">The requested font.</param>
    /// <param name="rightToLeft">The forced direction, or null to guess it from the text.</param>
    private void Initialize(string text, double fontSize, Typeface request, bool? rightToLeft)
    {
        var resolved = SkiaFontProvider.ResolveFont(request);
        using var primary = resolved.CreateFont((float)fontSize);
        Ascent = -primary.Metrics.Ascent;
        _descent = primary.Metrics.Descent;
        _leading = primary.Metrics.Leading;
        Height = primary.Spacing;
        using var direction = new HarfBuzzSharp.Buffer();
        direction.AddUtf8(text);
        direction.GuessSegmentProperties();
        if (rightToLeft is { } forced)
        {
            direction.Direction = forced ? HarfBuzzSharp.Direction.RightToLeft : HarfBuzzSharp.Direction.LeftToRight;
        }

        IsRightToLeft = direction.Direction == HarfBuzzSharp.Direction.RightToLeft;
        if (SkiaFontProvider.Covers(primary, text))
        {
            _runs.Add(new(0, text.Length, resolved, SkiaShapingCache.Shared.Shape(text, direction, primary, true, _features, _featureKey), 0));
        }
        else
        {
            AppendFallbackRuns(text, primary, resolved, request, fontSize, direction.Direction);
        }

        var x = 0.0;
        for (var index = 0; index < _runs.Count; index++)
        {
            var logical = IsRightToLeft ? _runs.Count - index - 1 : index;
            var run = _runs[logical];
            _runs[logical] = run with { X = x };
            x += run.Result.Width;
        }

        Width = x;
    }

    /// <summary>Coalesces adjacent graphemes selecting the same native face.</summary>
    /// <param name="text">The complete run.</param>
    /// <param name="primary">The primary native font.</param>
    /// <param name="resolved">The primary face and rendering adjustments.</param>
    /// <param name="request">The requested font.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="direction">The original run direction.</param>
    private void AppendFallbackRuns(string text, SKFont primary, SkiaResolvedFont resolved, Typeface request, double fontSize, HarfBuzzSharp.Direction direction)
    {
        var boundaries = System.Globalization.StringInfo.ParseCombiningCharacters(text);
        var start = 0;
        var selected = resolved;
        for (var index = 0; index < boundaries.Length; index++)
        {
            var end = index + 1 < boundaries.Length ? boundaries[index + 1] : text.Length;
            var grapheme = text.AsSpan(boundaries[index], end - boundaries[index]);
            var fallback = SkiaFontProvider.Covers(primary, grapheme) ? null : SkiaFontProvider.ResolveFallback(request, grapheme, _ownedFaces);
            var face = fallback ?? resolved;
            if (index > 0 && (face.Face.Handle != selected.Face.Handle || face.Style != selected.Style))
            {
                AppendRun(text, start, boundaries[index] - start, selected, fontSize, direction);
                start = boundaries[index];
            }

            selected = face;
        }

        AppendRun(text, start, text.Length - start, selected, fontSize, direction);
    }

    /// <summary>Shapes a span with the original direction and its selected face.</summary>
    /// <param name="text">The original run.</param>
    /// <param name="start">The UTF-16 start.</param>
    /// <param name="length">The UTF-16 length.</param>
    /// <param name="face">The selected face.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="direction">The original direction.</param>
    private void AppendRun(string text, int start, int length, SkiaResolvedFont face, double fontSize, HarfBuzzSharp.Direction direction)
    {
        using var font = face.CreateFont((float)fontSize);
        using var buffer = new HarfBuzzSharp.Buffer();
        var spanText = start == 0 && length == text.Length ? text : text[start..(start + length)];
        buffer.AddUtf8(spanText);
        buffer.GuessSegmentProperties();
        buffer.Direction = direction;
        var canCache = face.CanCacheShape;
        foreach (var ownedFace in _ownedFaces)
        {
            if (ReferenceEquals(ownedFace, face.Face))
            {
                canCache = false;
                break;
            }
        }

        _runs.Add(new(start, length, face, SkiaShapingCache.Shared.Shape(spanText, buffer, font, canCache, _features, _featureKey), 0));
        Ascent = Math.Max(Ascent, -font.Metrics.Ascent);
        _descent = Math.Max(_descent, font.Metrics.Descent);
        _leading = Math.Max(_leading, font.Metrics.Leading);
        Height = Math.Max(Height, Math.Max(font.Spacing, Ascent + _descent + _leading));
    }

    /// <summary>Stores a native shaped span.</summary>
    /// <param name="Start">The original UTF-16 start.</param>
    /// <param name="Length">The UTF-16 length.</param>
    /// <param name="Font">The selected face and rendering adjustments.</param>
    /// <param name="Result">The positioned native glyphs.</param>
    /// <param name="X">The visual span origin.</param>
    private readonly record struct ShapedRun(int Start, int Length, SkiaResolvedFont Font, SkiaSharp.HarfBuzz.SKShaper.Result Result, double X);

    /// <summary>Stores a cluster's visual advance bounds.</summary>
    /// <param name="Start">The visual start.</param>
    /// <param name="End">The visual end.</param>
    private readonly record struct ClusterBounds(double Start, double End);
}
