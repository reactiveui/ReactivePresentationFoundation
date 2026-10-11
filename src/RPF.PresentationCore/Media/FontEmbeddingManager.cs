// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Collects font and glyph usage from glyph runs.</summary>
[SuppressMessage("Design", "RCS1225:Make class sealed", Justification = "WPF exposes FontEmbeddingManager as a nonsealed class.")]
public class FontEmbeddingManager
{
    /// <summary>The glyph sets indexed by font URI.</summary>
    private readonly Dictionary<Uri, Dictionary<ushort, bool>> _fonts = [with(comparer: FontUriComparer.Instance)];

    /// <summary>Gets the font URIs for recorded runs.</summary>
#pragma warning disable CS3021 // Preserve the WPF member's CLSCompliant metadata.
    [CLSCompliant(false)]
    public ICollection<Uri> GlyphTypefaceUris => _fonts.Keys;
#pragma warning restore CS3021

    /// <summary>Records the font and glyphs used by a glyph run.</summary>
    /// <param name="glyphRun">The run to record.</param>
    [SuppressMessage("Performance", "PSH1115", Justification = "WPF performs the lookup before inserting a new glyph set.")]
    public void RecordUsage(GlyphRun glyphRun)
    {
        ArgumentNullException.ThrowIfNull(glyphRun);
        var uri = glyphRun.GlyphTypeface.FontUri;
        if (!_fonts.TryGetValue(uri, out var glyphs))
        {
            glyphs = [];
            _fonts[uri] = glyphs;
        }

        foreach (var glyph in glyphRun.GlyphIndices)
        {
            glyphs[glyph] = true;
        }
    }

    /// <summary>Gets the glyphs recorded for a font URI.</summary>
    /// <param name="glyphTypeface">The font URI.</param>
    /// <returns>A collection of recorded glyph indices.</returns>
#pragma warning disable CS3021 // Preserve the WPF member's CLSCompliant metadata.
    [CLSCompliant(false)]
    public ICollection<ushort> GetUsedGlyphs(Uri glyphTypeface) => _fonts[glyphTypeface].Keys;
#pragma warning restore CS3021

    /// <summary>Compares font URIs including their fragments, as WPF does.</summary>
    private sealed class FontUriComparer : IEqualityComparer<Uri>
    {
        /// <summary>The shared comparer.</summary>
        internal static readonly FontUriComparer Instance = new();

        /// <inheritdoc/>
        public bool Equals(Uri x, Uri y) => string.Equals(x.ToString(), y.ToString(), StringComparison.OrdinalIgnoreCase);

        /// <inheritdoc/>
        public int GetHashCode(Uri obj) => obj.GetHashCode();
    }
}
