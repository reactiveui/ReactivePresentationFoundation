// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the layout features that keep a face from showing text with nominal glyphs, as WPF's <c>FontFaceLayoutInfo</c> and <c>Typeface.CheckFastPathNominalGlyphs</c> decide it.</summary>
public sealed class NominalGlyphTypographyTests
{
    /// <summary>The <c>latn</c> script tag.</summary>
    private const uint Latin = 0x6C61746E;

    /// <summary>The <c>arab</c> script tag.</summary>
    private const uint Arabic = 0x61726162;

    /// <summary>The <c>liga</c> feature tag.</summary>
    private const uint Liga = 0x6C696761;

    /// <summary>The <c>kern</c> feature tag.</summary>
    private const uint Kern = 0x6B65726E;

    /// <summary>The <c>mark</c> feature tag.</summary>
    private const uint Mark = 0x6D61726B;

    /// <summary>The <c>locl</c> feature tag.</summary>
    private const uint Locl = 0x6C6F636C;

    /// <summary>The <c>smcp</c> feature tag, which is not one of the required features.</summary>
    private const uint Smcp = 0x736D6370;

    /// <summary>The lookup type of a single substitution or single positioning lookup.</summary>
    private const ushort SingleLookup = 1;

    /// <summary>The lookup type of a mark to base positioning lookup.</summary>
    private const ushort MarkToBase = 4;

    /// <summary>The number of bytes cut from the end of a layout table to make it malformed.</summary>
    private const int TruncatedBytes = 6;

    /// <summary>The text the checks use.</summary>
    private const string Text = "AB";

    /// <summary>The number of times the text is repeated to make a long text.</summary>
    private const int RepeatedPairs = 100;

    /// <summary>A face without layout tables has no typography, and its text is shown with nominal glyphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FaceWithoutLayoutTablesHasNoTypography()
    {
        var face = Open(ControlledTrueTypeFont.CreateLineMetrics());

        await Assert.That(face.TypographyAvailabilities).IsEqualTo(TypographyAvailabilities.None);
        await Assert.That(NominalGlyphs.Check(face, Text, CultureInfo.InvariantCulture)).IsTrue();
    }

    /// <summary>A required feature with a lookup that covers a fast text glyph is typography, in either table.</summary>
    /// <param name="isSubstitution">Whether the table is GSUB.</param>
    /// <param name="feature">The feature tag.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, Liga)]
    [Arguments(false, Kern)]
    public async Task RequiredFeatureOverFastTextGlyphsIsTypography(bool isSubstitution, uint feature)
    {
        var face = Open(isSubstitution, Latin, feature, SingleLookup);

        await Assert.That(face.TypographyAvailabilities).IsEqualTo(TypographyAvailabilities.FastTextTypographyAvailable | TypographyAvailabilities.Available);
        await Assert.That(NominalGlyphs.Check(face, Text, CultureInfo.InvariantCulture)).IsFalse();
    }

    /// <summary>A lookup whose coverage holds no fast text glyph does not count, and neither does a feature that is not required.</summary>
    /// <param name="feature">The feature tag.</param>
    /// <param name="coverGlyphZero">Whether the coverage holds only the missing glyph instead of a letter.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Liga, true)]
    [Arguments(Smcp, false)]
    public async Task LookupOutsideTheFastTextSetIsIgnored(uint feature, bool coverGlyphZero)
    {
        var face = coverGlyphZero
            ? Open(true, Latin, feature, SingleLookup, glyphs: [0])
            : Open(true, Latin, feature, SingleLookup);

        await Assert.That(face.TypographyAvailabilities).IsEqualTo(TypographyAvailabilities.None);
        await Assert.That(NominalGlyphs.Check(face, Text, CultureInfo.InvariantCulture)).IsTrue();
    }

    /// <summary>Mark attachment lookups are never counted as typography by the layout engine of WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkAttachmentIsNotCounted()
    {
        var face = Open(false, Latin, Mark, MarkToBase);

        await Assert.That(face.TypographyAvailabilities).IsEqualTo(TypographyAvailabilities.None);
    }

    /// <summary>A localized form for Latin is one of a major language and is risky for every culture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalizedFormOfALatinLanguageKeepsTheTextOffTheFastPath()
    {
        var face = Open(true, Latin, Locl, SingleLookup);

        await Assert.That((face.TypographyAvailabilities & TypographyAvailabilities.FastTextMajorLanguageLocalizedFormAvailable) != 0).IsTrue();
        await Assert.That(NominalGlyphs.Check(face, Text, new("en-US"))).IsFalse();
    }

    /// <summary>A localized form for another script matters for the cultures that are not major ones only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalizedFormOfAnotherScriptMattersForMinorCulturesOnly()
    {
        var face = Open(true, Arabic, Locl, SingleLookup);

        await Assert.That((face.TypographyAvailabilities & TypographyAvailabilities.FastTextExtraLanguageLocalizedFormAvailable) != 0).IsTrue();
        await Assert.That(NominalGlyphs.Check(face, Text, new("en-US"))).IsTrue();
        await Assert.That(NominalGlyphs.Check(face, Text, new("de"))).IsTrue();
        await Assert.That(NominalGlyphs.Check(face, Text, CultureInfo.InvariantCulture)).IsTrue();
        await Assert.That(NominalGlyphs.Check(face, Text, new("fr-FR"))).IsFalse();
    }

    /// <summary>A glyph that the face lacks is found in a long text of repeated characters, wherever it is, also after many characters that the face has.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedCharactersAreCheckedAgainstTheFace()
    {
        var face = Open(ControlledTrueTypeFont.CreateLineMetrics());
        var map = face.CharacterToGlyphMap;
        var missing = '\0';
        for (var letter = 'C'; letter <= 'Z' && missing == '\0'; letter++)
        {
            missing = map.ContainsKey(letter) ? '\0' : letter;
        }

        var repeated = string.Concat(Enumerable.Repeat(Text, RepeatedPairs));

        await Assert.That(missing).IsNotEqualTo('\0');
        await Assert.That(NominalGlyphs.Check(face, repeated, CultureInfo.InvariantCulture)).IsTrue();
        await Assert.That(NominalGlyphs.Check(face, repeated + missing, CultureInfo.InvariantCulture)).IsFalse();
        await Assert.That(NominalGlyphs.Check(face, missing + repeated, CultureInfo.InvariantCulture)).IsFalse();
    }

    /// <summary>A malformed layout table leaves no typography, as WPF keeps no partial result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedLayoutTableLeavesNoTypography()
    {
        var table = ControlledTrueTypeFont.CreateLayoutTable(Latin, Liga, SingleLookup, [Glyph('A')]);
        var face = Open(ControlledTrueTypeFont.CreateWithLayout(true, table.AsSpan(0, table.Length - TruncatedBytes).ToArray()));

        await Assert.That(face.TypographyAvailabilities).IsEqualTo(TypographyAvailabilities.None);
    }

    /// <summary>A character that the face has no glyph for is not nominal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingGlyphIsNotNominal()
    {
        var face = Open(ControlledTrueTypeFont.CreateLineMetrics());

        await Assert.That(NominalGlyphs.Check(face, "Aéééé", CultureInfo.InvariantCulture)).IsFalse();
    }

    /// <summary>The characters that need shaping or reordering are complex whatever the face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComplexCharactersAreNotSimple()
    {
        await Assert.That(NominalGlyphs.AreSimple("Abc éạあ中Ж")).IsTrue();
        await Assert.That(NominalGlyphs.AreSimple("é")).IsFalse();
        await Assert.That(NominalGlyphs.AreSimple("א")).IsFalse();
        await Assert.That(NominalGlyphs.AreSimple("😀")).IsFalse();
    }

    /// <summary>Opens a face with one layout table.</summary>
    /// <param name="isSubstitution">Whether the table is GSUB.</param>
    /// <param name="script">The script tag.</param>
    /// <param name="feature">The feature tag.</param>
    /// <param name="lookupType">The lookup type.</param>
    /// <param name="glyphs">The glyphs of the coverage; the glyph of the letter A when omitted.</param>
    /// <returns>The face.</returns>
    private static GlyphTypeface Open(bool isSubstitution, uint script, uint feature, ushort lookupType, ushort[]? glyphs = null) =>
        Open(ControlledTrueTypeFont.CreateWithLayout(isSubstitution, ControlledTrueTypeFont.CreateLayoutTable(script, feature, lookupType, glyphs ?? [Glyph('A')])));

    /// <summary>Opens a face from font bytes written to a temporary file.</summary>
    /// <param name="bytes">The font.</param>
    /// <returns>The face.</returns>
    private static GlyphTypeface Open(byte[] bytes)
    {
        var path = Path.Combine(Path.GetTempPath(), $"rpf-nominal-{Guid.NewGuid():N}.ttf");
        File.WriteAllBytes(path, bytes);
        try
        {
            var face = new GlyphTypeface(new(path));
            _ = face.GlyphCount;
            return face;
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Gets the glyph of a character of the fixture font.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The glyph.</returns>
    private static ushort Glyph(char character) => Open(ControlledTrueTypeFont.CreateLineMetrics()).CharacterToGlyphMap[character];
}
