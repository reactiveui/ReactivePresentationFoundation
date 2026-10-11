// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Xps.Serialization;

/// <content>Writes glyph runs as text with a font part.</content>
internal sealed partial class XpsVisualWriter
{
    /// <summary>The element that draws a glyph run.</summary>
    private const string GlyphsElement = "Glyphs";

    /// <summary>The highest bidirectional nesting level markup can hold.</summary>
    private const int MaximumBidiLevel = 61;

    /// <summary>Gets the attribute text of the characters of a run.</summary>
    /// <param name="characters">The characters.</param>
    /// <returns>The text, escaped when it starts with a brace, which would read as a markup extension; null for no characters.</returns>
    private static string? UnicodeText(string characters)
    {
        if (characters.Length == 0)
        {
            return null;
        }

        return characters.StartsWith('{') ? $"{{}}{characters}" : characters;
    }

    /// <summary>Writes a glyph run: as a glyphs element with its font, or as an image or outlines when the font must not be embedded.</summary>
    /// <param name="run">The glyph run.</param>
    /// <param name="foreground">The brush of the text, or null.</param>
    /// <param name="outline">The outlines of the run when they are known, or null to build them when they are needed.</param>
    private void WriteGlyphRun(GlyphRun run, Brush? foreground, Geometry? outline)
    {
        var fill = Writable(foreground);
        if (fill is null || run.GlyphIndices is null or { Count: 0 })
        {
            return;
        }

        if (fonts.ComputeFontSubset(run) is not { } fontUri)
        {
            WriteGlyphRunWithoutFont(run, fill, outline);
            return;
        }

        var (characters, indices) = XpsGlyphsMarkup.Create(run);
        var origin = run.BaselineOrigin;
        writer.WriteStartElement(GlyphsElement);
        WriteOptionalAttribute(XpsMarkup.Fill, ColorText(fill));
        writer.WriteAttributeString(nameof(GlyphTypeface.FontUri), fontUri.OriginalString + run.GlyphTypeface.FontUri.Fragment);
        writer.WriteAttributeString(nameof(GlyphRun.FontRenderingEmSize), XpsMarkupText.Number(run.FontRenderingEmSize));
        writer.WriteAttributeString("OriginX", XpsMarkupText.Number(origin.X));
        writer.WriteAttributeString("OriginY", XpsMarkupText.Number(origin.Y));
        WriteGlyphRunState(run);
        WriteOptionalAttribute(XpsMarkup.NavigateUri, GetNavigateUri(run));
        WriteOptionalAttribute("UnicodeString", UnicodeText(characters));
        WriteOptionalAttribute("Indices", indices.Length == 0 ? null : indices);
        if (ColorText(fill) is null)
        {
            var bounds = run.ComputeInkBoundingBox();
            bounds.Offset(origin.X, origin.Y);
            WriteBrushElement($"{GlyphsElement}.{XpsMarkup.Fill}", fill, bounds);
        }

        writer.WriteEndElement();
    }

    /// <summary>Gets the target of the link that a glyph run is part of.</summary>
    /// <param name="run">The glyph run.</param>
    /// <returns>The target, or null when the visual has no link at the run.</returns>
    private string? GetNavigateUri(GlyphRun run)
    {
        if (_links is null)
        {
            return null;
        }

        var box = run.ComputeAlignmentBox();
        box.Offset(run.BaselineOrigin.X, run.BaselineOrigin.Y);
        return _links.GetNavigateUri(box)?.OriginalString;
    }

    /// <summary>Writes the style simulations, the direction and the orientation of a glyph run that differ from the defaults.</summary>
    /// <param name="run">The glyph run.</param>
    private void WriteGlyphRunState(GlyphRun run)
    {
        var simulations = run.GlyphTypeface.StyleSimulations;
        WriteOptionalAttribute(nameof(GlyphTypeface.StyleSimulations), simulations == StyleSimulations.None ? null : simulations.ToString());
        var bidiLevel = Math.Clamp(run.BidiLevel, 0, MaximumBidiLevel);
        WriteOptionalAttribute(nameof(GlyphRun.BidiLevel), bidiLevel == 0 ? null : XpsMarkupText.Number(bidiLevel));
        WriteOptionalAttribute(nameof(GlyphRun.IsSideways), run.IsSideways ? "true" : null);
    }
}
