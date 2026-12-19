// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Wpf.Skia;

/// <summary>Fills glyph runs from the outlines of their glyphs, without reading the geometry recorded for them.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The fill path of each drawn glyph run, kept for the lifetime of the run, whose glyph data do not change once it is initialized.</summary>
    private static readonly ConditionalWeakTable<GlyphRun, FrozenFill> GlyphRunFills = [];

    /// <summary>The paths of the glyph outlines of each glyph typeface, kept for the lifetime of the typeface.</summary>
    private static readonly ConditionalWeakTable<GlyphTypeface, GlyphOutlinePaths> GlyphOutlines = [];

    /// <summary>Fills a glyph run with a brush, without antialiasing when the text rendering mode is aliased.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="brush">The foreground brush.</param>
    /// <param name="run">The glyph run.</param>
    private static void DrawGlyphRun(SKCanvas canvas, Brush brush, GlyphRun run)
    {
        var hints = SkiaHintState.Current;
        if (hints.TextRenderingMode != TextRenderingMode.Aliased || !SkiaHintState.Antialias)
        {
            FillGlyphRun(canvas, brush, run);
            return;
        }

        SkiaHintState.Current = hints with { EdgeMode = EdgeMode.Aliased };
        try
        {
            FillGlyphRun(canvas, brush, run);
        }
        finally
        {
            SkiaHintState.Current = hints;
        }
    }

    /// <summary>Fills a glyph run through the path kept for it.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="brush">The foreground brush.</param>
    /// <param name="run">The glyph run.</param>
    private static void FillGlyphRun(SKCanvas canvas, Brush brush, GlyphRun run)
    {
        var fill = GetGlyphRunFill(run);
        if (fill.Path is not { } path)
        {
            return;
        }

        using var paint = SkiaBrushPaintFactory.Acquire(brush, fill.Bounds);
        canvas.DrawPath(path, paint.Paint);
    }

    /// <summary>Gets the fill path of a glyph run, building it on the first use.</summary>
    /// <param name="run">The glyph run.</param>
    /// <returns>The path and the bounds the brush is mapped to.</returns>
    private static FrozenFill GetGlyphRunFill(GlyphRun run)
    {
        if (GlyphRunFills.TryGetValue(run, out var fill))
        {
            return fill;
        }

        fill = CreateGlyphRunFill(run);
        GlyphRunFills.AddOrUpdate(run, fill);
        return fill;
    }

    /// <summary>Builds the fill path of a glyph run from the kept paths of its glyph outlines placed at the glyph origins, as <see cref="GlyphRun.BuildGeometry"/> places them.</summary>
    /// <param name="run">The glyph run.</param>
    /// <returns>The path, or no path when the run has no outline.</returns>
    /// <remarks>A sideways run, whose glyphs are turned about their ink, is filled from <see cref="GlyphRun.BuildGeometry"/>.</remarks>
    private static FrozenFill CreateGlyphRunFill(GlyphRun run)
    {
        if (run.IsSideways)
        {
            return CreateGeometryFill(run.BuildGeometry());
        }

        var face = run.GlyphTypeface;
        var paths = GlyphOutlines.GetValue(face, static _ => new());
        var size = run.FontRenderingEmSize;
        var indices = run.GlyphIndices;
        var advances = run.AdvanceWidths;
        var offsets = run.GlyphOffsets;
        var hasOffsets = offsets is { Count: > 0 };
        var leftToRight = (run.BidiLevel & 1) == 0;
        var origin = run.BaselineOrigin;
        using var builder = new SKPathBuilder { FillType = SKPathFillType.Winding };
        var hasOutline = false;
        var advance = 0.0;
        for (var index = 0; index < indices.Count; index++)
        {
            var glyph = indices[index];
            var offset = hasOffsets ? offsets[index] : default;
            var x = leftToRight ? advance + offset.X : -advance - ((face.AdvanceWidths[glyph] * size) + offset.X);
            advance += advances[index];
            if (paths.Get(face, glyph, size) is not { } outline)
            {
                continue;
            }

            builder.AddPath(outline, (float)(x + origin.X), (float)(origin.Y - offset.Y));
            hasOutline = true;
        }

        return hasOutline ? CreatePathFill(builder.Detach()) : new(null, Rect.Empty);
    }

    /// <summary>Creates the fill of a geometry.</summary>
    /// <param name="geometry">The geometry.</param>
    /// <returns>The path and its bounds, or no path when the geometry has no area.</returns>
    private static FrozenFill CreateGeometryFill(Geometry geometry)
    {
        var path = GetRenderingPathGeometry(geometry);
        var bounds = path.Bounds;
        return bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0
            ? new(null, bounds)
            : new(CreateGeometryPath(path, filledFiguresOnly: true), bounds);
    }

    /// <summary>Creates the fill of a built path, disposing a path without area.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The path and its bounds, or no path when it has no area.</returns>
    private static FrozenFill CreatePathFill(SKPath path)
    {
        var area = path.Bounds;
        if (area.Width > 0 && area.Height > 0)
        {
            return new(path, new(area.Left, area.Top, area.Width, area.Height));
        }

        path.Dispose();
        return new(null, Rect.Empty);
    }

    /// <summary>The fill path of a glyph run and the bounds its brush is mapped to.</summary>
    /// <param name="path">The path, or null when the run has no outline.</param>
    /// <param name="bounds">The bounds of the outlines.</param>
    private sealed class FrozenFill(SKPath? path, Rect bounds)
    {
        /// <summary>Gets the path, or null when the run has no outline.</summary>
        internal SKPath? Path { get; } = path;

        /// <summary>Gets the bounds of the outlines.</summary>
        internal Rect Bounds { get; } = bounds;
    }

    /// <summary>The paths of the glyph outlines of one glyph typeface, by glyph and size, in two bounded generations.</summary>
    private sealed class GlyphOutlinePaths
    {
        /// <summary>The number of outlines one generation keeps.</summary>
        private const int GenerationCapacity = 512;

        /// <summary>Guards the generations.</summary>
        private readonly FontCacheLock _gate = new();

        /// <summary>The outlines used most recently; a null path stands for a glyph without an outline.</summary>
        private Dictionary<(ushort Glyph, double Size), SKPath?> _current = [with(capacity: GenerationCapacity)];

        /// <summary>The generation before the current one, or null.</summary>
        private Dictionary<(ushort Glyph, double Size), SKPath?>? _previous;

        /// <summary>Gets the path of a glyph outline at a size, reading the outline on the first use.</summary>
        /// <param name="face">The glyph typeface that owns this cache.</param>
        /// <param name="glyph">The glyph index.</param>
        /// <param name="size">The rendering em size.</param>
        /// <returns>The path at the glyph origin, or null when the glyph has no outline.</returns>
        /// <remarks>A path dropped with an old generation is not disposed, since a drawing may still be reading it; it is released when it is collected.</remarks>
        internal SKPath? Get(GlyphTypeface face, ushort glyph, double size)
        {
            var key = (glyph, size);
            lock (_gate)
            {
                if (_current.TryGetValue(key, out var kept))
                {
                    return kept;
                }

                if (_previous is not null && _previous.Remove(key, out kept))
                {
                    Store(key, kept);
                    return kept;
                }
            }

            var path = CreateOutlinePath(face.GetGlyphOutline(glyph, size, size));
            lock (_gate)
            {
                if (_current.TryGetValue(key, out var stored))
                {
                    path?.Dispose();
                    return stored;
                }

                Store(key, path);
            }

            return path;
        }

        /// <summary>Creates the path of a glyph outline.</summary>
        /// <param name="outline">The outline.</param>
        /// <returns>The path, or null when the outline is empty.</returns>
        private static SKPath? CreateOutlinePath(Geometry outline) =>
            outline.IsEmpty() ? null : CreateGeometryPath(GetRenderingPathGeometry(outline), filledFiguresOnly: true);

        /// <summary>Keeps a path in the current generation, starting a new generation when the current one is full.</summary>
        /// <param name="key">The glyph and size.</param>
        /// <param name="path">The path.</param>
        private void Store((ushort Glyph, double Size) key, SKPath? path)
        {
            if (_current.Count >= GenerationCapacity)
            {
                _previous = _current;
                _current = [with(capacity: GenerationCapacity)];
            }

            _current[key] = path;
        }
    }
}
