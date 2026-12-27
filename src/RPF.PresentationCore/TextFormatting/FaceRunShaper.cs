// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace System.Windows.Media.TextFormatting;

/// <summary>
/// Shapes text with the character map and advance widths of the font file the typeface resolves to, one glyph for each code point.
/// A character the typeface lacks takes the installed face that the Global User Interface composite font gives it and starts a run of that face.
/// </summary>
internal sealed class FaceRunShaper : IRunShaper
{
    /// <summary>The shared instance.</summary>
    internal static readonly FaceRunShaper Instance = new();

    /// <summary>The application switch that turns the composite font fallback of this shaper off when it is set to false.</summary>
    private const string FallbackSwitchName = "RPF.TextFormatterFontFallbackEnabled";

    /// <summary>Caches the advance widths of each face.</summary>
    private static readonly ConditionalWeakTable<GlyphTypeface, FaceAdvanceCache> Caches = [];

    /// <summary>Gets a value indicating whether characters the typeface lacks take composite font fallback faces; the application switch turns it off.</summary>
    private static bool IsFallbackEnabled => !AppContext.TryGetSwitch(FallbackSwitchName, out var enabled) || enabled;

    /// <inheritdoc/>
    public bool TryShape(string text, TextRunProperties properties, bool rightToLeft, in LineUnits units, List<ShapedRunData> output)
    {
        if (!TextFaceResolver.TryResolve(properties.Typeface, out var primary))
        {
            return false;
        }

        var first = output.Count;
        if (!TryShapeSimple(text, (primary, properties.FontRenderingEmSize), rightToLeft, units, output))
        {
            ShapeRunes(text, properties, rightToLeft, units, output, primary);
        }

        var kerning = !rightToLeft && properties.TypographyProperties?.Kerning != false;
        for (var i = first; i < output.Count; i++)
        {
            var run = output[i];
            if (kerning)
            {
                run.ApplyKerning(Caches.GetValue(run.Face!, static key => new(key)), properties.FontRenderingEmSize, units);
            }

            GlyphRunAdvanceWidths.RoundAdvances(properties.FontRenderingEmSize, run.GlyphAdvances);
        }

        return true;
    }

    /// <summary>Shapes text requiring fallback, variation selectors or combining marks.</summary>
    /// <param name="text">The source text.</param>
    /// <param name="properties">The run properties.</param>
    /// <param name="rightToLeft">The run direction.</param>
    /// <param name="units">The formatting units.</param>
    /// <param name="output">Receives the shaped runs.</param>
    /// <param name="primary">The primary face.</param>
    private static void ShapeRunes(string text, TextRunProperties properties, bool rightToLeft, in LineUnits units, List<ShapedRunData> output, GlyphTypeface primary)
    {
        var first = output.Count;
        var segment = new Segment(primary);
        foreach (var rune in text.EnumerateRunes())
        {
            var attaches = segment.Attaches(rune);
            if (attaches && IsVariationSelector(rune.Value))
            {
                segment.AttachSelector(rune, units, properties.FontRenderingEmSize, Caches.GetValue(segment.Face, static key => new(key)));
                continue;
            }

            var face = attaches ? segment.Face : ChooseFace(primary, segment.Face, properties, rune);
            if (segment.StartsNewRun(face, rune))
            {
                segment.AddTo(output, rightToLeft, false);
                segment = new(face);
            }

            var cache = Caches.GetValue(face, static key => new(key));
            var joiner = rune.Value == '\u200D';
            var glyph = cache.GetGlyph(GlyphCharacter(rune));
            var ideal = attaches || joiner ? 0 : units.ToIdealAdvance(cache.GetAdvance(glyph) * properties.FontRenderingEmSize);
            segment.Add(rune, glyph, ideal, attaches);
        }

        segment.AddTo(output, rightToLeft, output.Count == first);
    }

    /// <summary>Writes single-face ASCII and simple joined clusters directly into final-size glyph arrays.</summary>
    /// <param name="text">The source text.</param>
    /// <param name="font">The resolved face and rendering size.</param>
    /// <param name="rightToLeft">Whether the text flows right to left.</param>
    /// <param name="units">The formatting units.</param>
    /// <param name="output">The shaped runs.</param>
    /// <returns>Whether the entire source uses the simple path.</returns>
    private static bool TryShapeSimple(string text, (GlyphTypeface Face, double Size) font, bool rightToLeft, in LineUnits units, List<ShapedRunData> output)
    {
        var cache = Caches.GetValue(font.Face, static key => new(key));
        if (text.Length == 0 || !IsSimple(text, cache))
        {
            return false;
        }

        var start = 0;
        while (start < text.Length)
        {
            var end = start + 1;
            var count = 1;
            while (end < text.Length)
            {
                if (text[end] != '\u200D')
                {
                    if (text[end - 1] == '\u200D' && char.IsAsciiLetterOrDigit(text[end]))
                    {
                        break;
                    }

                    count++;
                }

                end++;
            }

            output.Add(ShapeSimple(text.AsSpan(start, end - start), count, font, rightToLeft, units, cache));
            start = end;
        }

        return true;
    }

    /// <summary>Checks that the primary face covers every simple character before emitting any runs.</summary>
    /// <param name="text">The source text.</param>
    /// <param name="cache">The face metrics.</param>
    /// <returns>Whether fallback and complex cluster handling can be skipped.</returns>
    private static bool IsSimple(string text, FaceAdvanceCache cache)
    {
        foreach (var value in text)
        {
            if (value != '\u200D' && (!char.IsAscii(value) || !cache.HasGlyph(value)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Shapes a simple run with one glyph per character.</summary>
    /// <param name="text">The run text.</param>
    /// <param name="count">The number of clusters.</param>
    /// <param name="font">The resolved face and rendering size.</param>
    /// <param name="rightToLeft">Whether the text flows right to left.</param>
    /// <param name="units">The formatting units.</param>
    /// <param name="cache">The face metrics.</param>
    /// <returns>The shaped run.</returns>
    private static ShapedRunData ShapeSimple(ReadOnlySpan<char> text, int count, (GlyphTypeface Face, double Size) font, bool rightToLeft, in LineUnits units, FaceAdvanceCache cache)
    {
        var starts = new int[count];
        var widths = new int[count];
        var glyphs = new ushort[text.Length];
        var advances = new double[text.Length];
        var clusters = new int[text.Length];
        var cluster = -1;
        for (var i = 0; i < text.Length; i++)
        {
            var joiner = text[i] == '\u200D';
            var glyph = cache.GetGlyph(joiner ? ' ' : text[i]);
            if (!joiner || i == 0)
            {
                cluster++;
                starts[cluster] = i;
                var advance = joiner ? 0 : units.ToIdealAdvance(cache.GetAdvance(glyph) * font.Size);
                widths[cluster] = advance;
                advances[i] = advance / LineUnits.IdealPerDip;
            }

            glyphs[i] = glyph;
            clusters[i] = cluster;
        }

        return new(font.Face, text.Length, rightToLeft, starts, widths, new GlyphData(glyphs, advances, clusters));
    }

    /// <summary>Maps a joiner to a blank glyph while preserving the original source character.</summary>
    /// <param name="rune">The source character.</param>
    /// <returns>The character to look up.</returns>
    private static int GlyphCharacter(Rune rune) => rune.Value == '\u200D' ? ' ' : rune.Value;

    /// <summary>Determines whether a code point is a variation selector: a standardized or ideographic one, or one of Mongolian.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>Whether it selects a variant of the character before it.</returns>
    private static bool IsVariationSelector(int codePoint) => codePoint is >= 0xFE00 and <= 0xFE0F or >= 0xE0100 and <= 0xE01EF or >= 0x180B and <= 0x180D;

    /// <summary>Chooses the face of a character: the typeface when it has a glyph for it, else the face the composite font fallback gives, else the typeface.</summary>
    /// <param name="primary">The face of the typeface.</param>
    /// <param name="current">The face of the run being shaped.</param>
    /// <param name="properties">The properties of the text.</param>
    /// <param name="rune">The character.</param>
    /// <returns>The face that shows the character.</returns>
    private static GlyphTypeface ChooseFace(GlyphTypeface primary, GlyphTypeface current, TextRunProperties properties, Rune rune)
    {
        if (Caches.GetValue(primary, static key => new(key)).HasGlyph(rune.Value) || !IsFallbackEnabled)
        {
            return primary;
        }

        if (Rune.IsControl(rune) || Rune.GetUnicodeCategory(rune) == UnicodeCategory.Format)
        {
            return current;
        }

        var typeface = properties.Typeface;
        var language = properties.CultureInfo is { IetfLanguageTag: { Length: > 0 } tag } ? tag : null;
        var query = new FallbackQuery(rune.Value, language, typeface.Style, typeface.Weight, typeface.Stretch);
        _ = typeface.TryGetFallbackMaps(out var maps, out var cacheKey)
            ? SystemFontCatalog.Instance.TryResolveFallbackFace(maps, cacheKey, query, out var mapped)
            : SystemFontCatalog.Instance.TryResolveFallbackFace(SystemCompositeFont.All[0].Maps, SystemCompositeFont.All[0], query, out mapped);
        return mapped ?? primary;
    }

    /// <summary>The clusters and glyphs of the characters shaped with one face.</summary>
    /// <param name="face">The face of the characters.</param>
    private sealed class Segment(GlyphTypeface face)
    {
        /// <summary>The value of the base character when the last character did not start a cluster.</summary>
        private const int NoBase = -1;

        /// <summary>The first character of each cluster, relative to the start of the segment.</summary>
        private readonly List<int> _starts = [];

        /// <summary>The advance of each cluster in ideal units.</summary>
        private readonly List<int> _widths = [];

        /// <summary>The glyph indices.</summary>
        private readonly List<ushort> _glyphs = [];

        /// <summary>The glyph advances in device-independent units.</summary>
        private readonly List<double> _advances = [];

        /// <summary>The cluster of each glyph.</summary>
        private readonly List<int> _glyphClusters = [];

        /// <summary>The number of characters added so far.</summary>
        private int _length;

        /// <summary>The code point that started the last cluster when no other character was added after it, otherwise <see cref="NoBase"/>.</summary>
        private int _baseCharacter = NoBase;

        /// <summary>The index of the glyph of the base character.</summary>
        private int _baseGlyphIndex;

        /// <summary>The ideal advance of the base character.</summary>
        private int _baseIdeal;

        /// <summary>Gets the face of the segment.</summary>
        internal GlyphTypeface Face => face;

        /// <summary>Gets or sets a value indicating whether the current cluster contains a joiner.</summary>
        private bool HasJoiner { get; set; }

        /// <summary>Checks whether the next character joins the current cluster.</summary>
        /// <param name="rune">The next character.</param>
        /// <returns>Whether a cluster exists and the character attaches.</returns>
        internal bool Attaches(Rune rune) => _starts.Count > 0 && IsCombining(rune);

        /// <summary>Checks for a face change or a return to simple text after a joined cluster.</summary>
        /// <param name="next">The selected face.</param>
        /// <param name="rune">The next character.</param>
        /// <returns>Whether the character starts another glyph run.</returns>
        internal bool StartsNewRun(GlyphTypeface next, Rune rune) => !ReferenceEquals(next, face) || (HasJoiner && rune.IsAscii && Rune.IsLetterOrDigit(rune));

        /// <summary>Adds a character.</summary>
        /// <param name="rune">The character.</param>
        /// <param name="glyph">The glyph that shows it.</param>
        /// <param name="ideal">The advance in ideal units.</param>
        /// <param name="attaches">Whether the character joins the cluster before it.</param>
        internal void Add(Rune rune, ushort glyph, int ideal, bool attaches)
        {
            HasJoiner = rune.Value == '\u200D' || (attaches && HasJoiner);
            _baseCharacter = attaches ? NoBase : rune.Value;
            _baseGlyphIndex = _glyphs.Count;
            _baseIdeal = ideal;
            if (!attaches)
            {
                _starts.Add(_length);
                _widths.Add(0);
            }

            _widths[^1] += ideal;
            _glyphs.Add(glyph);
            _advances.Add(ideal / LineUnits.IdealPerDip);
            _glyphClusters.Add(_starts.Count - 1);
            _length += rune.Utf16SequenceLength;
        }

        /// <summary>Adds a variation selector to the cluster before it: a listed sequence replaces the glyph of the base character, and the selector has no glyph.</summary>
        /// <param name="selector">The variation selector.</param>
        /// <param name="units">The line units.</param>
        /// <param name="renderingSize">The rendering size.</param>
        /// <param name="cache">The glyph and advance cache of the face.</param>
        internal void AttachSelector(Rune selector, in LineUnits units, double renderingSize, FaceAdvanceCache cache)
        {
            if (_baseCharacter != NoBase && face.TryMapVariationSequence(_baseCharacter, selector.Value, out var glyph))
            {
                var ideal = units.ToIdealAdvance(cache.GetAdvance(glyph) * renderingSize);
                _glyphs[_baseGlyphIndex] = glyph;
                _advances[_baseGlyphIndex] = ideal / LineUnits.IdealPerDip;
                _widths[^1] += ideal - _baseIdeal;
            }

            _baseCharacter = NoBase;
            _length += selector.Utf16SequenceLength;
        }

        /// <summary>Adds the shaped run of the segment to a list, unless the segment is empty and another run was added.</summary>
        /// <param name="output">The shaped runs.</param>
        /// <param name="rightToLeft">Whether the text is right to left.</param>
        /// <param name="always">Whether to add the run even when the segment has no characters.</param>
        internal void AddTo(List<ShapedRunData> output, bool rightToLeft, bool always)
        {
            if (_length == 0 && !always)
            {
                return;
            }

            output.Add(new(face, _length, rightToLeft, [.. _starts], [.. _widths], new GlyphData([.. _glyphs], [.. _advances], [.. _glyphClusters])));
        }

        /// <summary>Determines whether a code point attaches to the cluster before it.</summary>
        /// <param name="rune">The code point.</param>
        /// <returns>Whether it is a combining mark, joiner or variation selector.</returns>
        private static bool IsCombining(Rune rune) => Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark
            or UnicodeCategory.SpacingCombiningMark || rune.Value is 0x200D or 0x200C;
    }
}
