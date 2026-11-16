// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Reuses short managed glyph runs without retaining native shaping resources.</summary>
internal sealed class SkiaShapingCache
{
    /// <summary>Bounds the retained run count.</summary>
    private const int EntryCapacity = 256;

    /// <summary>Bounds conservatively estimated managed storage.</summary>
    private const int ByteCapacity = 512 * 1024;

    /// <summary>Excludes long document runs from retention.</summary>
    private const int MaximumTextLength = 256;

    /// <summary>Excludes unexpectedly expanded glyph runs.</summary>
    private const int MaximumGlyphCount = 1024;

    /// <summary>Accounts for keys, dictionary slots, queue slots, object and array headers.</summary>
    private const int EntryOverhead = 1024;

    /// <summary>Accounts for both coordinates in every positioned point.</summary>
    private const int PointCoordinates = 2;

    /// <summary>Bounds process-lifetime native shapers retained across cache misses.</summary>
    private const int ShaperCapacity = 16;

    /// <summary>Reuses exclusive shapers only for process-lifetime faces.</summary>
    private static readonly SkiaShaperPool Shapers = new(ShaperCapacity);

    /// <summary>Reuses exclusive feature shapers only for process-lifetime faces.</summary>
    private static readonly SkiaFeatureShaperPool FeatureShapers = new(ShaperCapacity);

    /// <summary>Serializes only managed cache access.</summary>
    private readonly FontCacheLock _gate = new();

    /// <summary>Stores managed results for process lifetime font identities.</summary>
    private readonly Dictionary<ShapeKey, Entry> _entries = [];

    /// <summary>Evicts runs in insertion order.</summary>
    private readonly Queue<ShapeKey> _order = new();

    /// <summary>Tracks estimated retained bytes.</summary>
    private int _bytes;

    /// <summary>Gets the shared bounded shaping cache.</summary>
    internal static SkiaShapingCache Shared { get; } = new();

    /// <summary>Gets the current retained count for boundedness verification.</summary>
    internal int Count
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>Gets conservatively estimated retained storage.</summary>
    internal int Bytes
    {
        get
        {
            lock (_gate)
            {
                return _bytes;
            }
        }
    }

    /// <summary>Shapes outside the cache gate and reuses managed arrays read only internally.</summary>
    /// <param name="text">The exact UTF-8 buffer source, independent of its logical document offset.</param>
    /// <param name="buffer">The configured, unshaped buffer.</param>
    /// <param name="font">The native font for this call.</param>
    /// <param name="canCache">Whether the face has process lifetime ownership.</param>
    /// <param name="features">The OpenType features, or null for the defaults of the font.</param>
    /// <param name="featureKey">The canonical text of the features, which is part of the cache identity.</param>
    /// <returns>The internally read only managed shaping result.</returns>
    internal SkiaSharp.HarfBuzz.SKShaper.Result Shape(
        string text,
        HarfBuzzSharp.Buffer buffer,
        SKFont font,
        bool canCache,
        HarfBuzzSharp.Feature[]? features = null,
        string? featureKey = null)
    {
        if (!canCache || text.Length > MaximumTextLength)
        {
            return ShapeNative(buffer, font, canCache, features);
        }

        // Capture properties before HarfBuzz changes the buffer from text to glyphs.
        var key = CreateKey(text, buffer, font, featureKey);
        return Find(key) ?? ShapeAndAdmit(key, buffer, font, features);
    }

    /// <summary>Captures all configured properties before native shaping mutates the buffer.</summary>
    /// <param name="text">The exact run text.</param>
    /// <param name="buffer">The configured native buffer.</param>
    /// <param name="font">The call's native font.</param>
    /// <param name="featureKey">The canonical text of the features.</param>
    /// <returns>The complete shaping identity.</returns>
    private static ShapeKey CreateKey(string text, HarfBuzzSharp.Buffer buffer, SKFont font, string? featureKey)
    {
        // HarfBuzz interns languages until atexit; the copied numeric identity owns no resource.
        // The binding's buffer getter does not populate Language.Name.
        using var language = buffer.Language;
        return new(
            new(font.Typeface),
            text,
            BitConverter.SingleToInt32Bits(font.Size),
            BitConverter.SingleToInt32Bits(font.ScaleX),
            BitConverter.SingleToInt32Bits(font.SkewX),
            font.Embolden,
            buffer.Direction,
            buffer.Script,
            language.Handle.ToInt64(),
            buffer.Flags,
            buffer.ClusterLevel,
            buffer.ReplacementCodepoint,
            buffer.InvisibleGlyph,
            featureKey);
    }

    /// <summary>Uses an exclusive pooled native shaper, with the features when there are any.</summary>
    /// <param name="buffer">The configured native buffer.</param>
    /// <param name="font">The call's native font.</param>
    /// <param name="canReuse">Whether the face has process lifetime ownership.</param>
    /// <param name="features">The OpenType features, or null.</param>
    /// <returns>The managed glyph result.</returns>
    private static SkiaSharp.HarfBuzz.SKShaper.Result ShapeNative(HarfBuzzSharp.Buffer buffer, SKFont font, bool canReuse, HarfBuzzSharp.Feature[]? features) =>
        features is { Length: > 0 } ? FeatureShapers.Shape(buffer, font, features, canReuse) : Shapers.Shape(buffer, font, canReuse);

    /// <summary>Shapes a miss and excludes unexpectedly expanded glyph results.</summary>
    /// <param name="key">The pre-shape configuration.</param>
    /// <param name="buffer">The configured native buffer.</param>
    /// <param name="font">The call's native font.</param>
    /// <param name="features">The OpenType features, or null.</param>
    /// <returns>The managed glyph result.</returns>
    private SkiaSharp.HarfBuzz.SKShaper.Result ShapeAndAdmit(in ShapeKey key, HarfBuzzSharp.Buffer buffer, SKFont font, HarfBuzzSharp.Feature[]? features)
    {
        var result = ShapeNative(buffer, font, true, features);
        return result.Codepoints.Length > MaximumGlyphCount || result.Clusters.Length > MaximumGlyphCount || result.Points.Length > MaximumGlyphCount
            ? result
            : Admit(key, result);
    }

    /// <summary>Looks up managed glyph data under a short gate.</summary>
    /// <param name="key">The complete shaping identity.</param>
    /// <returns>The retained result, or null on a miss.</returns>
    private SkiaSharp.HarfBuzz.SKShaper.Result? Find(in ShapeKey key)
    {
        lock (_gate)
        {
            return _entries.TryGetValue(key, out var cached) ? cached.Result : null;
        }
    }

    /// <summary>Rechecks duplicate misses and admits a managed result within both limits.</summary>
    /// <param name="key">The complete shaping identity.</param>
    /// <param name="result">The newly shaped managed glyphs.</param>
    /// <returns>The retained or newly shaped result.</returns>
    private SkiaSharp.HarfBuzz.SKShaper.Result Admit(in ShapeKey key, SkiaSharp.HarfBuzz.SKShaper.Result result)
    {
        var bytes = EntryOverhead + (key.Text.Length * sizeof(char))
            + (result.Codepoints.Length * sizeof(uint)) + (result.Clusters.Length * sizeof(uint)) + (result.Points.Length * sizeof(float) * PointCoordinates);
        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var cached))
            {
                return cached.Result;
            }

            if (bytes > ByteCapacity)
            {
                return result;
            }

            while (_entries.Count >= EntryCapacity || _bytes + bytes > ByteCapacity)
            {
                var oldest = _order.Dequeue();
                _bytes -= _entries[oldest].Bytes;
                _ = _entries.Remove(oldest);
            }

            _entries.Add(key, new(result, bytes));
            _order.Enqueue(key);
            _bytes += bytes;
        }

        return result;
    }

    /// <summary>Compares actual managed face identity rather than recyclable native handles.</summary>
    /// <param name="Face">The process lifetime font face.</param>
    private readonly record struct FaceIdentity(SKTypeface Face)
    {
        /// <summary>Checks managed reference identity.</summary>
        /// <param name="other">The candidate identity.</param>
        /// <returns>Whether both identities reference the same face.</returns>
        public bool Equals(FaceIdentity other) => ReferenceEquals(Face, other.Face);

        /// <inheritdoc/>
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Face);
    }

    /// <summary>Captures the exact effective shaping configuration.</summary>
    /// <param name="Face">The actual managed face identity.</param>
    /// <param name="Text">The complete span text.</param>
    /// <param name="Size">The exact font size bits.</param>
    /// <param name="ScaleX">The exact horizontal scale bits.</param>
    /// <param name="SkewX">The exact skew bits.</param>
    /// <param name="Embolden">Whether the font uses synthetic bold.</param>
    /// <param name="Direction">The effective segment direction.</param>
    /// <param name="Script">The effective segment script.</param>
    /// <param name="LanguageIdentity">The borrowed numeric identity of the process lifetime interned language.</param>
    /// <param name="Flags">The configured shaping flags.</param>
    /// <param name="ClusterLevel">The configured cluster policy.</param>
    /// <param name="ReplacementCodepoint">The configured invalid text replacement.</param>
    /// <param name="InvisibleGlyph">The configured invisible glyph.</param>
    /// <param name="Features">The canonical text of the OpenType features, or null for the defaults of the font.</param>
    private readonly record struct ShapeKey(
        FaceIdentity Face,
        string Text,
        int Size,
        int ScaleX,
        int SkewX,
        bool Embolden,
        HarfBuzzSharp.Direction Direction,
        HarfBuzzSharp.Script Script,
        long LanguageIdentity,
        HarfBuzzSharp.BufferFlags Flags,
        HarfBuzzSharp.ClusterLevel ClusterLevel,
        uint ReplacementCodepoint,
        uint InvisibleGlyph,
        string? Features);

    /// <summary>Stores only a managed shaping result and its accounted size.</summary>
    /// <param name="Result">The internally read only managed arrays.</param>
    /// <param name="Bytes">The conservative retained storage estimate.</param>
    private readonly record struct Entry(SkiaSharp.HarfBuzz.SKShaper.Result Result, int Bytes);
}
