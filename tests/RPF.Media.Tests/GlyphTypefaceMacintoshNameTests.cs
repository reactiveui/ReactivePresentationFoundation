// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the name records of the Macintosh platform in scripts and languages other than Roman and English.</summary>
public sealed class GlyphTypefaceMacintoshNameTests
{
    /// <summary>The name identifier of the copyright notice.</summary>
    private const int CopyrightNameId = 0;

    /// <summary>The name table tag.</summary>
    private const uint NameTag = 0x6E616D65;

    /// <summary>The size of the header of a name table of format zero.</summary>
    private const int HeaderSize = 6;

    /// <summary>The size of a name record.</summary>
    private const int RecordSize = 12;

    /// <summary>The Windows platform identifier.</summary>
    private const int WindowsPlatformId = 3;

    /// <summary>The offset of the record count in a name table.</summary>
    private const int CountField = 2;

    /// <summary>The offset of the storage offset in a name table.</summary>
    private const int StorageField = 4;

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

    /// <summary>The Macintosh script of Japanese.</summary>
    private const int MacJapanese = 1;

    /// <summary>The Macintosh script of Hebrew.</summary>
    private const int MacHebrew = 5;

    /// <summary>The Macintosh script of Russian (Cyrillic).</summary>
    private const int MacCyrillic = 7;

    /// <summary>The Macintosh language of Japanese.</summary>
    private const int JapaneseLanguage = 11;

    /// <summary>The Macintosh language of Hebrew.</summary>
    private const int HebrewLanguage = 10;

    /// <summary>The Macintosh language of Russian.</summary>
    private const int RussianLanguage = 32;

    /// <summary>The Macintosh language of an unassigned identifier.</summary>
    private const int UnassignedLanguage = 200;

    /// <summary>The Windows language of Russian.</summary>
    private const int WindowsRussian = 0x0419;

    /// <summary>The Windows platform encoding of Unicode text.</summary>
    private const int WindowsUnicode = 1;

    /// <summary>The number of copyright records of the first test.</summary>
    private const int RecordCountOfThree = 3;

    /// <summary>The decoded-text budget of the raw name reader.</summary>
    private const int Budget = 1000;

    /// <summary>The code page of Macintosh Cyrillic.</summary>
    private const int MacCyrillicCodePage = 10_007;

    /// <summary>The code page of Macintosh Hebrew.</summary>
    private const int MacHebrewCodePage = 10_005;

    /// <summary>The code page of Macintosh Japanese.</summary>
    private const int MacJapaneseCodePage = 10_001;

    /// <summary>Macintosh records of Cyrillic, Hebrew and Japanese text are decoded with the code page of their script and listed under the locale of their language.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScriptRecordsAreListedUnderTheirLanguage()
    {
        const string russian = "Привет";
        const string hebrew = "שלום";
        const string japanese = "あいう";
        var face = Open(
            (1, MacCyrillic, RussianLanguage, MacCyrillicCodePage, russian),
            (1, MacHebrew, HebrewLanguage, MacHebrewCodePage, hebrew),
            (1, MacJapanese, JapaneseLanguage, MacJapaneseCodePage, japanese));

        var copyrights = face.Copyrights;
        await Assert.That(copyrights[CultureInfo.GetCultureInfo("ru-RU")]).IsEqualTo(russian);
        await Assert.That(copyrights[CultureInfo.GetCultureInfo("he-IL")]).IsEqualTo(hebrew);
        await Assert.That(copyrights[CultureInfo.GetCultureInfo("ja-JP")]).IsEqualTo(japanese);
        await Assert.That(copyrights.Count).IsEqualTo(RecordCountOfThree);
    }

    /// <summary>A Windows record of a language wins over a Macintosh record of the same language, whichever comes first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsRecordWinsOverMacintoshScriptRecord()
    {
        var face = Open(
            (1, MacCyrillic, RussianLanguage, MacCyrillicCodePage, "Mac"),
            (WindowsPlatformId, WindowsUnicode, WindowsRussian, 0, "Windows"));

        await Assert.That(face.Copyrights.Count).IsEqualTo(1);
        await Assert.That(face.Copyrights[CultureInfo.GetCultureInfo("ru-RU")]).IsEqualTo("Windows");
    }

    /// <summary>A Macintosh record of a language without a Windows language identifier is not listed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnassignedMacintoshLanguageIsNotListed()
    {
        var face = Open((1, MacCyrillic, UnassignedLanguage, MacCyrillicCodePage, "Mac"));

        await Assert.That(face.Copyrights.Count).IsEqualTo(0);
    }

    /// <summary>The raw name records of the other Macintosh scripts carry their decoded text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RawRecordsOfMacintoshScriptsAreDecoded()
    {
        const string russian = "Привет";
        var face = Open((1, MacCyrillic, RussianLanguage, MacCyrillicCodePage, russian));

        string? decoded = null;
        foreach (var record in face.ReadRawNames(Budget).Records)
        {
            if (record.PlatformId == 1)
            {
                decoded = record.Text;
            }
        }

        await Assert.That(decoded).IsEqualTo(russian);
    }

    /// <summary>Opens a font whose name table has the Copyright records.</summary>
    /// <param name="records">The records: platform, encoding, language, code page of the text (zero for UTF-16) and text.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface Open(params (int Platform, int Encoding, int Language, int CodePage, string Text)[] records)
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames([new(CopyrightNameId, "x")]);
        var storage = new List<byte>();
        var table = new byte[HeaderSize + (RecordSize * records.Length)];
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(CountField), (ushort)records.Length);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(StorageField), (ushort)table.Length);
        for (var index = 0; index < records.Length; index++)
        {
            var (platform, encoding, language, codePage, text) = records[index];
            var data = codePage == 0 ? Encoding.BigEndianUnicode.GetBytes(text) : CodePagesEncodingProvider.Instance.GetEncoding(codePage)!.GetBytes(text);
            var record = HeaderSize + (RecordSize * index);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record), (ushort)platform);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record + EncodingField), (ushort)encoding);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record + LanguageField), (ushort)language);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record + NameIdField), CopyrightNameId);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record + LengthField), (ushort)data.Length);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(record + OffsetField), (ushort)storage.Count);
            storage.AddRange(data);
        }

        var font = SyntheticSfnt.WithTable(bytes, NameTag, [.. table, .. storage]);
        return new(new GlyphTypefaceContractTests.FontFixture(font).Uri);
    }
}
