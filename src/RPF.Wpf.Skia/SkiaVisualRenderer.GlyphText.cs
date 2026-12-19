// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.CompilerServices;

namespace RPF.Wpf.Skia;

/// <summary>Draws glyph runs as text of their font files, which Skia rasterizes through its glyph cache.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The number of bits the named variable instance is shifted by in the face index of a font location.</summary>
    private const int FontInstanceShift = 16;

    /// <summary>The glyphs and positions of each glyph run drawn as text, kept for the lifetime of the run, whose glyph data do not change once it is initialized.</summary>
    private static readonly ConditionalWeakTable<GlyphRun, GlyphRunText> GlyphRunTexts = [];

    /// <summary>The Skia face of the font file of each glyph typeface, kept for the lifetime of the typeface.</summary>
    private static readonly ConditionalWeakTable<GlyphTypeface, FontFileFace> FontFileFaces = [];

    /// <summary>Draws a glyph run as text of its font file when the file can be drawn that way.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="brush">The foreground brush.</param>
    /// <param name="run">The glyph run.</param>
    /// <returns>Whether the run was handled; false when it must be filled from its outlines.</returns>
    private static bool TryDrawGlyphRunText(SKCanvas canvas, Brush brush, GlyphRun run)
    {
        var text = GetGlyphRunText(run);
        if (!text.CanDraw)
        {
            return false;
        }

        if (text.GetBlob() is { } blob)
        {
            using var paint = SkiaBrushPaintFactory.Acquire(brush, text.Bounds);
            canvas.DrawText(blob, 0, 0, paint.Paint);
        }

        return true;
    }

    /// <summary>Gets the text of a glyph run, reading it on the first use.</summary>
    /// <param name="run">The glyph run.</param>
    /// <returns>The text, or <see cref="GlyphRunText.Outlines"/> when the run is filled from its outlines.</returns>
    private static GlyphRunText GetGlyphRunText(GlyphRun run)
    {
        if (GlyphRunTexts.TryGetValue(run, out var text))
        {
            return text;
        }

        text = CreateGlyphRunText(run);
        GlyphRunTexts.AddOrUpdate(run, text);
        return text;
    }

    /// <summary>Reads the glyphs of a run and places them at their origins, as <see cref="GlyphRun.BuildGeometry"/> places their outlines.</summary>
    /// <param name="run">The glyph run.</param>
    /// <returns>The text, or <see cref="GlyphRunText.Outlines"/> when the run is sideways, its typeface simulates a style or it has no plain font file.</returns>
    private static GlyphRunText CreateGlyphRunText(GlyphRun run)
    {
        var face = run.GlyphTypeface;
        if (run.IsSideways || face.StyleSimulations != StyleSimulations.None || FontFileFaces.GetValue(face, static key => new(LoadFontFile(key))).Typeface is not { } typeface)
        {
            return GlyphRunText.Outlines;
        }

        var size = run.FontRenderingEmSize;
        var indices = run.GlyphIndices;
        var advances = run.AdvanceWidths;
        var offsets = run.GlyphOffsets;
        var hasOffsets = offsets is { Count: > 0 };
        var leftToRight = (run.BidiLevel & 1) == 0;
        var origin = run.BaselineOrigin;
        var glyphs = new ushort[indices.Count];
        var positions = new SKPoint[glyphs.Length];
        var advance = 0.0;
        for (var index = 0; index < glyphs.Length; index++)
        {
            var glyph = indices[index];
            var offset = hasOffsets ? offsets[index] : default;
            var x = leftToRight ? advance + offset.X : -advance - ((face.AdvanceWidths[glyph] * size) + offset.X);
            advance += advances[index];
            glyphs[index] = glyph;
            positions[index] = new((float)(x + origin.X), (float)(origin.Y - offset.Y));
        }

        var ink = run.ComputeInkBoundingBox();
        if (!ink.IsEmpty)
        {
            ink.Offset((Vector)origin);
        }

        return new(typeface, (float)size, glyphs, positions, ink);
    }

    /// <summary>Loads the Skia face of the font file of a glyph typeface.</summary>
    /// <param name="face">The glyph typeface.</param>
    /// <returns>The face, or null when the typeface does not name a face of a local font file (a package, a resource, a web address or a named instance of a variable font).</returns>
    private static SKTypeface? LoadFontFile(GlyphTypeface face)
    {
        var location = face.FontUri;
        if (!location.IsFile)
        {
            return null;
        }

        var fragment = location.Fragment;
        var index = 0;
        if (fragment.Length > 1 && (!int.TryParse(fragment.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out index) || index >> FontInstanceShift != 0))
        {
            return null;
        }

        var path = location.LocalPath;
        return File.Exists(path) ? SKTypeface.FromFile(path, index) : null;
    }

    /// <summary>The Skia face of a font file, or none.</summary>
    /// <param name="typeface">The face, or null when the file cannot be drawn as text.</param>
    private sealed class FontFileFace(SKTypeface? typeface)
    {
        /// <summary>Gets the face, or null when the file cannot be drawn as text.</summary>
        internal SKTypeface? Typeface { get; } = typeface;
    }

    /// <summary>The glyphs of a run placed at their origins, and the text blob last built from them.</summary>
    /// <param name="typeface">The face of the font file, or null for a run filled from its outlines.</param>
    /// <param name="size">The rendering em size.</param>
    /// <param name="glyphs">The glyph indices.</param>
    /// <param name="positions">The origins of the glyphs.</param>
    /// <param name="bounds">The ink bounds of the run, which the brush is mapped to.</param>
    private sealed class GlyphRunText(SKTypeface? typeface, float size, ushort[] glyphs, SKPoint[] positions, Rect bounds)
    {
        /// <summary>The text of every run that is filled from its outlines.</summary>
        internal static readonly GlyphRunText Outlines = new(null, 0, [], [], Rect.Empty);

        /// <summary>The blob and the text hints it was built with, or null before the first drawing.</summary>
        private TextBlob? _blob;

        /// <summary>Gets a value indicating whether the run is drawn as text.</summary>
        internal bool CanDraw => typeface is not null;

        /// <summary>Gets the ink bounds of the run, which the brush is mapped to.</summary>
        internal Rect Bounds { get; } = bounds;

        /// <summary>Gets the blob of the glyphs for the text hints in effect, building it when the hints differ from the last drawing.</summary>
        /// <returns>The blob, or null when the run has no glyph.</returns>
        /// <remarks>A replaced blob is not disposed, since another thread may still be drawing it; it is released when it is collected.</remarks>
        internal SKTextBlob? GetBlob()
        {
            var hints = SkiaHintState.Current;
            var key = (hints.TextRenderingMode, hints.TextHintingMode, hints.ClearTypeHint);
            if (Volatile.Read(ref _blob) is { } kept && kept.Hints == key)
            {
                return kept.Blob;
            }

            using var font = new SKFont(typeface, size);
            SkiaHintState.ApplyToFont(font);
            using var builder = new SKTextBlobBuilder();
            builder.AddPositionedRun(glyphs, font, positions);
            var blob = builder.Build();
            Volatile.Write(ref _blob, new(key, blob));
            return blob;
        }
    }

    /// <summary>A text blob and the text hints it was built with.</summary>
    /// <param name="Hints">The text rendering mode, the text hinting mode and the ClearType hint.</param>
    /// <param name="Blob">The blob, or null when the run has no glyph.</param>
    private sealed record TextBlob((TextRenderingMode Rendering, TextHintingMode Hinting, ClearTypeHint ClearType) Hints, SKTextBlob? Blob);
}
