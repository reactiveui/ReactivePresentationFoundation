// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the character maps of the legacy Windows code pages and of the Macintosh scripts, and the high-byte format 2.</summary>
public sealed class GlyphTypefaceLegacyCmapTests
{
    /// <summary>The design units per em of the test fonts.</summary>
    private const int UnitsPerEm = 1000;

    /// <summary>The advance of the glyphs of the test fonts.</summary>
    private const int GlyphAdvance = 500;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The code page of Macintosh Greek.</summary>
    private const int MacGreekCodePage = 10_006;

    /// <summary>The code page of Macintosh Arabic.</summary>
    private const int MacArabicCodePage = 10_004;

    /// <summary>The code page of Macintosh Japanese.</summary>
    private const int MacJapaneseCodePage = 10_001;

    /// <summary>The code page of Macintosh Traditional Chinese.</summary>
    private const int MacTraditionalChineseCodePage = 10_002;

    /// <summary>The code page of Macintosh Korean.</summary>
    private const int MacKoreanCodePage = 10_003;

    /// <summary>The code page of Macintosh Simplified Chinese.</summary>
    private const int MacSimplifiedChineseCodePage = 10_008;

    /// <summary>The number of glyphs of the test fonts.</summary>
    private const int GlyphCount = 4;

    /// <summary>The first glyph that a map assigns.</summary>
    private const int FirstGlyph = 1;

    /// <summary>The second glyph that a map assigns.</summary>
    private const int SecondGlyph = 2;

    /// <summary>The third glyph that a map assigns.</summary>
    private const int ThirdGlyph = 3;

    /// <summary>The Windows encoding of Shift-JIS.</summary>
    private const int WindowsShiftJis = 2;

    /// <summary>The Windows encoding of the People's Republic of China (GBK).</summary>
    private const int WindowsPrc = 3;

    /// <summary>The Windows encoding of Big5.</summary>
    private const int WindowsBig5 = 4;

    /// <summary>The Windows encoding of Wansung.</summary>
    private const int WindowsWansung = 5;

    /// <summary>The Windows encoding of Unicode text.</summary>
    private const int WindowsUnicode = 1;

    /// <summary>The Macintosh script of Japanese.</summary>
    private const int MacJapanese = 1;

    /// <summary>The Macintosh script of Traditional Chinese.</summary>
    private const int MacTraditionalChinese = 2;

    /// <summary>The Macintosh script of Korean.</summary>
    private const int MacKorean = 3;

    /// <summary>The Macintosh script of Arabic.</summary>
    private const int MacArabic = 4;

    /// <summary>The Macintosh script of Hebrew.</summary>
    private const int MacHebrew = 5;

    /// <summary>The Macintosh script of Greek.</summary>
    private const int MacGreek = 6;

    /// <summary>The Macintosh script of Russian (Cyrillic).</summary>
    private const int MacCyrillic = 7;

    /// <summary>The Macintosh script of Simplified Chinese.</summary>
    private const int MacSimplifiedChinese = 25;

    /// <summary>The Shift-JIS code of hiragana A.</summary>
    private const int ShiftJisHiraganaA = 0x82A0;

    /// <summary>The Unicode code of hiragana A.</summary>
    private const int UnicodeHiraganaA = 0x3042;

    /// <summary>The Shift-JIS code of half-width katakana A, a one-byte code.</summary>
    private const int ShiftJisHalfWidthA = 0xB1;

    /// <summary>The Unicode code of half-width katakana A.</summary>
    private const int UnicodeHalfWidthA = 0xFF71;

    /// <summary>The first code of the hangul syllables and of the GB2312 and KS C 5601 level one rows.</summary>
    private const int RowOneCode = 0xB0A1;

    /// <summary>The Unicode code of the first Chinese character of GBK row one.</summary>
    private const int UnicodeGbkFirst = 0x554A;

    /// <summary>The Unicode code of the first hangul syllable.</summary>
    private const int UnicodeHangulGa = 0xAC00;

    /// <summary>The Big5 code of the ideograph one.</summary>
    private const int Big5One = 0xA440;

    /// <summary>The Unicode code of the ideograph one.</summary>
    private const int UnicodeOne = 0x4E00;

    /// <summary>The ASCII code of the letter A.</summary>
    private const int LetterA = 0x41;

    /// <summary>The Macintosh Cyrillic code of the capital letter A.</summary>
    private const int MacCyrillicCapitalA = 0x80;

    /// <summary>The Unicode code of the Cyrillic capital letter A.</summary>
    private const int UnicodeCyrillicCapitalA = 0x0410;

    /// <summary>The Macintosh Hebrew code of alef.</summary>
    private const int MacHebrewAlef = 0xE0;

    /// <summary>The Unicode code of alef.</summary>
    private const int UnicodeAlef = 0x05D0;

    /// <summary>A code that stands for a character in the Macintosh Greek and Arabic code pages.</summary>
    private const int UpperHalfCode = 0xC7;

    /// <summary>A format 2 map of Shift-JIS maps one-byte codes and two-byte codes to the Unicode characters of the code page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftJisHighByteMapIsConvertedToUnicode()
    {
        var map = SyntheticCmap.Format2(
            new Dictionary<int, int> { [LetterA] = FirstGlyph, [ShiftJisHalfWidthA] = ThirdGlyph },
            new Dictionary<int, int> { [ShiftJisHiraganaA] = SecondGlyph });
        var face = Open(SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, WindowsShiftJis, map)));

        await Assert.That(face.CharacterToGlyphMap[LetterA]).IsEqualTo(FirstGlyph);
        await Assert.That(face.CharacterToGlyphMap[UnicodeHiraganaA]).IsEqualTo(SecondGlyph);
        await Assert.That(face.CharacterToGlyphMap[UnicodeHalfWidthA]).IsEqualTo(ThirdGlyph);
        await Assert.That(face.CharacterToGlyphMap.Count).IsEqualTo(ThirdGlyph);
    }

    /// <summary>A format 2 map of GBK, Big5 and Wansung maps the double-byte codes to the Unicode characters of the code page.</summary>
    /// <param name="encoding">The Windows encoding of the record.</param>
    /// <param name="code">The double-byte code.</param>
    /// <param name="expected">The Unicode character of the code.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(WindowsPrc, RowOneCode, UnicodeGbkFirst)]
    [Arguments(WindowsBig5, Big5One, UnicodeOne)]
    [Arguments(WindowsWansung, RowOneCode, UnicodeHangulGa)]
    public async Task DoubleByteCodePagesAreConvertedToUnicode(int encoding, int code, int expected)
    {
        var map = SyntheticCmap.Format2(new Dictionary<int, int> { [LetterA] = FirstGlyph }, new Dictionary<int, int> { [code] = SecondGlyph });
        var face = Open(SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, encoding, map)));

        await Assert.That(face.CharacterToGlyphMap[expected]).IsEqualTo(SecondGlyph);
        await Assert.That(face.CharacterToGlyphMap[LetterA]).IsEqualTo(FirstGlyph);
    }

    /// <summary>A format 4 map of a legacy Windows record is converted from its code page as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SegmentMappingOfALegacyRecordIsConvertedToUnicode()
    {
        var map = SyntheticCmap.Format4(new Dictionary<int, int> { [RowOneCode] = SecondGlyph, [LetterA] = FirstGlyph });
        var face = Open(SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, WindowsPrc, map)));

        await Assert.That(face.CharacterToGlyphMap[UnicodeGbkFirst]).IsEqualTo(SecondGlyph);
        await Assert.That(face.CharacterToGlyphMap[LetterA]).IsEqualTo(FirstGlyph);
    }

    /// <summary>The Macintosh scripts other than Roman convert their codes with the code page of the script.</summary>
    /// <param name="script">The Macintosh script of the record.</param>
    /// <param name="code">The one-byte code.</param>
    /// <param name="expected">The Unicode character of the code.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(MacCyrillic, MacCyrillicCapitalA, UnicodeCyrillicCapitalA)]
    [Arguments(MacHebrew, MacHebrewAlef, UnicodeAlef)]
    public async Task MacintoshScriptByteMapIsConvertedToUnicode(int script, int code, int expected)
    {
        var map = SyntheticSfnt.CmapFormat0(new Dictionary<int, int> { [code] = SecondGlyph, [LetterA] = FirstGlyph });
        var face = Open(SyntheticSfnt.Cmap((SyntheticSfnt.MacintoshPlatform, script, map)));

        await Assert.That(face.CharacterToGlyphMap[expected]).IsEqualTo(SecondGlyph);
        await Assert.That(face.CharacterToGlyphMap[LetterA]).IsEqualTo(FirstGlyph);
        await Assert.That(face.CharacterToGlyphMap.ContainsKey(code)).IsFalse();
    }

    /// <summary>The Greek and Arabic scripts convert the codes of the upper half as the code page of the script does.</summary>
    /// <param name="script">The Macintosh script of the record.</param>
    /// <param name="codePage">The .NET code page of the script.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(MacGreek, MacGreekCodePage)]
    [Arguments(MacArabic, MacArabicCodePage)]
    public async Task MacintoshGreekAndArabicMapsAreConvertedWithTheirCodePage(int script, int codePage)
    {
        var expected = CodePagesEncodingProvider.Instance.GetEncoding(codePage)!.GetString([UpperHalfCode])[0];
        var map = SyntheticSfnt.CmapFormat6(UpperHalfCode, SecondGlyph);
        var face = Open(SyntheticSfnt.Cmap((SyntheticSfnt.MacintoshPlatform, script, map)));

        await Assert.That(expected).IsNotEqualTo('?');
        await Assert.That(face.CharacterToGlyphMap[expected]).IsEqualTo(SecondGlyph);
    }

    /// <summary>The Macintosh Japanese, Traditional Chinese, Korean and Simplified Chinese scripts read format 2 maps with their double-byte code pages.</summary>
    /// <param name="script">The Macintosh script of the record.</param>
    /// <param name="code">The double-byte code.</param>
    /// <param name="codePage">The .NET code page of the script.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(MacJapanese, ShiftJisHiraganaA, MacJapaneseCodePage)]
    [Arguments(MacTraditionalChinese, Big5One, MacTraditionalChineseCodePage)]
    [Arguments(MacKorean, RowOneCode, MacKoreanCodePage)]
    [Arguments(MacSimplifiedChinese, RowOneCode, MacSimplifiedChineseCodePage)]
    public async Task MacintoshDoubleByteScriptsAreConvertedWithTheirCodePage(int script, int code, int codePage)
    {
        var expected = CodePagesEncodingProvider.Instance.GetEncoding(codePage)!.GetString([(byte)(code >> ByteBits), (byte)code]);
        var map = SyntheticCmap.Format2(new Dictionary<int, int> { [LetterA] = FirstGlyph }, new Dictionary<int, int> { [code] = SecondGlyph });
        var face = Open(SyntheticSfnt.Cmap((SyntheticSfnt.MacintoshPlatform, script, map)));

        await Assert.That(expected.Length).IsEqualTo(1);
        await Assert.That(face.CharacterToGlyphMap[expected[0]]).IsEqualTo(SecondGlyph);
        await Assert.That(face.CharacterToGlyphMap[LetterA]).IsEqualTo(FirstGlyph);
    }

    /// <summary>A Unicode record is preferred to a legacy code page record, and Macintosh Roman to the other legacy records.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnicodeRecordWinsOverLegacyRecordsAndRomanWinsOverCodePages()
    {
        var legacy = SyntheticCmap.Format2(new Dictionary<int, int> { [LetterA] = ThirdGlyph }, new Dictionary<int, int>());
        var roman = SyntheticSfnt.CmapFormat0(new Dictionary<int, int> { [LetterA] = SecondGlyph });
        var unicode = SyntheticSfnt.CmapFormat6(LetterA, FirstGlyph);

        var withRoman = Open(SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, WindowsShiftJis, legacy), (SyntheticSfnt.MacintoshPlatform, 0, roman)));
        var withUnicode = Open(SyntheticSfnt.Cmap(
            (SyntheticSfnt.WindowsPlatform, WindowsShiftJis, legacy),
            (SyntheticSfnt.MacintoshPlatform, 0, roman),
            (SyntheticSfnt.WindowsPlatform, WindowsUnicode, unicode)));

        await Assert.That(withRoman.CharacterToGlyphMap[LetterA]).IsEqualTo(SecondGlyph);
        await Assert.That(withUnicode.CharacterToGlyphMap[LetterA]).IsEqualTo(FirstGlyph);
    }

    /// <summary>A format 2 subtable whose sub-header key is not a multiple of eight is a damaged font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HighByteMapWithMisalignedKeyIsRejected()
    {
        var map = SyntheticCmap.Format2(new Dictionary<int, int> { [LetterA] = FirstGlyph }, new Dictionary<int, int> { [ShiftJisHiraganaA] = SecondGlyph });
        const int firstKeyOffset = 6;
        map[firstKeyOffset + 1] = 1;

        await Assert.That(() => Open(SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, WindowsShiftJis, map)))).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Opens a font with four glyphs and the given character map.</summary>
    /// <param name="cmap">The cmap table.</param>
    /// <returns>The glyph typeface.</returns>
    internal static GlyphTypeface Open(byte[] cmap)
    {
        const int ascent = 800;
        const int descent = -200;
        var tables = new List<(uint Tag, byte[] Data)>
        {
            (SyntheticSfnt.HeadTag, SyntheticSfnt.Head(UnitsPerEm)),
            (SyntheticSfnt.HheaTag, SyntheticSfnt.Hhea(ascent, descent, GlyphCount)),
            (SyntheticSfnt.MaxpTag, SyntheticSfnt.Maxp(GlyphCount)),
            (SyntheticSfnt.HmtxTag, SyntheticSfnt.Hmtx(0, GlyphAdvance, GlyphAdvance, GlyphAdvance)),
            (SyntheticSfnt.CmapTag, cmap),
        };
        var font = SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables);
        return new(new GlyphTypefaceContractTests.FontFixture(font).Uri);
    }
}
