// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media.TextFormatting;
using RPF.FontOracle;

namespace RPF.Presentation.Tests;

/// <summary>Line tests for the layout features of the face that decide the simple text line.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The <c>latn</c> script tag.</summary>
    private const uint LatinScriptTag = 0x6C61746E;

    /// <summary>The <c>liga</c> feature tag.</summary>
    private const uint LigaFeatureTag = 0x6C696761;

    /// <summary>The <c>smcp</c> feature tag, which no line decision needs.</summary>
    private const uint SmallCapsFeatureTag = 0x736D6370;

    /// <summary>The lookup type of a single substitution.</summary>
    private const ushort SingleSubstitution = 1;

    /// <summary>A face with a ligature lookup over the letters of the text does not draw from the origin of its line, as a simple text line does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FaceWithLigatureTypographyIsNotShownAsASimpleTextLine()
    {
        var plain = OpenLayoutFace(SmallCapsFeatureTag);
        var typographic = OpenLayoutFace(LigaFeatureTag);

        using var simpleLine = FormatTextLine(new ScriptSource().Add("AB", new LineRun { Face = plain }).End(), 0, WideParagraph, new());
        using var fullLine = FormatTextLine(new ScriptSource().Add("AB", new LineRun { Face = typographic }).End(), 0, WideParagraph, new());
        var simple = new List<IndexedGlyphRun>(simpleLine.GetIndexedGlyphRuns()!);
        var full = new List<IndexedGlyphRun>(fullLine.GetIndexedGlyphRuns()!);

        await Assert.That(simple.Count).IsGreaterThan(0);
        await Assert.That(full.Count).IsGreaterThan(0);
        await Assert.That(simple[0].GlyphRun.BaselineOrigin.Y).IsEqualTo(0.0);
        await Assert.That(full[0].GlyphRun.BaselineOrigin.Y).IsEqualTo(fullLine.Baseline).Within(LineTolerance);
        await Assert.That(fullLine.Baseline).IsGreaterThan(0.0);
    }

    /// <summary>The decision whether a line is a simple text line is made once for each line, as WPF makes it when it formats the line, and not again for each listing of the glyph runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSimpleTextLineDecisionIsMadeOncePerLine()
    {
        var paragraph = new LineParagraph();
        using var line = FormatTextLine(new ScriptSource().Add(Latin, new LineRun()).End(), 0, WideParagraph, paragraph);
        var first = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());
        var readsAfterFirst = paragraph.ParagraphIndentReads;

        var second = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());
        var third = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());

        await Assert.That(paragraph.ParagraphIndentReads).IsEqualTo(readsAfterFirst);
        await Assert.That(first.Count).IsGreaterThan(0);
        await Assert.That(second.Count).IsEqualTo(first.Count);
        await Assert.That(third[0].GlyphRun.BaselineOrigin).IsEqualTo(first[0].GlyphRun.BaselineOrigin);
    }

    /// <summary>Creates a typeface of a font with one feature over the letter A in the Latin script of its substitution table.</summary>
    /// <param name="feature">The feature tag.</param>
    /// <returns>The typeface.</returns>
    private static Typeface OpenLayoutFace(uint feature)
    {
        var glyph = new GlyphTypeface(new(WriteFont(ControlledTrueTypeFont.CreateLineMetrics()))).CharacterToGlyphMap['A'];
        var bytes = ControlledTrueTypeFont.CreateWithLayout(true, ControlledTrueTypeFont.CreateLayoutTable(LatinScriptTag, feature, SingleSubstitution, [glyph]));
        var uri = new Uri(WriteFont(bytes));
        var names = new string[1];
        new GlyphTypeface(uri).FamilyNames!.Values.CopyTo(names, 0);
        return new(new FontFamily($"{uri.AbsoluteUri}#{names[0]}"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    }

    /// <summary>Writes a font to a temporary file that is deleted when the process exits.</summary>
    /// <param name="bytes">The font.</param>
    /// <returns>The path.</returns>
    private static string WriteFont(byte[] bytes)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-layout-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "layout.ttf");
        File.WriteAllBytes(path, bytes);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Directory.Delete(directory, true);
        return path;
    }
}
