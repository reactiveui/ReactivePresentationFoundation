// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks independent binary naming fixtures and bounded Unicode decoding.</summary>
public sealed class OpenTypeFontNamesTests
{
    /// <summary>The SFNT name table tag.</summary>
    private const uint NameTag = 0x6E616D65;

    /// <summary>The small fixture decode budget in UTF-16 code units.</summary>
    private const int FixtureBudget = 100;

    /// <summary>A format-0 table with English and French Windows family-name records.</summary>
    private const string Multilingual =
        "00000002001E" +
        "000300010409000100080000" +
        "00030001040C000100080008" +
        "004E0061006D0065004E006F006D0073";

    /// <summary>A format-1 table with a language-tagged family name.</summary>
    private const string Tagged =
        "000100010018" +
        "000300018000000100080000" +
        "0001" +
        "000A0008" +
        "004E006F006D007300660072002D00430041";

    /// <summary>Checks raw language identities without invoking locale databases.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsMultilingualNamesInSourceOrder()
    {
        var names = Parse(Multilingual);
        await Assert.That(names.Format).IsEqualTo((ushort?)0);
        await Assert.That(names.Records.Count).IsEqualTo(0x02);
        await Assert.That(names.Records[0].Text).IsEqualTo("Name");
        await Assert.That(names.Records[1].Text).IsEqualTo("Noms");
        await Assert.That(names.Records[0].LanguageId).IsEqualTo((ushort)0x0409);
        await Assert.That(names.Records[1].LanguageId).IsEqualTo((ushort)0x040C);
        await Assert.That(names.Records[0].NameId).IsEqualTo((ushort)1);
        await Assert.That(names.Records[0].LanguageTag).IsNull();
        await Assert.That(names.LanguageTags.Count).IsEqualTo(0);
    }

    /// <summary>Checks strict decoding of each explicitly supported platform encoding.</summary>
    /// <param name="record">The independently encoded record header.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("000000000000001300040000")]
    [Arguments("000000010000001300040000")]
    [Arguments("000000020000001300040000")]
    [Arguments("000000030000001300040000")]
    [Arguments("000000040000001300040000")]
    [Arguments("000300000409001300040000")]
    [Arguments("000300010409001300040000")]
    [Arguments("000300020409001300040000")]
    [Arguments("000300030409001300040000")]
    [Arguments("000300040409001300040000")]
    [Arguments("000300050409001300040000")]
    [Arguments("000300060409001300040000")]
    [Arguments("0003000A0409001300040000")]
    public async Task DecodesSupportedUnicodeEncodings(string record)
    {
        var names = Parse($"000000010012{record}D83DDE00");
        await Assert.That(names.Records[0].Text).IsEqualTo("😀");
        await Assert.That(names.Records[0].ByteLength).IsEqualTo((ushort)0x04);
    }

    /// <summary>Checks tag association and verbatim casing without culture canonicalization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResolvesFormatOneLanguageTagReferences()
    {
        var names = Parse(Tagged);
        await Assert.That(names.Format).IsEqualTo((ushort?)1);
        await Assert.That(names.Records[0].LanguageId).IsEqualTo((ushort)0x8000);
        await Assert.That(names.Records[0].LanguageTag).IsEqualTo("fr-CA");
        await Assert.That(names.LanguageTags[0]).IsEqualTo("fr-CA");
        await Assert.That(names.Records[0].Text).IsEqualTo("Noms");
        await Assert.That(names.Records[0].HasValidLanguageReference).IsTrue();
    }

    /// <summary>Checks that unsupported encodings stay visible without fabricated decoded text.</summary>
    /// <param name="record">The unsupported record metadata.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("000100000000000100030000")]
    [Arguments("000300070804000100030000")]
    [Arguments("000000050000000100030000")]
    public async Task PreservesUnsupportedEncodingRecords(string record)
    {
        var names = Parse($"000000010012{record}414243");
        await Assert.That(names.Records.Count).IsEqualTo(1);
        await Assert.That(names.Records[0].Text).IsNull();
        await Assert.That(names.Records[0].ByteLength).IsEqualTo((ushort)0x03);
        await Assert.That(names.Records[0].StorageOffset).IsEqualTo((ushort)0);
    }

    /// <summary>Retains unsupported records without hiding subsequent Unicode records.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsMixedEncodingsWithoutDiscardingRecords()
    {
        var names = Parse(
            "00000002001E" +
            "000100000000000100030000" +
            "000300010409000100080003" +
            "414243004E0061006D0065");
        await Assert.That(names.Records.Count).IsEqualTo(0x02);
        await Assert.That(names.Records[0].Text).IsNull();
        await Assert.That(names.Records[1].Text).IsEqualTo("Name");
        await Assert.That(names.Records[1].StorageOffset).IsEqualTo((ushort)0x03);
    }

    /// <summary>Leaves platform-specific identifiers raw within a format-1 table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesUntaggedFormatOneLanguages()
    {
        var names = Parse("0001000100140003000104090001000800000000004E0061006D0065");
        await Assert.That(names.Records[0].LanguageId).IsEqualTo((ushort)0x0409);
        await Assert.That(names.Records[0].LanguageTag).IsNull();
        await Assert.That(names.Records[0].Text).IsEqualTo("Name");
    }

    /// <summary>Marks unknown language references unusable without hiding adjacent valid names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainsUnusableLanguageRecordsWithoutDecodingTheirText()
    {
        var bytes = Font(
            "000100020024" +
            "000300018000000100080000" +
            "000300018001000100020008" +
            "0001000A000A" +
            "004E006F006D0073D80000660072002D00430041");
        var names = OpenTypeFontNames.Parse(bytes, 0x09);
        await Assert.That(names.Records[0].Text).IsEqualTo("Noms");
        await Assert.That(names.Records[1].HasValidLanguageReference).IsFalse();
        await Assert.That(names.Records[1].LanguageId).IsEqualTo((ushort)0x8001);
        await Assert.That(names.Records[1].Text).IsNull();
        await Assert.That(names.Records[1].LanguageTag).IsNull();
        var noTags = Parse("0001000100140003000180000001000000000000");
        await Assert.That(noTags.Records[0].HasValidLanguageReference).IsFalse();
    }

    /// <summary>Preserves valid Unicode payload characters without trimming BOMs or NULs.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task PreservesBomAndEmbeddedNullCharacters()
    {
        var names = Parse("000000010012000300010409000100080000FEFF004100000042");
        await Assert.That(names.Records[0].Text).IsEqualTo("\uFEFFA\0B");
    }

    /// <summary>Counts supplementary Unicode characters as two UTF-16 code units.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChargesSurrogatePairsAsTwoCodeUnits()
    {
        var bytes = Font("000000010012000000040000001300040000D83DDE00");
        await Assert.That(OpenTypeFontNames.Parse(bytes, 0x02).Records[0].Text).IsEqualTo("😀");
        await Assert.That(() => OpenTypeFontNames.Parse(bytes, 1)).Throws<InvalidDataException>();
    }

    /// <summary>Checks shared byte storage and conservative charging for repeated decoded values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChargesEveryRepeatedRecordAgainstDecodeBudget()
    {
        const string duplicated =
            "00000002001E" +
            "000300010409000100080000" +
            "000300010409000100080000" +
            "004E0061006D0065";
        var bytes = Font(duplicated);
        var names = OpenTypeFontNames.Parse(bytes, 0x08);
        await Assert.That(names.Records[0]).IsEqualTo(names.Records[1]);
        await Assert.That(() => OpenTypeFontNames.Parse(bytes, 0x07)).Throws<InvalidDataException>();
    }

    /// <summary>Checks that language tags consume the same total decoded-text budget.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChargesLanguageTagsAgainstDecodeBudget()
    {
        var bytes = Font(Tagged);
        await Assert.That(OpenTypeFontNames.Parse(bytes, 0x09).Records[0].Text).IsEqualTo("Noms");
        await Assert.That(() => OpenTypeFontNames.Parse(bytes, 0x08)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeFontNames.Parse(bytes, 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Distinguishes an absent table, a present empty table and empty supported text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DistinguishesMissingEmptyAndZeroLengthNames()
    {
        var absent = OpenTypeFontNames.Parse(OpenTypeFontMetricsTests.CreateFont(OpenTypeFontMetricsTests.CreateTables("bmp")), FixtureBudget);
        var empty = Parse("000000000006");
        var zeroLength = Parse("000000010012000300010409000100000000");
        await Assert.That(absent.Format).IsNull();
        await Assert.That(absent.Records.Count).IsEqualTo(0);
        await Assert.That(empty.Format).IsEqualTo((ushort?)0);
        await Assert.That(empty.Records.Count).IsEqualTo(0);
        await Assert.That(zeroLength.Records[0].Text).IsEqualTo(string.Empty);
    }

    /// <summary>Checks retained snapshots, collection immutability and source-backed access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExposesImmutableSourceBackedNames()
    {
        var tables = OpenTypeFontMetricsTests.CreateTables("bmp");
        tables[NameTag] = Convert.FromHexString(Tagged);
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        var data = new OpenTypeFontData(new("file:///snapshot.ttf"), bytes, OpenTypeFontMetrics.Parse(bytes));
        var names = data.ReadNames(FixtureBudget);
        Array.Clear(bytes);
        await Assert.That(names.Records[0].Text).IsEqualTo("Noms");
        await Assert.That(() => ((IList<OpenTypeFontNames.NameRecord>)names.Records).Clear()).Throws<NotSupportedException>();
        await Assert.That(() => ((IList<string>)names.LanguageTags).Clear()).Throws<NotSupportedException>();
    }

    /// <summary>Source-backed names decode Macintosh Roman within the same character budget.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsBoundedMacintoshRomanNames()
    {
        const int insufficientBudget = 3;
        var tables = OpenTypeFontMetricsTests.CreateTables("bmp");
        tables[NameTag] = Convert.FromHexString("0000000100120001000000000001000400004361668E");
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        var data = new OpenTypeFontData(new("file:///macintosh.ttf"), bytes, OpenTypeFontMetrics.Parse(bytes));
        await Assert.That(OpenTypeFontNames.Parse(bytes, FixtureBudget).Records[0].Text).IsNull();
        await Assert.That(data.ReadNames(FixtureBudget).Records[0].Text).IsEqualTo("Café");
        await Assert.That(() => data.ReadNames(insufficientBudget)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>Checks structural declarations, storage ranges, references and strict Unicode decoding.</summary>
    /// <param name="table">The malformed naming table.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("")]
    [Arguments("0000")]
    [Arguments("000000000005")]
    [Arguments("000000000007")]
    [Arguments("0000FFFF0006")]
    [Arguments("000000010011000300010409000100000000")]
    [Arguments("00000001001200030001040900010004FFFF00410042")]
    [Arguments("000000010012000100000000000100040000414243")]
    [Arguments("000100000008")]
    [Arguments("000100000008FFFF")]
    [Arguments("000000010012000300010409000100030000004100")]
    [Arguments("000000010012000300010409000100020000D800")]
    [Arguments("000000010012000300010409000100020000DC00")]
    [Arguments("000100010018000300018000000100000000000100020000D800")]
    public async Task RejectsMalformedStorageReferencesOrUnicode(string table)
    {
        var bytes = Font(table);
        await Assert.That(() => OpenTypeFontNames.Parse(bytes, FixtureBudget)).Throws<InvalidDataException>();
    }

    /// <summary>Checks that unrecognized format layouts fail explicitly.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RejectsUnknownNameFormat()
    {
        var bytes = Font("000200000006");
        await Assert.That(() => OpenTypeFontNames.Parse(bytes, FixtureBudget)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects every truncation of independently encoded referenced name storage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsEveryTruncatedNameTable()
    {
        var complete = Convert.FromHexString(Multilingual);
        for (var length = 0; length < complete.Length; length++)
        {
            var bytes = OpenTypeFontMetricsTests.CreateFont(new() { [NameTag] = complete[..length] });
            await Assert.That(() => OpenTypeFontNames.Parse(bytes, FixtureBudget)).Throws<InvalidDataException>();
        }
    }

    /// <summary>Parses only a name table, without unrelated outline or metrics dependencies.</summary>
    /// <param name="hex">The independently specified naming table.</param>
    /// <returns>The parsed naming snapshot.</returns>
    private static OpenTypeFontNames Parse(string hex) => OpenTypeFontNames.Parse(Font(hex), FixtureBudget);

    /// <summary>Wraps the independently specified naming bytes in an SFNT directory.</summary>
    /// <param name="hex">The naming table hexadecimal bytes.</param>
    /// <returns>The complete metadata-only SFNT container.</returns>
    private static byte[] Font(string hex) => OpenTypeFontMetricsTests.CreateFont(new() { [NameTag] = Convert.FromHexString(hex) });
}
