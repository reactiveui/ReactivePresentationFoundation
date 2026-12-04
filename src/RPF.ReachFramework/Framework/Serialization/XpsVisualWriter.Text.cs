// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using RPF.Media;

namespace System.Windows.Xps.Serialization;

/// <content>Writes the text the screen draws with a text command as glyph runs.</content>
internal sealed partial class XpsVisualWriter
{
    /// <summary>The family of the font that plain text drawn without a face uses.</summary>
    private const string PlainTextFamily = "Segoe UI";

    /// <summary>The faces opened for the font files of the text on the page, by file and simulations; null for a file that cannot be used.</summary>
    private readonly Dictionary<(string Path, int FaceIndex, StyleSimulations Simulations), GlyphTypeface?> _textFaces = [];

    /// <summary>Gets the distance from the top of text to its baseline: what the registered measurer reports, or the ascent of the font.</summary>
    /// <param name="request">The text and how it is drawn.</param>
    /// <param name="face">The face of the text.</param>
    /// <returns>The distance.</returns>
    private static double MeasureBaseline(in TextRequest request, GlyphTypeface face) =>
        HasBaselineProvider() && request.Typeface is { } typeface
            ? TextServices.MeasureBaseline(request.Text, request.FontSize, typeface)
            : face.Baseline * request.FontSize;

    /// <summary>Determines whether the registered measurer reports baselines.</summary>
    /// <returns>Whether it does.</returns>
    private static bool HasBaselineProvider() => TextServices.Measurer is ITextBaselineProvider;

    /// <summary>Writes the text of a command that draws text.</summary>
    /// <param name="command">The text command or formatted text command.</param>
    private void WriteTextCommand(DrawCommand command)
    {
        if (command is TextDrawCommand text)
        {
            WriteText(new(text.Text, text.Foreground, text.FontSize, null, new(text.IsRightToLeft, null), text.Origin));
        }
        else if (command is FormattedTextDrawCommand formatted)
        {
            WriteText(new(formatted.DrawnText, formatted.Text.Foreground, formatted.Text.FontSize, formatted.Text.Typeface, formatted.Shaping, formatted.Origin));
        }
    }

    /// <summary>Writes the text of a command that draws a run of text.</summary>
    /// <param name="request">The text and how it is drawn.</param>
    private void WriteText(in TextRequest request)
    {
        if (request.Text.Length == 0 || Writable(request.Foreground) is null)
        {
            return;
        }

        if (TextServices.Measurer is ITextGlyphProvider provider && provider.ShapeGlyphs(request.Text, request.FontSize, request.Typeface, request.Options) is { } shaped)
        {
            if (TryCreateRuns(request, shaped) is { } runs)
            {
                foreach (var run in runs)
                {
                    WriteGlyphRun(run, request.Foreground, null);
                }

                return;
            }

            if (provider.BuildOutline(request.Text, request.FontSize, request.Typeface, request.Options) is { } outline)
            {
                outline.Transform = new TranslateTransform(request.Origin.X, request.Origin.Y);
                WritePath(outline, request.Foreground, null);
                return;
            }
        }

        WriteUnshapedText(request);
    }

    /// <summary>Creates the glyph runs of shaped text.</summary>
    /// <param name="request">The text and how it is drawn.</param>
    /// <param name="shaped">The shaped text.</param>
    /// <returns>The glyph runs, or null when the font of a run cannot be opened.</returns>
    private List<GlyphRun>? TryCreateRuns(in TextRequest request, ShapedText shaped)
    {
        List<GlyphRun> runs = [];
        foreach (var shapedRun in shaped.Runs)
        {
            if (shapedRun.GlyphIndices.Count == 0)
            {
                continue;
            }

            if (OpenTextFace(shapedRun) is not { } face)
            {
                return null;
            }

            var origin = new Point(request.Origin.X + shapedRun.X + (shapedRun.IsRightToLeft ? shapedRun.Width : 0), request.Origin.Y + shaped.Baseline);
            runs.Add(XpsTextRuns.Create(face, shapedRun, request.Text.Substring(shapedRun.Start, shapedRun.Length), request.FontSize, origin));
        }

        return runs;
    }

    /// <summary>Opens the face of a shaped run.</summary>
    /// <param name="run">The shaped run.</param>
    /// <returns>The face, or null when the run has no usable font file.</returns>
    private GlyphTypeface? OpenTextFace(ShapedTextRun run)
    {
        var path = run.FontFile;
        var faceIndex = run.FaceIndex;
        if (path is null && run.FamilyName is { } family && SystemFontCatalog.Instance.TryFindFile(family, run.Weight, run.Style, out var found))
        {
            path = found;
            faceIndex = 0;
        }

        return path is null ? null : OpenTextFace(path, faceIndex, run.Simulations);
    }

    /// <summary>Opens the face of a font file once for the page.</summary>
    /// <param name="path">The font file.</param>
    /// <param name="faceIndex">The index of the face in the font file.</param>
    /// <param name="simulations">The simulated styles.</param>
    /// <returns>The face, or null when the file cannot be used.</returns>
    private GlyphTypeface? OpenTextFace(string path, int faceIndex, StyleSimulations simulations)
    {
        if (_textFaces.TryGetValue((path, faceIndex, simulations), out var cached))
        {
            return cached;
        }

        GlyphTypeface? face;
        try
        {
            face = new(System.Windows.Media.TextFormatting.TextFaceResolver.GetFaceUri(path, faceIndex), simulations);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or InvalidDataException or ArgumentException or FormatException or UriFormatException)
        {
            face = null;
        }

        _textFaces[(path, faceIndex, simulations)] = face;
        return face;
    }

    /// <summary>Writes text that no glyph provider shaped: each character takes the glyph and advance its font gives it, without shaping.</summary>
    /// <param name="request">The text and how it is drawn.</param>
    private void WriteUnshapedText(in TextRequest request)
    {
        var typeface = request.Typeface ?? new Typeface(PlainTextFamily);
        if (ResolveTypefaceFace(typeface) is not { } face)
        {
            return;
        }

        var baseline = request.Typeface is null ? face.CapsHeight * request.FontSize : MeasureBaseline(request, face);
        var run = XpsTextRuns.CreateUnshaped(face, request.Text, request.FontSize, request.Options.IsRightToLeft == true, request.Origin, baseline);
        WriteGlyphRun(run, request.Foreground, null);
    }

    /// <summary>Finds the face of a typeface: the font file the family names, or the installed font of that family.</summary>
    /// <param name="typeface">The typeface.</param>
    /// <returns>The face, or null when no font file is known.</returns>
    private GlyphTypeface? ResolveTypefaceFace(Typeface typeface)
    {
        try
        {
            if (typeface.TryGetGlyphTypeface(out var physical))
            {
                return physical;
            }
        }
        catch (NotSupportedException)
        {
            // The family names no font file; an installed font of that name may still exist.
        }

        var source = typeface.FontFamily.Source;
        var family = source is null ? PlainTextFamily : source.Split(',')[0].Trim();
        return SystemFontCatalog.Instance.TryFindFile(family, typeface.Weight, typeface.Style, out var path) ? OpenTextFace(path, 0, StyleSimulations.None) : null;
    }
}
