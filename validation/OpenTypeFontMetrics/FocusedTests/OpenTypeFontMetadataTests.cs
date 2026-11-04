// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;
using static System.Windows.Media.OpenTypeFontMetadata;

namespace RPF.Presentation.Tests;

/// <summary>Checks raw metadata without inventing platform-derived fallback values.</summary>
public sealed class OpenTypeFontMetadataTests
{
    /// <summary>The byte size of a word.</summary>
    private const int WordSize = 2;

    /// <summary>The fixed-point head revision offset.</summary>
    private const int RevisionOffset = 4;

    /// <summary>The macStyle field offset.</summary>
    private const int MacStyleOffset = 44;

    /// <summary>The fixed-size common post header length.</summary>
    private const int PostLength = 32;

    /// <summary>The expected raw weight classification.</summary>
    private const ushort ExpectedWeight = 700;

    /// <summary>The expected raw width classification.</summary>
    private const ushort ExpectedWidth = 7;

    /// <summary>The expected raw strikeout position.</summary>
    private const short ExpectedStrikeoutPosition = 300;

    /// <summary>The expected raw decoration thickness.</summary>
    private const short ExpectedThickness = 50;

    /// <summary>The expected raw underline top coordinate.</summary>
    private const short ExpectedUnderlinePosition = -120;

    /// <summary>The expected raw typographic ascent.</summary>
    private const short ExpectedAscent = 800;

    /// <summary>The expected raw typographic descent.</summary>
    private const short ExpectedDescent = -200;

    /// <summary>The expected raw typographic line gap.</summary>
    private const short ExpectedLineGap = 20;

    /// <summary>The expected raw Windows ascent.</summary>
    private const ushort ExpectedWindowsAscent = 900;

    /// <summary>The expected raw Windows descent.</summary>
    private const ushort ExpectedWindowsDescent = 250;

    /// <summary>The expected raw x-height.</summary>
    private const short ExpectedXHeight = 500;

    /// <summary>The expected raw capital height.</summary>
    private const short ExpectedCapHeight = 700;

    /// <summary>The expected raw optical lower bound in TWIPs.</summary>
    private const ushort ExpectedOpticalLower = 160;

    /// <summary>The expected raw optical upper bound in TWIPs.</summary>
    private const ushort ExpectedOpticalUpper = 384;

    /// <summary>Checks optional-table absence and signed fixed-point values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesRawHeadersAndAbsentTables()
    {
        var tables = CreateTables();
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        var data = new OpenTypeFontData(new("file:///snapshot.ttf"), bytes, OpenTypeFontMetrics.Parse(bytes));
        var metadata = data.ReadMetadata();
        Array.Clear(bytes);
        await Assert.That(metadata.Os2).IsNull();
        await Assert.That(metadata.Post).IsNull();
        await Assert.That(metadata.FontRevisionRaw).IsEqualTo(-0x00018000);
        await Assert.That(metadata.MacStyleFlags).IsEqualTo((ushort)0x0035);
        await Assert.That(metadata.Horizontal).IsEqualTo(new(ExpectedAscent, ExpectedDescent, ExpectedLineGap));
    }

    /// <summary>Reads metadata without requiring unrelated mapping and advance tables.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsHeadAndHheaWithoutGlyphMappingTables()
    {
        var tables = CreateTables();
        _ = tables.Remove(0x636D6170);
        _ = tables.Remove(0x6D617870);
        _ = tables.Remove(0x686D7478);
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        var metadata = OpenTypeFontMetadata.Parse(bytes);
        await Assert.That(metadata.Horizontal).IsEqualTo(new(ExpectedAscent, ExpectedDescent, ExpectedLineGap));
        await Assert.That(metadata.Os2).IsNull();
        await Assert.That(metadata.Post).IsNull();
        await Assert.That(() => OpenTypeFontMetrics.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Checks every supported OS/2 version and the legacy shortened layout.</summary>
    /// <param name="version">The table version.</param>
    /// <param name="length">The declared table size.</param>
    /// <param name="hasTypographic">Whether the line fields exist.</param>
    /// <param name="hasHeights">Whether letter heights exist.</param>
    /// <param name="hasOptical">Whether optical bounds exist.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 68, false, false, false)]
    [Arguments(0, 78, true, false, false)]
    [Arguments(0, 100, true, false, false)]
    [Arguments(1, 86, true, false, false)]
    [Arguments(1, 100, true, false, false)]
    [Arguments(2, 96, true, true, false)]
    [Arguments(3, 96, true, true, false)]
    [Arguments(4, 96, true, true, false)]
    [Arguments(5, 100, true, true, true)]
    public async Task ReadsOnlyFieldsDefinedByOs2Version(int version, int length, bool hasTypographic, bool hasHeights, bool hasOptical)
    {
        var tables = CreateTables();
        tables[0x4F532F32] = Os2Bytes((ushort)version, length);
        var metadata = OpenTypeFontMetadata.Parse(OpenTypeFontMetricsTests.CreateFont(tables));
        await Assert.That(metadata.Os2).IsNotNull();
        var os2 = metadata.Os2!;
        await Assert.That(os2.Version).IsEqualTo((ushort)version);
        await Assert.That(os2.WeightClass).IsEqualTo(ExpectedWeight);
        await Assert.That(os2.WidthClass).IsEqualTo(ExpectedWidth);
        await Assert.That(os2.EmbeddingFlags).IsEqualTo((ushort)0x030C);
        await Assert.That(os2.SelectionFlags).IsEqualTo((ushort)0x00A1);
        await Assert.That(os2.Strikeout).IsEqualTo(new(ExpectedStrikeoutPosition, ExpectedThickness));
        await Assert.That(os2.Typographic.HasValue).IsEqualTo(hasTypographic);
        await Assert.That(os2.LetterHeights.HasValue).IsEqualTo(hasHeights);
        await Assert.That(os2.OpticalSizes.HasValue).IsEqualTo(hasOptical);
        if (hasTypographic)
        {
            await Assert.That(os2.Typographic!.Value).IsEqualTo(new(ExpectedAscent, ExpectedDescent, ExpectedLineGap, ExpectedWindowsAscent, ExpectedWindowsDescent));
        }

        if (hasHeights)
        {
            await Assert.That(os2.LetterHeights!.Value).IsEqualTo(new(ExpectedXHeight, ExpectedCapHeight));
        }

        if (!hasOptical)
        {
            return;
        }

        await Assert.That(os2.OpticalSizes!.Value).IsEqualTo(new(ExpectedOpticalLower, ExpectedOpticalUpper));
    }

    /// <summary>Checks signed post fields and uninterpreted fixed-pitch indicators.</summary>
    /// <param name="version">The supported post version.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x00010000U)]
    [Arguments(0x00020000U)]
    [Arguments(0x00025000U)]
    [Arguments(0x00030000U)]
    public async Task ReadsSupportedCommonPostHeaders(uint version)
    {
        var tables = CreateTables();
        tables[0x706F7374] = PostBytes(version);
        var metadata = OpenTypeFontMetadata.Parse(OpenTypeFontMetricsTests.CreateFont(tables));
        await Assert.That(metadata.Post).IsNotNull();
        var post = metadata.Post!;
        await Assert.That(post.Version).IsEqualTo(version);
        await Assert.That(post.ItalicAngleRaw).IsEqualTo(-0x000C8000);
        await Assert.That(post.FixedPitchRaw).IsEqualTo(0x00010000U);
        await Assert.That(post.Underline).IsEqualTo(new(ExpectedUnderlinePosition, ExpectedThickness));
    }

    /// <summary>Checks OS/2 version-specific minima and partial legacy-tail rejection.</summary>
    /// <param name="version">The declared layout.</param>
    /// <param name="length">The malformed size.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, 0)]
    [Arguments(0, 1)]
    [Arguments(0, 67)]
    [Arguments(0, 69)]
    [Arguments(0, 77)]
    [Arguments(1, 78)]
    [Arguments(1, 85)]
    [Arguments(2, 86)]
    [Arguments(2, 95)]
    [Arguments(3, 95)]
    [Arguments(4, 95)]
    [Arguments(5, 96)]
    [Arguments(5, 99)]
    public async Task RejectsTruncatedOs2Layouts(int version, int length)
    {
        var tables = CreateTables();
        tables[0x4F532F32] = Os2Bytes((ushort)version, length);
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        await Assert.That(() => OpenTypeFontMetadata.Parse(bytes)).Throws<InvalidDataException>();

        // Optional metadata inspection does not alter the existing metric-only reader's contract.
        await Assert.That(OpenTypeFontMetrics.Parse(bytes).MapCharacter('A')).IsEqualTo((ushort)1);
    }

    /// <summary>Checks every incomplete common post header.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsEveryTruncatedPostHeader()
    {
        var complete = PostBytes(0x00030000);
        for (var length = 0; length < PostLength; length++)
        {
            var tables = CreateTables();
            tables[0x706F7374] = complete[..length];
            var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
            await Assert.That(() => OpenTypeFontMetadata.Parse(bytes)).Throws<InvalidDataException>();
        }
    }

    /// <summary>Checks unknown table versions without inventing layout interpretations.</summary>
    /// <param name="tag">The optional table tag.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0x4F532F32U)]
    [Arguments(0x706F7374U)]
    public async Task RejectsUnsupportedTableVersions(uint tag)
    {
        var tables = CreateTables();
        tables[tag] = tag == 0x4F532F32 ? Os2Bytes(ushort.MaxValue, PostLength) : PostBytes(0x00040000);
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        await Assert.That(() => OpenTypeFontMetadata.Parse(bytes)).Throws<NotSupportedException>();
    }

    /// <summary>Checks required header identity and field sizes.</summary>
    /// <param name="tag">The header to corrupt.</param>
    /// <param name="offset">The corruption offset.</param>
    /// <param name="replacement">The invalid field bytes.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0x68656164U, 0, "00020000")]
    [Arguments(0x68656164U, 12, "00000000")]
    [Arguments(0x68656164U, 18, "0000")]
    [Arguments(0x68686561U, 0, "00020000")]
    [Arguments(0x68686561U, 32, "0001")]
    public async Task RejectsMalformedRequiredHeaders(uint tag, int offset, string replacement)
    {
        var tables = CreateTables();
        Convert.FromHexString(replacement).CopyTo(tables[tag], offset);
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        await Assert.That(() => OpenTypeFontMetadata.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Builds headers with independent raw signed and fixed-point values.</summary>
    /// <returns>The synthetic table set.</returns>
    private static Dictionary<uint, byte[]> CreateTables()
    {
        var tables = OpenTypeFontMetricsTests.CreateTables("bmp");
        BinaryPrimitives.WriteInt32BigEndian(tables[0x68656164].AsSpan(RevisionOffset), -0x00018000);
        BinaryPrimitives.WriteUInt16BigEndian(tables[0x68656164].AsSpan(MacStyleOffset), 0x0035);
        Convert.FromHexString("0320FF380014").CopyTo(tables[0x68686561], RevisionOffset);
        return tables;
    }

    /// <summary>Constructs an independent version-5 table and truncates its declared layout.</summary>
    /// <param name="version">The declared layout version.</param>
    /// <param name="length">The declared table size.</param>
    /// <returns>The table bytes.</returns>
    private static byte[] Os2Bytes(ushort version, int length)
    {
        var template = Convert.FromHexString(
            "000501F402BC0007030C" +
            "00000000000000000000000000000000" +
            "0032012C0000" +
            "00000000000000000000" +
            "00000000000000000000000000000000" +
            "5445535400A10020FFFF" +
            "0320FF380014038400FA" +
            "0000000000000000" +
            "01F402BC00000020000300A00180");
        var bytes = new byte[length];
        template.AsSpan(0, Math.Min(template.Length, length)).CopyTo(bytes);
        if (length >= WordSize)
        {
            BinaryPrimitives.WriteUInt16BigEndian(bytes, version);
        }

        return bytes;
    }

    /// <summary>Constructs an independently specified common post header.</summary>
    /// <param name="version">The table format identifier.</param>
    /// <returns>The header bytes.</returns>
    private static byte[] PostBytes(uint version)
    {
        var bytes = Convert.FromHexString("00030000FFF38000FF8800320001000000000000000000000000000000000000");
        BinaryPrimitives.WriteUInt32BigEndian(bytes, version);
        return bytes;
    }
}
