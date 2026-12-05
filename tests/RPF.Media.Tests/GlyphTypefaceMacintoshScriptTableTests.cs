// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>
/// Checks the built-in tables of the Macintosh single-byte scripts. The expected characters are entries of the Apple mapping tables published by the
/// Unicode Consortium (ROMAN.TXT, ICELAND.TXT, TURKISH.TXT, CROATIAN.TXT, ROMANIAN.TXT, CENTEURO.TXT, CYRILLIC.TXT, GREEK.TXT, HEBREW.TXT, ARABIC.TXT and THAI.TXT).
/// </summary>
public sealed class GlyphTypefaceMacintoshScriptTableTests
{
    /// <summary>The Macintosh script of Roman text.</summary>
    private const int Roman = 0;

    /// <summary>The Macintosh script of Japanese.</summary>
    private const int Japanese = 1;

    /// <summary>The Macintosh script of Arabic.</summary>
    private const int Arabic = 4;

    /// <summary>The Macintosh script of Hebrew.</summary>
    private const int Hebrew = 5;

    /// <summary>The Macintosh script of Greek.</summary>
    private const int Greek = 6;

    /// <summary>The Macintosh script of Russian (Cyrillic).</summary>
    private const int Cyrillic = 7;

    /// <summary>The Macintosh script of Thai.</summary>
    private const int Thai = 21;

    /// <summary>The Macintosh script of Central European (Slavic) text.</summary>
    private const int CentralEuropean = 29;

    /// <summary>The Macintosh language of English, which selects the plain Roman table.</summary>
    private const int English = 0;

    /// <summary>The Macintosh language of Icelandic.</summary>
    private const int Icelandic = 15;

    /// <summary>The Macintosh language of Turkish.</summary>
    private const int Turkish = 17;

    /// <summary>The Macintosh language of Croatian.</summary>
    private const int Croatian = 18;

    /// <summary>The Macintosh language of Romanian.</summary>
    private const int Romanian = 37;

    /// <summary>The Macintosh language of Ukrainian.</summary>
    private const int Ukrainian = 45;

    /// <summary>The Macintosh language of Russian.</summary>
    private const int Russian = 32;

    /// <summary>The first byte of the upper half.</summary>
    private const int FirstUpperByte = 0x80;

    /// <summary>The number of bytes of the upper half.</summary>
    private const int UpperHalfLength = 128;

    /// <summary>The number of bytes the Thai table does not define: 0x90, 0x9F and 0xFC to 0xFF.</summary>
    private const int ThaiUndefined = 6;

    /// <summary>The replacement character of an undefined byte.</summary>
    private const char Replacement = '�';

    /// <summary>The Shift-JIS code of hiragana A.</summary>
    private const int HiraganaLead = 0x82;

    /// <summary>The trail byte of hiragana A.</summary>
    private const int HiraganaTrail = 0xA0;

    /// <summary>The length of a hexadecimal byte in a sample.</summary>
    private const int HexLength = 2;

    /// <summary>The offset of the character in a sample entry.</summary>
    private const int SampleCharacterOffset = 3;

    /// <summary>The name identifier of the family name.</summary>
    private const int FamilyNameId = 1;

    /// <summary>The size of the header of a name table of format zero.</summary>
    private const int NameHeaderSize = 6;

    /// <summary>The size of a name record.</summary>
    private const int NameRecordSize = 12;

    /// <summary>The offset of the encoding in a name record.</summary>
    private const int EncodingField = 2;

    /// <summary>The offset of the language in a name record.</summary>
    private const int LanguageField = 4;

    /// <summary>The offset of the name identifier in a name record.</summary>
    private const int NameIdField = 6;

    /// <summary>The offset of the length in a name record.</summary>
    private const int LengthField = 8;

    /// <summary>The offset of the storage offset in a name record.</summary>
    private const int OffsetField = 10;

    /// <summary>The offset of the storage offset in a name table.</summary>
    private const int StorageField = 4;

    /// <summary>The offset of the record count in a name table.</summary>
    private const int CountField = 2;

    /// <summary>The offset of the language in a format-0 character map subtable.</summary>
    private const int CmapLanguageField = 4;

    /// <summary>The glyph of the mapped character.</summary>
    private const int MappedGlyph = 2;

    /// <summary>The glyph of the letter A.</summary>
    private const int LetterGlyph = 1;

    /// <summary>The character code of the letter A.</summary>
    private const int LetterA = 0x41;

    /// <summary>The name table tag.</summary>
    private const uint NameTag = 0x6E616D65;

    /// <summary>The Macintosh platform.</summary>
    private const int MacintoshPlatform = 1;

    /// <summary>The Macintosh Cyrillic bytes of the word that the family name test uses: the letters P, r, i, v, e, t of the Russian greeting, 0x8F 0xF0 0xE8 0xE2 0xE5 0xF2.</summary>
    private const string CyrillicGreeting = "8FF0E8E2E5F2";

    /// <summary>Every byte of the upper half decodes to a character of the table; only the bytes that the table leaves undefined become U+FFFD.</summary>
    /// <param name="script">The Macintosh script.</param>
    /// <param name="language">The Macintosh language.</param>
    /// <param name="undefined">The number of undefined bytes.</param>
    /// <param name="sample">Entries of the published table: the byte in hexadecimal, an equals sign and the code point in hexadecimal, separated by commas.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Roman, English, 0, "80=00C4,A5=2022,C6=2206,DB=20AC,E0=2021,F0=F8FF,FE=02DB,FF=02C7")]
    [Arguments(Roman, Icelandic, 0, "80=00C4,DB=20AC,E0=00FD,FF=02C7")]
    [Arguments(Roman, Turkish, 0, "80=00C4,DB=011F,E0=2021,FF=02C7")]
    [Arguments(Roman, Croatian, 0, "C6=0106,DB=20AC,E0=2013,F0=0111,FE=00E6,FF=02C7")]
    [Arguments(Roman, Romanian, 0, "AE=0102,AF=0218,BE=0103,DB=20AC,FF=02C7")]
    [Arguments(CentralEuropean, English, 0, "80=00C4,DB=0158,E0=0157,F0=016B,FE=0122,FF=02C7")]
    [Arguments(Cyrillic, English, 0, "80=0410,A2=0490,B6=0491,DB=045F,E0=0430,F0=0440,FE=044E,FF=20AC")]
    [Arguments(Cyrillic, Ukrainian, 0, "80=0410,A2=0490,B6=0491,DB=045F,E0=0430,F0=0440,FE=044E,FF=20AC")]
    [Arguments(Greek, English, 0, "80=00C4,A5=039E,C6=03A4,DB=03AD,E0=03CD,F0=03C0,FE=03B0,FF=00AD")]
    [Arguments(Hebrew, English, 0, "80=00C4,A5=0025,C6=05BC,DB=05B1,E0=05D0,F0=05E0,FE=005B,FF=007C")]
    [Arguments(Arabic, English, 0, "80=00C4,A5=066A,C6=0626,DB=005B,E0=0640,F0=0650,FE=0698,FF=06D2")]
    [Arguments(Thai, English, ThaiUndefined, "80=00AB,A5=0E05,C6=0E26,DB=2060,E0=0E40,F0=0E50")]
    public async Task UpperHalfFollowsTheAppleTable(int script, int language, int undefined, string sample)
    {
        var bytes = new byte[UpperHalfLength];
        for (var index = 0; index < bytes.Length; index++)
        {
            bytes[index] = (byte)(FirstUpperByte + index);
        }

        var decoded = OpenTypeMacintoshEncodings.TryDecodeName(bytes, script, language, out var text);

        await Assert.That(decoded).IsTrue();
        await Assert.That(text.Length).IsEqualTo(UpperHalfLength);
        await Assert.That(text.AsSpan().Count(Replacement)).IsEqualTo(undefined);
        foreach (var entry in sample.Split(','))
        {
            var code = int.Parse(entry.AsSpan(0, HexLength), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var expected = int.Parse(entry.AsSpan(SampleCharacterOffset), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            await Assert.That((int)text[code - FirstUpperByte]).IsEqualTo(expected);
        }
    }

    /// <summary>The lower half of a single-byte script is ASCII, and the text of a name stops at no byte of its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LowerHalfIsAscii()
    {
        var decoded = OpenTypeMacintoshEncodings.TryDecodeName("Rpf 123"u8, Hebrew, English, out var text);

        await Assert.That(decoded).IsTrue();
        await Assert.That(text).IsEqualTo("Rpf 123");
    }

    /// <summary>A double-byte script is decoded with the code page of the host, and a text that ends inside a character is skipped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DoubleByteScriptUsesTheHostCodePageAndRejectsATruncatedCharacter()
    {
        var whole = OpenTypeMacintoshEncodings.TryDecodeName([(byte)LetterA, HiraganaLead, HiraganaTrail], Japanese, English, out var text);
        var truncated = OpenTypeMacintoshEncodings.TryDecodeName([(byte)LetterA, HiraganaLead], Japanese, English, out _);

        await Assert.That(whole).IsTrue();
        await Assert.That(text).IsEqualTo("Aあ");
        await Assert.That(truncated).IsFalse();
    }

    /// <summary>A script without a table or a code page cannot be decoded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownScriptIsNotDecoded()
    {
        const int unassignedScript = 30;

        await Assert.That(OpenTypeMacintoshEncodings.CanDecode(unassignedScript, English)).IsFalse();
        await Assert.That(OpenTypeMacintoshEncodings.TryDecodeName("A"u8, unassignedScript, English, out _)).IsFalse();
    }

    /// <summary>A font whose only family name is a Macintosh Cyrillic record is named with the text of the built-in table, in the locale of the record language.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FamilyNameOfANonRomanScriptRecordIsDecoded()
    {
        var face = OpenWithFamilyName(Cyrillic, Russian, Convert.FromHexString(CyrillicGreeting));

        var names = face.FamilyNames ?? new Dictionary<CultureInfo, string>();

        await Assert.That(names[CultureInfo.GetCultureInfo("ru-RU")]).IsEqualTo("Привет");
        await Assert.That(names.Count).IsEqualTo(1);
    }

    /// <summary>The byte map of a Macintosh script is converted to Unicode with the table of the script and of the language of the map.</summary>
    /// <param name="script">The Macintosh script.</param>
    /// <param name="storedLanguage">The language field of the subtable: zero, or the Macintosh language plus one.</param>
    /// <param name="entry">The character code in hexadecimal, an equals sign and the expected Unicode code point in hexadecimal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Roman, 0, "DB=20AC")]
    [Arguments(Roman, Turkish + 1, "DB=011F")]
    [Arguments(Roman, Icelandic + 1, "E0=00FD")]
    [Arguments(Roman, Croatian + 1, "F0=0111")]
    [Arguments(Roman, Romanian + 1, "AF=0218")]
    [Arguments(CentralEuropean, 0, "DB=0158")]
    [Arguments(Cyrillic, 0, "80=0410")]
    [Arguments(Greek, 0, "FE=03B0")]
    [Arguments(Hebrew, 0, "E0=05D0")]
    [Arguments(Arabic, 0, "E0=0640")]
    [Arguments(Thai, 0, "E0=0E40")]
    public async Task ByteMapIsConvertedWithTheTableOfTheScript(int script, int storedLanguage, string entry)
    {
        var code = int.Parse(entry.AsSpan(0, HexLength), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var expected = int.Parse(entry.AsSpan(SampleCharacterOffset), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var map = SyntheticSfnt.CmapFormat0(new Dictionary<int, int> { [code] = MappedGlyph, [LetterA] = LetterGlyph });
        BinaryPrimitives.WriteUInt16BigEndian(map.AsSpan(CmapLanguageField), (ushort)storedLanguage);
        var face = GlyphTypefaceLegacyCmapTests.Open(SyntheticSfnt.Cmap((SyntheticSfnt.MacintoshPlatform, script, map)));

        await Assert.That(face.CharacterToGlyphMap[expected]).IsEqualTo(MappedGlyph);
        await Assert.That(face.CharacterToGlyphMap[LetterA]).IsEqualTo(LetterGlyph);
        await Assert.That(face.CharacterToGlyphMap.Count).IsEqualTo(MappedGlyph);
    }

    /// <summary>Opens a font whose name table has one family name record of the Macintosh platform.</summary>
    /// <param name="script">The Macintosh script.</param>
    /// <param name="language">The Macintosh language.</param>
    /// <param name="text">The encoded name.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface OpenWithFamilyName(int script, int language, byte[] text)
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames([new(FamilyNameId, "x")]);
        var table = new byte[NameHeaderSize + NameRecordSize];
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(CountField), 1);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(StorageField), (ushort)table.Length);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(NameHeaderSize), MacintoshPlatform);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(NameHeaderSize + EncodingField), (ushort)script);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(NameHeaderSize + LanguageField), (ushort)language);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(NameHeaderSize + NameIdField), FamilyNameId);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(NameHeaderSize + LengthField), (ushort)text.Length);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(NameHeaderSize + OffsetField), 0);
        var font = SyntheticSfnt.WithTable(bytes, NameTag, [.. table, .. text]);
        return new(new GlyphTypefaceContractTests.FontFixture(font).Uri);
    }
}
