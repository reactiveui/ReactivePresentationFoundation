// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace TextTrimmingOracle;

/// <summary>Checks genuine Windows Desktop 10.0.13 text collapsing.</summary>
[STAThreadExecutor]
public sealed class TextTrimmingTests
{
    /// <summary>The fixed font size.</summary>
    private const double FontSize = 20;

    /// <summary>The unbounded test height.</summary>
    private const double Extent = 1000;

    /// <summary>The unbounded row marker.</summary>
    private const int UnboundedRows = 100;

    /// <summary>The styled run's size ratio.</summary>
    private const int StyledSizeRatio = 2;

    /// <summary>The styled line's available cells.</summary>
    private const int StyledColumns = 5;

    /// <summary>Checks the selected runtime.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RuntimeIsPinnedWpf()
    {
        await Assert.That(typeof(TextBlock).Assembly.Location).Contains("Microsoft.WindowsDesktop.App");
        await Assert.That(typeof(TextBlock).Assembly.Location).Contains("10.0.13");
        await Assert.That(Environment.Version.ToString()).IsEqualTo("10.0.13");
    }

    /// <summary>Captures real glyph content and sizes over collapse boundaries.</summary>
    /// <param name="wrapping">The wrapping policy.</param>
    /// <param name="trimming">The collapsing policy.</param>
    /// <param name="columns">The number of fixed-width character cells.</param>
    /// <param name="rows">The number of line cells.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(TextWrapping.NoWrap, TextTrimming.CharacterEllipsis, 5, 100)]
    [Arguments(TextWrapping.NoWrap, TextTrimming.WordEllipsis, 5, 100)]
    [Arguments(TextWrapping.NoWrap, TextTrimming.CharacterEllipsis, 0, 100)]
    [Arguments(TextWrapping.NoWrap, TextTrimming.WordEllipsis, 1, 100)]
    [Arguments(TextWrapping.Wrap, TextTrimming.CharacterEllipsis, 5, 1)]
    [Arguments(TextWrapping.Wrap, TextTrimming.WordEllipsis, 5, 1)]
    [Arguments(TextWrapping.Wrap, TextTrimming.CharacterEllipsis, 5, 2)]
    [Arguments(TextWrapping.WrapWithOverflow, TextTrimming.CharacterEllipsis, 5, 1)]
    public async Task CaptureCollapsing(TextWrapping wrapping, TextTrimming trimming, int columns, int rows)
    {
        var target = Create("ABC DEFG HIJK", wrapping, trimming);
        var cell = Measure("A");
        var width = columns * cell.Width;
        var height = rows == UnboundedRows ? Extent : rows * cell.Height;
        target.Measure(new(width, height));
        target.Arrange(new(0, 0, width, height));
        target.UpdateLayout();
        var glyphs = Capture(VisualTreeHelper.GetDrawing(target));
        await TestContext.Current!.OutputWriter.WriteLineAsync(FormattableString.Invariant(
            $"COLLAPSE {wrapping} {trimming} {columns}x{rows} desired={target.DesiredSize} render={target.RenderSize} glyphs={glyphs}"));
        await Assert.That(glyphs.Length).IsGreaterThan(0);
        await Assert.That(glyphs).Contains("[…|20|#FF000000|");
    }

    /// <summary>Captures the synthetic symbol's font and brush independently of run style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CaptureStyledSymbolAndExplicitBreak()
    {
        var target = Create(string.Empty, TextWrapping.NoWrap, TextTrimming.CharacterEllipsis);
        target.Foreground = Brushes.Blue;
        target.Inlines.Add(new Run("ABCDEFGH") { FontSize = FontSize * StyledSizeRatio, Foreground = Brushes.Red });
        target.Inlines.Add(new LineBreak());
        target.Inlines.Add(new Run("XYZ"));
        var cell = Measure("A");
        target.Measure(new(cell.Width * StyledColumns, Extent));
        target.Arrange(new(0, 0, cell.Width * StyledColumns, Extent));
        target.UpdateLayout();
        var glyphs = Capture(VisualTreeHelper.GetDrawing(target));
        await TestContext.Current!.OutputWriter.WriteLineAsync(FormattableString.Invariant($"STYLED desired={target.DesiredSize} glyphs={glyphs}"));
        await Assert.That(glyphs).Contains("[AB|40|#FFFF0000|");
        await Assert.That(glyphs).Contains("[…|20|#FF0000FF|");
        await Assert.That(glyphs).Contains("[XYZ|20|#FF0000FF|");
    }

    /// <summary>Captures word boundaries, Unicode clusters and trailing whitespace.</summary>
    /// <param name="text">The source text.</param>
    /// <param name="columns">The available fixed-width cells.</param>
    /// <param name="expected">The visible non-whitespace source prefix.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("ABCDEFGH", 5, "ABCD…")]
    [Arguments("ABC DEFG", 5, "ABC…")]
    [Arguments("AB-CD-EFGH", 5, "AB-…")]
    [Arguments("AB.CD.EFGH", 5, "AB.C…")]
    [Arguments("AB  ", 3, "AB")]
    [Arguments("A e\u0301😀BCDEF", 5, "A…")]
    [Arguments("ABCDE", 1, "…")]
    public async Task CaptureWordBoundary(string text, int columns, string expected)
    {
        var target = Create(text, TextWrapping.NoWrap, TextTrimming.WordEllipsis);
        var cell = Measure("A");
        target.Measure(new(cell.Width * columns, Extent));
        target.Arrange(new(0, 0, cell.Width * columns, Extent));
        target.UpdateLayout();
        var glyphs = Capture(VisualTreeHelper.GetDrawing(target));
        await TestContext.Current!.OutputWriter.WriteLineAsync(FormattableString.Invariant($"WORD {text} columns={columns} desired={target.DesiredSize} glyphs={glyphs}"));
        var characters = CaptureCharacters(VisualTreeHelper.GetDrawing(target));
        await Assert.That(characters.Replace(" ", string.Empty, StringComparison.Ordinal)).IsEqualTo(expected);
    }

    /// <summary>Captures host and inline decoration scoping on synthetic symbols.</summary>
    /// <param name="host">Whether the decoration belongs to the host.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CaptureSymbolDecorations(bool host)
    {
        var target = Create(string.Empty, TextWrapping.NoWrap, TextTrimming.CharacterEllipsis);
        var run = new Run("ABCDEFGH");
        target.Inlines.Add(run);
        if (host)
        {
            target.TextDecorations = System.Windows.TextDecorations.Underline;
        }
        else
        {
            run.TextDecorations = System.Windows.TextDecorations.Underline;
        }

        var width = Measure("A").Width * StyledColumns;
        target.Measure(new(width, Extent));
        target.Arrange(new(0, 0, width, Extent));
        target.UpdateLayout();
        var drawing = VisualTreeHelper.GetDrawing(target);
        var geometry = CaptureGeometry(drawing);
        await TestContext.Current!.OutputWriter.WriteLineAsync($"DECORATIONS host={host} geometry={geometry}");
        await Assert.That(CaptureCharacters(drawing)).IsEqualTo("ABCD…");
    }

    /// <summary>Captures Unicode whitespace and CJK word boundaries.</summary>
    /// <param name="text">The source content.</param>
    /// <param name="expected">The retained glyph source characters.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("AB\u00A0CDEFGH", "AB C…")]
    [Arguments("AB\u202FCDEFGH", "AB\u202FC…")]
    [Arguments("甲乙丙丁戊己庚辛", "甲乙…")]
    [Arguments("AB/CDEFGH", "AB/…")]
    [Arguments("AB\u2014CDEFGH", "AB—…")]
    public async Task CaptureUnicodeWordBoundary(string text, string expected)
    {
        var target = Create(text, TextWrapping.NoWrap, TextTrimming.WordEllipsis);
        var width = Measure("A").Width * StyledColumns;
        target.Measure(new(width, Extent));
        target.Arrange(new(0, 0, width, Extent));
        target.UpdateLayout();
        var drawing = VisualTreeHelper.GetDrawing(target);
        await TestContext.Current!.OutputWriter.WriteLineAsync($"UNICODE {text} glyphs={Capture(drawing)}");
        await Assert.That(CaptureCharacters(drawing)).IsEqualTo(expected);
    }

    /// <summary>Creates a fixed-width text block.</summary>
    /// <param name="text">The content.</param>
    /// <param name="wrapping">The wrapping policy.</param>
    /// <param name="trimming">The collapse policy.</param>
    /// <returns>The configured block.</returns>
    private static TextBlock Create(string text, TextWrapping wrapping, TextTrimming trimming) => new()
    {
        Text = text,
        FontFamily = new("Consolas"),
        FontSize = FontSize,
        TextWrapping = wrapping,
        TextTrimming = trimming,
    };

    /// <summary>Measures a fixed-width line cell.</summary>
    /// <param name="text">The cell text.</param>
    /// <returns>The cell dimensions.</returns>
    private static Size Measure(string text)
    {
        var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Consolas"), FontSize, Brushes.Black, 1);
        return new(formatted.WidthIncludingTrailingWhitespace, formatted.Height);
    }

    /// <summary>Captures glyph content recursively.</summary>
    /// <param name="drawing">The retained drawing.</param>
    /// <returns>The captured glyphs.</returns>
    private static string Capture(Drawing? drawing)
    {
        var result = new StringBuilder();
        if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children)
            {
                _ = result.Append(Capture(child));
            }
        }
        else if (drawing is GlyphRunDrawing glyph)
        {
            var characters = new string(glyph.GlyphRun.Characters?.ToArray() ?? []);
            _ = result.Append(
                CultureInfo.InvariantCulture,
                $"[{characters}|{glyph.GlyphRun.FontRenderingEmSize}|{glyph.ForegroundBrush}|{glyph.GlyphRun.BaselineOrigin}]");
        }

        return result.ToString();
    }

    /// <summary>Reads source characters from retained glyph runs.</summary>
    /// <param name="drawing">The retained drawing.</param>
    /// <returns>The glyph run characters.</returns>
    private static string CaptureCharacters(Drawing? drawing)
    {
        if (drawing is GlyphRunDrawing glyph)
        {
            return new(glyph.GlyphRun.Characters?.ToArray() ?? []);
        }

        var text = new StringBuilder();
        if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children)
            {
                _ = text.Append(CaptureCharacters(child));
            }
        }

        return text.ToString();
    }

    /// <summary>Reads the bounds of retained decoration geometry.</summary>
    /// <param name="drawing">The retained drawing.</param>
    /// <returns>The ordered geometry bounds.</returns>
    private static string CaptureGeometry(Drawing? drawing)
    {
        if (drawing is GeometryDrawing geometry)
        {
            return $"{geometry.Bounds.ToString(CultureInfo.InvariantCulture)};";
        }

        var text = new StringBuilder();
        if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children)
            {
                _ = text.Append(CaptureGeometry(child));
            }
        }

        return text.ToString();
    }
}
