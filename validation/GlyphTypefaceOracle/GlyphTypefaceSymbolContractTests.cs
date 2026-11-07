// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks observed native WPF Symbol classification on independent supported cmap fixtures.</summary>
public sealed class GlyphTypefaceSymbolContractTests
{
    /// <summary>The second glyph in the controlled face.</summary>
    private const ushort GlyphTwo = 2;

    /// <summary>The third glyph in the controlled face.</summary>
    private const ushort GlyphThree = 3;

    /// <summary>The fourth glyph in the controlled face.</summary>
    private const ushort GlyphFour = 4;

    /// <summary>The empty glyph in the controlled face.</summary>
    private const ushort GlyphFive = 5;

    /// <summary>The final glyph in the controlled face.</summary>
    private const ushort GlyphSix = 6;

    /// <summary>The normalized advance of a normal glyph in the controlled face.</summary>
    private const double NormalAdvance = 0.6;

    /// <summary>The normalized advance of the empty glyph in the controlled face.</summary>
    private const double EmptyAdvance = 0.3;

    /// <summary>The default caps height in the absence of valid height data.</summary>
    private const double DefaultCapsHeight = 0.7;

    /// <summary>The default x height in the absence of valid height data.</summary>
    private const double DefaultXHeight = 0.5;

    /// <summary>Both formats resolve aliases within the two windows and preserve valid direct mappings.</summary>
    /// <param name="format">The Windows symbol cmap format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(4)]
    [Arguments(12)]
    public async Task SymbolMapAliasesBothWindowsAndKeepsValidDirectGlyphs(int format)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateSymbolCharacterMap(
            (format, [(0, 1), (0x41, GlyphTwo), (0x42, 0), (0x43, ControlledTrueTypeFont.GlyphCount), (0x44, GlyphFour), (0x45, GlyphFive), (0x46, 0), (0xFF, GlyphTwo),
                (0x100, GlyphThree), (0xEFFF, GlyphFour), (0xF000, 0), (0xF041, 1), (0xF042, GlyphThree), (0xF043, GlyphTwo), (0xF044, ControlledTrueTypeFont.GlyphCount),
                (0xF045, 0), (0xF046, ControlledTrueTypeFont.GlyphCount), (0xF0FF, 0), (0xF100, GlyphSix)])));
        KeyValuePair<int, ushort>[] expected =
        [
            new(0, 1), new(0x41, GlyphTwo), new(0x42, GlyphThree), new(0x43, GlyphTwo), new(0x44, GlyphFour), new(0x45, GlyphFive), new(0xFF, GlyphTwo),
            new(0x100, GlyphThree), new(0xEFFF, GlyphFour), new(0xF000, 1), new(0xF041, 1), new(0xF042, GlyphThree), new(0xF043, GlyphTwo),
            new(0xF044, GlyphFour), new(0xF045, GlyphFive), new(0xF0FF, GlyphTwo), new(0xF100, GlyphSix),
        ];
        var map = face.CharacterToGlyphMap;

        await Assert.That(face.Symbol).IsTrue();
        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(face.AdvanceWidths[1]).IsEqualTo(NormalAdvance);
        await Assert.That(face.AdvanceWidths[GlyphFive]).IsEqualTo(EmptyAdvance);
        await Assert.That(map.Count).IsEqualTo(expected.Length);
        await Assert.That(map.SequenceEqual(expected)).IsTrue();
        var keys = new int[expected.Length];
        var values = new ushort[expected.Length];
        for (var index = 0; index < expected.Length; index++)
        {
            var (code, glyph) = expected[index];
            keys[index] = code;
            values[index] = glyph;
            await Assert.That(map.TryGetValue(code, out var found)).IsTrue();
            await Assert.That(found).IsEqualTo(glyph);
            await Assert.That(map.ContainsKey(code)).IsTrue();
            await Assert.That(map[code]).IsEqualTo(glyph);
        }

        await Assert.That(map.Keys.SequenceEqual(keys)).IsTrue();
        await Assert.That(map.Values.SequenceEqual(values)).IsTrue();
        await Assert.That(map.TryGetValue(0x46, out var missing)).IsFalse();
        await Assert.That(missing).IsEqualTo((ushort)0);
        await Assert.That(map.ContainsKey(0xF046)).IsFalse();
        await Assert.That(() => map[0xF046]).ThrowsExactly<KeyNotFoundException>();
    }

    /// <summary>The first Windows symbol record controls lookup even when another format follows.</summary>
    /// <param name="firstFormat">The format of the first record.</param>
    /// <param name="secondFormat">The format of the next record.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(4, 4)]
    [Arguments(4, 12)]
    [Arguments(12, 4)]
    [Arguments(12, 12)]
    public async Task FirstSymbolRecordControlsLookup(int firstFormat, int secondFormat)
    {
        var font = ControlledTrueTypeFont.CreateSymbolCharacterMap((firstFormat, [(0xF041, 1)]), (secondFormat, [(0x41, GlyphTwo), (0x42, GlyphThree)]));
        var face = CreateFace(font);
        KeyValuePair<int, ushort>[] expected = [new(0x41, 1), new(0xF041, 1)];
        await Assert.That(face.Symbol).IsTrue();
        await Assert.That(face.CharacterToGlyphMap.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>An empty first record still initializes the face and controls the map.</summary>
    /// <param name="format">The format of the empty record.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(4)]
    [Arguments(12)]
    public async Task EmptyFirstSymbolRecordDoesNotUseLaterMappings(int format)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateSymbolCharacterMap((format, []), (0x0C, [(0x41, GlyphTwo), (0x10000, GlyphThree)])));
        await Assert.That(face.Symbol).IsTrue();
        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(face.CharacterToGlyphMap.Count).IsEqualTo(0);
        await Assert.That(face.CharacterToGlyphMap.TryGetValue(0x41, out _)).IsFalse();
    }

    /// <summary>Format twelve retains supplementary mappings beyond the alias windows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SymbolFormatTwelveKeepsSupplementaryMappings()
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateSymbolCharacterMap((0x0C, [(0xF041, 1), (0x10000, GlyphThree)]), (0x04, [(0x41, GlyphTwo)])));
        KeyValuePair<int, ushort>[] expected = [new(0x41, 1), new(0xF041, 1), new(0x10000, GlyphThree)];
        await Assert.That(face.CharacterToGlyphMap.SequenceEqual(expected)).IsTrue();
        await Assert.That(face.CharacterToGlyphMap[0x10000]).IsEqualTo(GlyphThree);
    }

    /// <summary>Windows symbol maps expose directly stored surrogate code units in both formats.</summary>
    /// <param name="format">The Windows symbol cmap format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(4)]
    [Arguments(12)]
    public async Task SymbolMapKeepsExplicitSurrogateCodeUnits(int format)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateSymbolCharacterMap((format, [(0xD800, 1), (0xDFFF, GlyphTwo), (0xE000, GlyphThree)])));
        KeyValuePair<int, ushort>[] expected = [new(0xD800, 1), new(0xDFFF, GlyphTwo), new(0xE000, GlyphThree)];
        var map = face.CharacterToGlyphMap;
        await Assert.That(map.Count).IsEqualTo(expected.Length);
        await Assert.That(map.SequenceEqual(expected)).IsTrue();
        await Assert.That(map[0xD800]).IsEqualTo((ushort)1);
        await Assert.That(map[0xDFFF]).IsEqualTo(GlyphTwo);
        await Assert.That(map.TryGetValue(0xD801, out _)).IsFalse();
    }

    /// <summary>Symbol mappings are excluded from the letter-height glyph fallback.</summary>
    /// <param name="format">The Windows symbol cmap format.</param>
    /// <param name="first">The stored character for glyph one.</param>
    /// <param name="second">The stored character for glyph two.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(4, 0x48, 0x78)]
    [Arguments(4, 0xF048, 0xF078)]
    [Arguments(12, 0xF048, 0xF078)]
    public async Task SymbolMappingsDoNotSupplyLetterHeights(int format, int first, int second)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateSymbolLetterHeights(format, (first, 1), (second, GlyphTwo)));
        await Assert.That(face.CharacterToGlyphMap[0x48]).IsEqualTo((ushort)1);
        await Assert.That(face.CharacterToGlyphMap[0x78]).IsEqualTo(GlyphTwo);
        await Assert.That(face.CapsHeight).IsEqualTo(DefaultCapsHeight);
        await Assert.That(face.XHeight).IsEqualTo(DefaultXHeight);
    }

    /// <summary>Observed native symbol classification depends on cmap platform/encoding records.</summary>
    /// <param name="scenario">The independent cmap directory case.</param>
    /// <param name="expected">The measured native classification.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(1, true)]
    [Arguments(0x02, true)]
    [Arguments(0x03, true)]
    [Arguments(0x04, true)]
    [Arguments(0x05, true)]
    [Arguments(0x06, false)]
    [Arguments(0x07, false)]
    [Arguments(0x08, false)]
    [Arguments(0x09, false)]
    [Arguments(0x0A, false)]
    [Arguments(0x0B, false)]
    [Arguments(0x0C, true)]
    [Arguments(0x0D, true)]
    [Arguments(0x0E, false)]
    [Arguments(0x0F, false)]
    [Arguments(0x10, true)]
    public async Task SymbolMatchesObservedCmapDirectoryCases(int scenario, bool expected)
    {
        var face = CreateFace(CreateCase(scenario));
        await Assert.That(face.Symbol).IsEqualTo(expected);
    }

    /// <summary>Other encoding identities affect classification independently of the selected Unicode map.</summary>
    /// <param name="platform">The additional cmap platform.</param>
    /// <param name="encoding">The additional cmap encoding.</param>
    /// <param name="expected">The measured native classification.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0x05, true)]
    [Arguments(0, 0x06, false)]
    [Arguments(0x03, 0x02, false)]
    [Arguments(0x03, 0x03, false)]
    [Arguments(0x03, 0x04, false)]
    [Arguments(0x03, 0x05, false)]
    [Arguments(0x03, 0x06, true)]
    [Arguments(0x03, 0x07, true)]
    [Arguments(0x03, 0x08, true)]
    [Arguments(0x03, 0x09, true)]
    [Arguments(0x03, 0x0B, true)]
    public async Task AdditionalEncodingRecordsAffectSymbolClassification(int platform, int encoding, bool expected)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 0x03, 0x04, false), (platform, encoding, 0x04, false)));
        await Assert.That(face.Symbol).IsEqualTo(expected);
    }

    /// <summary>Checks measured PANOSE family influence against symbol and Unicode cmap directories.</summary>
    /// <param name="family">The independent PANOSE family.</param>
    /// <param name="symbolRecord">Whether the sole cmap record has Windows symbol identity.</param>
    /// <param name="expected">The measured native Symbol value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false, false)]
    [Arguments(0, true, true)]
    [Arguments(1, false, false)]
    [Arguments(0x03, false, false)]
    [Arguments(0x04, false, false)]
    [Arguments(0x06, false, false)]
    [Arguments(0x07, false, false)]
    [Arguments(0x08, false, false)]
    [Arguments(0x09, false, false)]
    [Arguments(0x0A, false, false)]
    [Arguments(0x0B, false, false)]
    [Arguments(0x02, false, false)]
    [Arguments(0x02, true, true)]
    [Arguments(0x05, false, true)]
    [Arguments(0x05, true, true)]
    public async Task SymbolMatchesObservedPanoseFamilyCases(int family, bool symbolRecord, bool expected)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateSymbolFamily(family, (0x03, symbolRecord ? 0 : 1, 0x04, false), (0, 0x03, 0x04, false)));
        await Assert.That(face.Symbol).IsEqualTo(expected);
    }

    /// <summary>Native PANOSE classification requires a sufficiently long OS/2 table regardless of version.</summary>
    /// <param name="length">The independently declared OS/2 length.</param>
    /// <param name="version">The independent OS/2 version word.</param>
    /// <param name="expected">The measured native Symbol classification.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x4D, 0, false)]
    [Arguments(0x4E, 0, true)]
    [Arguments(0x4F, 0, true)]
    [Arguments(0x4D, 0x04, false)]
    [Arguments(0x4E, 0x04, true)]
    [Arguments(0x4F, 0x04, true)]
    [Arguments(0x4D, 0xFFFF, false)]
    [Arguments(0x4E, 0xFFFF, true)]
    [Arguments(0x4F, 0xFFFF, true)]
    public async Task SymbolPanoseRequiresMinimumOs2LengthRegardlessOfVersion(int length, int version, bool expected)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateSymbolOs2(0x05, length, version));
        await Assert.That(face.Symbol).IsEqualTo(expected);
    }

    /// <summary>Reading Symbol requires completed initialization.</summary>
    /// <param name="begin">Whether initialization has started.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SymbolRequiresCompletedInitialization(bool begin)
    {
        var face = new GlyphTypeface();
        if (begin)
        {
            ((ISupportInitialize)face).BeginInit();
        }

        var error = await Assert.That(() => face.Symbol).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo("The operation fails because the object is not fully initialized.");
    }

    /// <summary>The cached classification survives relocation and replacement of the source font.</summary>
    /// <param name="symbol">The initialized classification.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SymbolRetainsInitializedFontAfterReplacement(bool symbol)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(CreateCase(symbol ? 1 : 0));
        var face = new GlyphTypeface(fixture.Uri);
        await Assert.That(face.Symbol).IsEqualTo(symbol);

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-symbol-relocated-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var relocated = Path.Combine(directory, "relocated.ttf");
        File.Move(fixture.Uri.LocalPath, relocated);
        FixtureFileLifetime.CreatedPaths.Add(relocated);
        await File.WriteAllBytesAsync(fixture.Uri.LocalPath, CreateCase(symbol ? 0 : 1));
        await Assert.That(face.Symbol).IsEqualTo(symbol);
    }

    /// <summary>Defines only explicitly measured directory combinations, without computing expected results.</summary>
    /// <param name="scenario">The selected independent combination.</param>
    /// <returns>The complete self-authored font bytes.</returns>
    private static byte[] CreateCase(int scenario) => scenario switch
    {
        0 => ControlledTrueTypeFont.CreateSymbol((0x03, 1, 0x04, false)),
        1 or 0x05 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 0x03, 0x04, false)),
        0x02 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 0, 0x04, false)),
        0x03 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 1, 0x04, false)),
        0x04 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 0x02, 0x04, false)),
        0x06 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 0x04, 0x04, false)),
        0x07 => ControlledTrueTypeFont.CreateSymbol((0, 0x04, 0x04, false), (0x03, 0, 0x04, false)),
        0x08 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0x03, 1, 0x04, false)),
        0x09 => ControlledTrueTypeFont.CreateSymbol((0x03, 1, 0x04, false), (0x03, 0, 0x04, false)),
        0x0A => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0x03, 0x0A, 0x0C, false)),
        0x0B => ControlledTrueTypeFont.CreateSymbol((0x03, 0x0A, 0x0C, false), (0x03, 0, 0x04, false)),
        0x0C => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x0C, false), (0, 0x03, 0x04, false)),
        0x0D => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0x03, 0, 0x04, false), (0, 0x03, 0x04, false)),
        0x0E => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0x03, 1, 0x04, true), (0, 0x03, 0x04, false)),
        0x0F => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0x03, 0x0A, 0x0C, true), (0, 0x03, 0x04, false)),
        0x10 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, true), (0, 0x03, 0x04, false)),
        _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
    };

    /// <summary>Retains each independently named font through native font-cache lifetime.</summary>
    /// <param name="bytes">The self-authored fixture bytes.</param>
    /// <returns>The initialized face.</returns>
    private static GlyphTypeface CreateFace(byte[] bytes) => new(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
}
