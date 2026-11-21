// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace System.Windows.Media.TextFormatting;

/// <summary>Shapes text with the character map and advance widths of the font file the typeface resolves to, one glyph for each code point.</summary>
internal sealed class FaceRunShaper : IRunShaper
{
    /// <summary>The shared instance.</summary>
    internal static readonly FaceRunShaper Instance = new();

    /// <summary>Caches the advance widths of each face.</summary>
    private static readonly ConditionalWeakTable<GlyphTypeface, FaceAdvanceCache> Caches = [];

    /// <inheritdoc/>
    public bool TryShape(string text, TextRunProperties properties, bool rightToLeft, in LineUnits units, List<ShapedRunData> output)
    {
        if (!TextFaceResolver.TryResolve(properties.Typeface, out var face))
        {
            return false;
        }

        var cache = Caches.GetValue(face, static key => new(key));
        var starts = new List<int>(text.Length);
        var widths = new List<int>(text.Length);
        var glyphs = new List<ushort>(text.Length);
        var advances = new List<double>(text.Length);
        var glyphClusters = new List<int>(text.Length);
        var position = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            var attaches = starts.Count > 0 && IsCombining(rune);
            var glyph = cache.GetGlyph(rune.Value);
            var ideal = attaches ? 0 : units.ToIdealAdvance(cache.GetAdvance(glyph) * properties.FontRenderingEmSize);
            if (!attaches)
            {
                starts.Add(position);
                widths.Add(0);
            }

            widths[^1] += ideal;
            glyphs.Add(glyph);
            advances.Add(ideal / LineUnits.IdealPerDip);
            glyphClusters.Add(starts.Count - 1);
            position += rune.Utf16SequenceLength;
        }

        output.Add(new(face, text.Length, rightToLeft, [.. starts], [.. widths], new GlyphData([.. glyphs], [.. advances], [.. glyphClusters])));
        return true;
    }

    /// <summary>Determines whether a code point attaches to the cluster before it.</summary>
    /// <param name="rune">The code point.</param>
    /// <returns>Whether it is a combining mark, joiner or variation selector.</returns>
    private static bool IsCombining(Rune rune) => Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark
        or UnicodeCategory.SpacingCombiningMark || rune.Value is 0x200D or 0x200C;
}
