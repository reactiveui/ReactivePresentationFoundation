// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Windows.Media.TextFormatting;
using RPF.FontOracle;

namespace RPF.Presentation.Tests;

/// <summary>Line formatting support for the tests of the portable text formatter.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The number of ems of the default tab.</summary>
    private const int TabEms = 4;

    /// <summary>The number of source positions of the paragraph end run.</summary>
    private const int EndLength = 1;

    /// <summary>The width that leaves room for every test string.</summary>
    private const double WideParagraph = 1000;

    /// <summary>The em size of the text lines the line tests format.</summary>
    private const double LineEm = 10;

    /// <summary>The ideal units per device independent unit.</summary>
    private const double LineIdeal = 300;

    /// <summary>The tolerance for ideal-unit arithmetic.</summary>
    private const double LineTolerance = 1e-9;

    /// <summary>The tolerance for geometry bounds, which are kept in single precision.</summary>
    private const double GeometryTolerance = 1e-3;

    /// <summary>The x coordinate of the origin the drawing tests use.</summary>
    private const double OriginX = 5;

    /// <summary>The y coordinate of the origin the drawing tests use.</summary>
    private const double OriginY = 11;

    /// <summary>Creates the typeface of the font file the line tests write.</summary>
    /// <returns>The typeface.</returns>
    private static Typeface LineTypeface() => LineFont.Typeface;

    /// <summary>Formats one line.</summary>
    /// <param name="source">The source.</param>
    /// <param name="first">The first index.</param>
    /// <param name="width">The paragraph width.</param>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <param name="previous">The previous line break.</param>
    /// <param name="mode">The metric mode.</param>
    /// <param name="cache">The run cache, or null.</param>
    /// <returns>The line.</returns>
    private static TextLine FormatTextLine(
        ScriptSource source,
        int first,
        double width,
        LineParagraph paragraph,
        TextLineBreak? previous = null,
        TextFormattingMode mode = TextFormattingMode.Ideal,
        TextRunCache? cache = null)
    {
        using var formatter = TextFormatter.Create(mode);
        return cache is null
            ? formatter.FormatLine(source, first, width, paragraph, previous)
            : formatter.FormatLine(source, first, width, paragraph, previous, cache);
    }

    /// <summary>Draws a line into a drawing group.</summary>
    /// <param name="line">The line.</param>
    /// <param name="inversion">The axis inversion.</param>
    /// <returns>The drawing.</returns>
    private static DrawingGroup DrawLine(TextLine line, InvertAxes inversion = InvertAxes.None)
    {
        DrawingGroup drawing = new();
        using (var context = drawing.Open())
        {
            line.Draw(context, new(OriginX, OriginY), inversion);
        }

        return drawing;
    }

    /// <summary>Collects the drawings of one kind from a drawing tree.</summary>
    /// <typeparam name="T">The drawing type.</typeparam>
    /// <param name="drawing">The root of the tree.</param>
    /// <param name="found">Receives the drawings in drawing order.</param>
    private static void Collect<T>(Drawing drawing, List<T> found)
        where T : Drawing
    {
        if (drawing is T match)
        {
            found.Add(match);
        }

        if (drawing is not DrawingGroup group)
        {
            return;
        }

        foreach (var child in group.Children)
        {
            Collect(child, found);
        }
    }

    /// <summary>Records the geometries a line draws, which is where the recorder keeps glyph runs.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The geometry commands in drawing order.</returns>
    private static List<GeometryDrawCommand> RecordGeometries(TextLine line)
    {
        using var recorder = new DrawingRecorder();
        line.Draw(recorder, new(OriginX, OriginY), InvertAxes.None);
        List<GeometryDrawCommand> found = [];
        foreach (var command in recorder.Commands)
        {
            if (command is GeometryDrawCommand { Geometry: not null } geometry)
            {
                found.Add(geometry);
            }
        }

        return found;
    }

    /// <summary>Rounds the way the formatter rounds font metrics.</summary>
    /// <param name="ratio">The font family ratio.</param>
    /// <param name="em">The em size.</param>
    /// <returns>The distance in device-independent units.</returns>
    private static double LineMetric(double ratio, double em = LineEm) => Math.Round(ratio * Math.Round(em * LineIdeal)) / LineIdeal;

    /// <summary>Gets the advance a character has in the test font at the line em size, in the ideal resolution.</summary>
    /// <param name="character">The character.</param>
    /// <param name="em">The em size.</param>
    /// <returns>The advance in device-independent units.</returns>
    private static double LineAdvance(char character, double em = LineEm) => Math.Round(LineFont.Advance(character) * em * LineIdeal) / LineIdeal;

    /// <summary>Gets the advance of a string in the test font.</summary>
    /// <param name="text">The text.</param>
    /// <param name="em">The em size.</param>
    /// <returns>The advance in device-independent units.</returns>
    private static double LineAdvance(string text, double em = LineEm)
    {
        var total = 0.0;
        foreach (var character in text)
        {
            total += LineAdvance(character, em);
        }

        return total;
    }

    /// <summary>Provides the font file the line tests format with, written on first use.</summary>
    private static class LineFont
    {
        /// <summary>The font header words: em size, hhea metrics, OS/2 typographic and Windows metrics, the typographic selection flag, no table resize and the OS/2 version.</summary>
        private static readonly int[] TypographicWords = [0x3E8, 0x2BD, -0xD3, 0x5B, 0x259, -0x83, 0x35, 0x38F, 0x137, 0x80, -1, 0x04];

        /// <summary>The font file, created on first use.</summary>
        private static readonly Lazy<Uri> File = new(static () => CreateFile(null));

        /// <summary>The face used to compute expected advances.</summary>
        private static readonly Lazy<GlyphTypeface> Face = new(static () => new(File.Value));

        /// <summary>Gets a typeface that resolves to the font file.</summary>
        internal static Typeface Typeface => new(new FontFamily($"{File.Value.AbsoluteUri}#{FamilyName}"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        /// <summary>Gets the family name the font declares.</summary>
        private static string FamilyName
        {
            get
            {
                using var names = Face.Value.FamilyNames!.Values.GetEnumerator();
                return names.MoveNext() ? names.Current : throw new InvalidOperationException("The test font declares no family name.");
            }
        }

        /// <summary>Gets the advance of a character in em.</summary>
        /// <param name="character">The character.</param>
        /// <returns>The advance.</returns>
        internal static double Advance(char character) => Face.Value.AdvanceWidths[Face.Value.CharacterToGlyphMap[character]];

        /// <summary>Builds a face with an optional kerning table.</summary>
        /// <param name="table">The test table.</param>
        /// <returns>The file-backed face.</returns>
        internal static Typeface WithKerning(byte[] table)
        {
            var file = CreateFile(table);
            var face = new GlyphTypeface(file);
            using var names = face.FamilyNames!.Values.GetEnumerator();
            return names.MoveNext()
                ? new(new FontFamily($"{file.AbsoluteUri}#{names.Current}"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal)
                : throw new InvalidOperationException("The test font declares no family name.");
        }

        /// <summary>Writes the font to a temporary file that is deleted when the process exits.</summary>
        /// <param name="kerning">Optional kern table.</param>
        /// <returns>The URI of the font file.</returns>
        private static Uri CreateFile(byte[]? kerning)
        {
            var directory = Path.Combine(Path.GetTempPath(), $"rpf-lines-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "lines.ttf");
            System.IO.File.WriteAllBytes(path, ControlledTrueTypeFont.CreateLineMetrics(TypographicWords, kerning));
            AppDomain.CurrentDomain.ProcessExit += (_, _) => Directory.Delete(directory, true);
            return new(path);
        }
    }

    /// <summary>Run properties of the line tests.</summary>
    private sealed class LineRun : TextRunProperties
    {
        /// <summary>Gets the typeface.</summary>
        public Typeface Face { get; init; } = LineTypeface();

        /// <summary>Gets the em size.</summary>
        public double Size { get; init; } = LineEm;

        /// <summary>Gets the hinting em size, or null for the rendering size.</summary>
        public double? Hinting { get; init; }

        /// <summary>Gets the foreground.</summary>
        public Brush Foreground { get; init; } = Brushes.Black;

        /// <summary>Gets the background.</summary>
        public Brush? Background { get; init; }

        /// <summary>Gets the decorations.</summary>
        public TextDecorationCollection? Decorations { get; init; }

        /// <summary>Gets the baseline alignment.</summary>
        public BaselineAlignment Alignment { get; init; } = BaselineAlignment.Baseline;

        /// <summary>Gets the text effects, or null.</summary>
        public TextEffectCollection? Effects { get; init; }

        /// <summary>Gets the number substitution, or null.</summary>
        public NumberSubstitution? Substitution { get; init; }

        /// <summary>Gets the typography properties, or null.</summary>
        public TextRunTypographyProperties? Typography { get; init; }

        /// <summary>Gets the culture of the text.</summary>
        public CultureInfo Locale { get; init; } = CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override Typeface Typeface => Face;

        /// <inheritdoc/>
        public override double FontRenderingEmSize => Size;

        /// <inheritdoc/>
        public override double FontHintingEmSize => Hinting ?? Size;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => Decorations!;

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Foreground;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => Background!;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => Locale;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => Effects!;

        /// <inheritdoc/>
        public override BaselineAlignment BaselineAlignment => Alignment;

        /// <inheritdoc/>
        public override NumberSubstitution NumberSubstitution => Substitution!;

        /// <inheritdoc/>
        public override TextRunTypographyProperties TypographyProperties => Typography!;
    }

    /// <summary>Paragraph properties of the line tests.</summary>
    private sealed class LineParagraph : TextParagraphProperties
    {
        /// <summary>Gets the flow direction.</summary>
        public FlowDirection Direction { get; init; } = FlowDirection.LeftToRight;

        /// <summary>Gets the alignment.</summary>
        public TextAlignment Alignment { get; init; }

        /// <summary>Gets the wrapping.</summary>
        public TextWrapping Wrapping { get; init; } = TextWrapping.Wrap;

        /// <summary>Gets the first-line indent.</summary>
        public double FirstIndent { get; init; }

        /// <summary>Gets the paragraph indent.</summary>
        public double ParagraphIndentation { get; init; }

        /// <summary>Gets the line height.</summary>
        public double Height { get; init; }

        /// <summary>Gets the default incremental tab.</summary>
        public double Tab { get; init; } = LineEm * TabEms;

        /// <summary>Gets the tab stops.</summary>
        public IList<TextTabProperties>? Stops { get; init; }

        /// <summary>Gets the paragraph decorations.</summary>
        public TextDecorationCollection? Decorations { get; init; }

        /// <summary>Gets a value indicating whether a line that does not overflow can still be collapsed.</summary>
        public bool Collapsible { get; init; }

        /// <summary>Gets the marker properties, or null.</summary>
        public TextMarkerProperties? Marker { get; init; }

        /// <summary>Gets the default run properties.</summary>
        public TextRunProperties Run { get; init; } = new LineRun();

        /// <summary>Gets a value indicating whether the line is the first of its paragraph.</summary>
        public bool First { get; init; } = true;

        /// <inheritdoc/>
        public override FlowDirection FlowDirection => Direction;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => Alignment;

        /// <inheritdoc/>
        public override double LineHeight => Height;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => First;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties => Run;

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => Wrapping;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => Marker!;

        /// <inheritdoc/>
        public override double Indent => FirstIndent;

        /// <summary>Gets the number of times the paragraph indent was read.</summary>
        public int ParagraphIndentReads { get; private set; }

        /// <inheritdoc/>
        public override double ParagraphIndent
        {
            get
            {
                ParagraphIndentReads++;
                return ParagraphIndentation;
            }
        }

        /// <inheritdoc/>
        public override double DefaultIncrementalTab => Tab;

        /// <inheritdoc/>
        public override IList<TextTabProperties> Tabs => Stops!;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => Decorations!;

        /// <inheritdoc/>
        public override bool AlwaysCollapsible => Collapsible;
    }

    /// <summary>A text source built from a list of runs.</summary>
    private sealed class ScriptSource : TextSource
    {
        /// <summary>The runs with their start positions.</summary>
        private readonly List<(int Start, TextRun? Run, string? Text, TextRunProperties? Properties)> _entries = [];

        /// <summary>The next start position.</summary>
        private int _next;

        /// <summary>Gets the number of times a run was requested.</summary>
        public int RequestCount { get; private set; }

        /// <summary>Gets the length of everything added so far.</summary>
        public int Length => _next;

        /// <summary>Adds a character run.</summary>
        /// <param name="text">The text.</param>
        /// <param name="properties">The properties.</param>
        /// <returns>This source.</returns>
        public ScriptSource Add(string text, TextRunProperties properties)
        {
            _entries.Add((_next, null, text, properties));
            _next += text.Length;
            return this;
        }

        /// <summary>Adds any other run.</summary>
        /// <param name="run">The run.</param>
        /// <returns>This source.</returns>
        public ScriptSource Add(TextRun run)
        {
            _entries.Add((_next, run, null, null));
            _next += run.Length;
            return this;
        }

        /// <summary>Adds the end of the paragraph.</summary>
        /// <returns>This source.</returns>
        public ScriptSource End() => Add(new TextEndOfParagraph(1));

        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            RequestCount++;
            foreach (var (start, run, text, properties) in _entries)
            {
                var length = run?.Length ?? text!.Length;
                if (textSourceCharacterIndex < start || textSourceCharacterIndex >= start + length)
                {
                    continue;
                }

                return run ?? new TextCharacters(text!, textSourceCharacterIndex - start, length - (textSourceCharacterIndex - start), properties!);
            }

            return new TextEndOfParagraph(1);
        }

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }
}
