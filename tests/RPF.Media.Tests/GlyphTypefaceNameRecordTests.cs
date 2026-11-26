// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks which platform records of the name table contribute to the localized name dictionaries, and how unusual tables are read.</summary>
public sealed class GlyphTypefaceNameRecordTests
{
    /// <summary>The name identifier of the copyright notice.</summary>
    private const int CopyrightNameId = 0;

    /// <summary>The Unicode platform identifier.</summary>
    private const int UnicodePlatform = 0;

    /// <summary>The Unicode platform encoding of the Basic Multilingual Plane.</summary>
    private const int UnicodeBmpEncoding = 3;

    /// <summary>The Macintosh platform identifier.</summary>
    private const int MacintoshPlatform = 1;

    /// <summary>The offset of the version field of a post table.</summary>
    private const int PostVersionOffset = 0;

    /// <summary>The OS/2 table length with the fields of version five.</summary>
    private const int Os2VersionFiveLength = 0x64;

    /// <summary>An OS/2 version that a later specification could define.</summary>
    private const int FutureOs2Version = 6;

    /// <summary>The weight value of bold text.</summary>
    private const int BoldWeight = 700;

    /// <summary>The post table tag.</summary>
    private const uint PostTag = 0x706F7374;

    /// <summary>The post table version four, which this reader does not interpret further.</summary>
    private const uint PostVersionFour = 0x00040000;

    /// <summary>The name table tag.</summary>
    private const uint NameTag = 0x6E616D65;

    /// <summary>A record of the Unicode platform serves as English (United States) when the font has no other record for that locale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnicodePlatformRecordIsEnglishWhenNothingElseIs()
    {
        const string notice = "Notice";
        var face = Open(ControlledTrueTypeFont.CreateFamilyNames([new(CopyrightNameId, notice, Language: 0, Platform: UnicodePlatform, Encoding: UnicodeBmpEncoding)]));

        var copyrights = face.Copyrights;
        await Assert.That(copyrights.Count).IsEqualTo(1);
        await Assert.That(copyrights[CultureInfo.GetCultureInfo("en-US")]).IsEqualTo(notice);
    }

    /// <summary>A Unicode platform record does not replace a Windows record of the same locale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsRecordWinsOverUnicodePlatformRecord()
    {
        const string windowsNotice = "Windows";
        const string unicodeNotice = "Unicode";
        var face = Open(ControlledTrueTypeFont.CreateFamilyNames(
            new(CopyrightNameId, unicodeNotice, Language: 0, Platform: UnicodePlatform, Encoding: UnicodeBmpEncoding),
            new(CopyrightNameId, windowsNotice)));

        await Assert.That(face.Copyrights.Count).IsEqualTo(1);
        await Assert.That(GlyphTypefaceHostLocale.GetFirstText(face.Copyrights)).IsEqualTo(windowsNotice);
    }

    /// <summary>A Macintosh English record wins over a Unicode platform record when the font has no Windows English record.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MacintoshRecordWinsOverUnicodePlatformRecord()
    {
        const string macintoshNotice = "Macintosh";
        const string unicodeNotice = "Unicode";
        var face = Open(ControlledTrueTypeFont.CreateFamilyNames(
            new(CopyrightNameId, unicodeNotice, Language: 0, Platform: UnicodePlatform, Encoding: UnicodeBmpEncoding),
            new(CopyrightNameId, macintoshNotice, Language: 0, Platform: MacintoshPlatform, Encoding: 0)));

        await Assert.That(face.Copyrights.Count).IsEqualTo(1);
        await Assert.That(GlyphTypefaceHostLocale.GetFirstText(face.Copyrights)).IsEqualTo(macintoshNotice);
    }

    /// <summary>An OS/2 table of a version beyond the known ones is read with the fields of the latest known version.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FutureOs2VersionIsReadLikeVersionFive()
    {
        var face = Open(ControlledTrueTypeFont.CreateFaceTraits(weight: BoldWeight, length: Os2VersionFiveLength, version: FutureOs2Version));

        await Assert.That(face.Weight).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>A post table of a version beyond those with a fixed layout is read for its common header.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PostVersionFourIsReadForItsHeader()
    {
        var bytes = ControlledTrueTypeFont.CreateFaceTraits();
        var expected = Open(bytes).UnderlinePosition;
        var tables = SyntheticSfnt.ReadTables(bytes);
        var index = tables.FindIndex(static table => table.Tag == PostTag);
        BinaryPrimitives.WriteUInt32BigEndian(tables[index].Data.AsSpan(PostVersionOffset), PostVersionFour);
        var face = Open(SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables));

        await Assert.That(face.UnderlinePosition).IsEqualTo(expected);
    }

    /// <summary>The records of a name table of a format that does not exist are read like those of format zero, as for the version names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownNameTableFormatIsReadLikeFormatZero()
    {
        const int formatTwo = 2;
        var bytes = ControlledTrueTypeFont.CreateFamilyNames([new(CopyrightNameId, "Notice")]);
        var tables = SyntheticSfnt.ReadTables(bytes);
        var index = tables.FindIndex(static table => table.Tag == NameTag);
        BinaryPrimitives.WriteUInt16BigEndian(tables[index].Data.AsSpan(), formatTwo);
        var face = Open(SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables));

        await Assert.That(face.Copyrights.Count).IsEqualTo(1);
        await Assert.That(GlyphTypefaceHostLocale.GetFirstText(face.Copyrights)).IsEqualTo("Notice");
    }

    /// <summary>Opens a font.</summary>
    /// <param name="bytes">The font bytes.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface Open(byte[] bytes) => new(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
}
