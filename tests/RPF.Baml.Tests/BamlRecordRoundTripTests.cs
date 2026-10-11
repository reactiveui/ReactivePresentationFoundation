// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Resources;

namespace RPF.Baml.Tests;

/// <summary>Checks that the record reader and writer give back the bytes of every BAML stream that the tests have.</summary>
public sealed class BamlRecordRoundTripTests
{
    /// <summary>The name of the resources that hold the BAML that the Microsoft SDK compiled.</summary>
    private const string GenuineResources = "RPF.Baml.Tests.g.resources";

    /// <summary>The name of the constant that holds the BAML that the Microsoft SDK compiled in tests.</summary>
    private const string FixtureConstant = "Fixture";

    /// <summary>The smallest number of compiled fixtures that the tests hold.</summary>
    private const int MinimumFixtureCount = 15;

    /// <summary>The number of bytes of the header of a BAML stream.</summary>
    private const int HeaderLength = 28;

    /// <summary>The record type that has no meaning.</summary>
    private const byte UnknownRecordType = 200;

    /// <summary>The number of characters of a text that is long enough to need a two byte size.</summary>
    private const int LongTextLength = 300;

    /// <summary>The length of the text that replaces the content of the first value.</summary>
    private const int FirstGrowth = 500;

    /// <summary>The length of the text that replaces the content of the second value.</summary>
    private const int SecondGrowth = 400;

    /// <summary>The number of keys of the deferred dictionary, which is also the size of the smallest record.</summary>
    private const int KeyCount = 2;

    /// <summary>The index of the second text of the document.</summary>
    private const int TextRecordIndex = 2;

    /// <summary>The number of bytes that cut off the end of a stream.</summary>
    private const int CutLength = 6;

    /// <summary>The number of bytes that a two byte size field adds to the size of a record, beyond the one byte of the body that overflows.</summary>
    private const int GrownSizeField = 3;

    /// <summary>The body length of a record whose size field is a single byte.</summary>
    private const int LargestSingleByteBody = 126;

    /// <summary>The loose BAML files give back their bytes.</summary>
    /// <param name="name">The name of the file.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("fixture.baml")]
    [Arguments("text.baml")]
    public async Task LooseFixtureFilesRoundTrip(string name)
    {
        var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

        await Assert.That(RoundTrip(bytes)).IsEquivalentTo(bytes);
    }

    /// <summary>The BAML in the resources that the Microsoft SDK compiled gives back its bytes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GenuineResourceRoundTrips()
    {
        await using var stream = typeof(BamlRecordRoundTripTests).Assembly.GetManifestResourceStream(GenuineResources)!;
        using ResourceReader resources = new(stream);
        var count = 0;
        foreach (System.Collections.DictionaryEntry entry in resources)
        {
            if (entry.Value is Stream baml)
            {
                await using MemoryStream copy = new();
                await baml.CopyToAsync(copy);
                var bytes = copy.ToArray();
                await Assert.That(RoundTrip(bytes)).IsEquivalentTo(bytes);
                count++;
            }
        }

        await Assert.That(count).IsGreaterThan(0);
    }

    /// <summary>Every BAML stream that the Microsoft SDK compiled for a test gives back its bytes, including its deferred dictionary content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompiledFixturesOfTheTestsRoundTrip()
    {
        var fixtures = CompiledFixtures();

        foreach (var bytes in fixtures)
        {
            await Assert.That(RoundTrip(bytes)).IsEquivalentTo(bytes);
        }

        await Assert.That(fixtures.Count).IsGreaterThanOrEqualTo(MinimumFixtureCount);
    }

    /// <summary>The compiled fixtures with dictionary keys resolve the offsets of their keys and their deferred content to records.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredContentOffsetsResolveToRecords()
    {
        var anchored = 0;
        var keys = 0;
        foreach (var bytes in CompiledFixtures())
        {
            foreach (var record in BamlRecordParser.Parse(bytes).Records)
            {
                anchored += record.Anchor is null ? 0 : 1;
                keys += BamlRecordLayout.PositionIndex(record.Type) > 0 ? 1 : 0;
            }
        }

        await Assert.That(anchored).IsGreaterThan(0);
        await Assert.That(keys).IsGreaterThan(0);
    }

    /// <summary>A document with a record of every supported type gives back its bytes, and reading it gives the fields that were written.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EverySupportedRecordTypeRoundTrips()
    {
        var document = BamlTestDocuments.AllRecordTypes();
        await using MemoryStream stream = new();
        BamlRecordWriter.Write(document, stream);
        var bytes = stream.ToArray();

        var read = BamlRecordParser.Parse(bytes);

        await Assert.That(RoundTrip(bytes)).IsEquivalentTo(bytes);
        await Assert.That(read.Records.Count).IsEqualTo(document.Records.Count);
        for (var index = 0; index < read.Records.Count; index++)
        {
            await Assert.That(read.Records[index].Type).IsEqualTo(document.Records[index].Type);
            await Assert.That(read.Records[index].Numbers).IsEquivalentTo(document.Records[index].Numbers);
            await Assert.That(read.Records[index].Strings).IsEquivalentTo(document.Records[index].Strings);
            await Assert.That(read.Records[index].Ids).IsEquivalentTo(document.Records[index].Ids);
            await Assert.That(read.Records[index].Data).IsEquivalentTo(document.Records[index].Data);
        }
    }

    /// <summary>The document of the test covers every record type that the layout supports.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TheDocumentOfAllRecordTypesCoversTheLayout()
    {
        HashSet<BamlRecordType> written = [];
        foreach (var record in BamlTestDocuments.AllRecordTypes().Records)
        {
            _ = written.Add(record.Type);
        }

        List<BamlRecordType> missing = [];
        for (var type = BamlRecordType.Unknown + 1; type < BamlRecordType.LastRecordType; type++)
        {
            if (BamlRecordLayout.IsSupported(type) && !written.Contains(type))
            {
                missing.Add(type);
            }
        }

        await Assert.That(missing).IsEmpty();
    }

    /// <summary>The size field of a record counts itself, and grows to two bytes for a body of 127 bytes or more.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RecordSizeCountsTheSizeField()
    {
        await Assert.That(BamlRecordWriter.RecordSize(1)).IsEqualTo(KeyCount);
        await Assert.That(BamlRecordWriter.RecordSize(LargestSingleByteBody - 1)).IsEqualTo(LargestSingleByteBody);
        await Assert.That(BamlRecordWriter.RecordSize(LargestSingleByteBody)).IsEqualTo(LargestSingleByteBody + 1);
        await Assert.That(BamlRecordWriter.RecordSize(LargestSingleByteBody + 1)).IsEqualTo(LargestSingleByteBody + GrownSizeField);
    }

    /// <summary>A long string is written with a two byte length, and read back.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LongStringsRoundTrip()
    {
        var bytes = new BamlTestDocument().Start().Text(new('x', LongTextLength)).Text("é€😀").End().ToBytes();

        await Assert.That(RoundTrip(bytes)).IsEquivalentTo(bytes);
        await Assert.That(BamlRecordParser.Parse(bytes).Records[TextRecordIndex].Value).IsEqualTo("é€😀");
    }

    /// <summary>Changing the size of a record moves the records that the stored offsets point at, and the offsets follow.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OffsetsFollowTheRecordsTheyPointAt()
    {
        await using MemoryStream first = new();
        BamlRecordWriter.Write(BamlTestDocuments.DeferredDictionary(), first);
        var parsed = BamlRecordParser.Parse(first.ToArray());
        parsed.Records[Find(parsed, BamlRecordType.Property)].Strings[0] = new('y', FirstGrowth);
        parsed.Records[Find(parsed, BamlRecordType.Text)].Strings[0] = new('z', SecondGrowth);

        await using MemoryStream second = new();
        BamlRecordWriter.Write(parsed, second);
        var bytes = second.ToArray();
        var reparsed = BamlRecordParser.Parse(bytes);

        List<BamlRecord> keys = [];
        foreach (var record in reparsed.Records)
        {
            if (record.Type == BamlRecordType.DefAttributeKeyString)
            {
                keys.Add(record);
            }
        }

        await Assert.That(keys.Count).IsEqualTo(KeyCount);
        await Assert.That(keys[0].Anchor).IsNotNull();
        await Assert.That(keys[1].Anchor).IsNotNull();
        await Assert.That(keys[1].Numbers[1]).IsGreaterThan(FirstGrowth);
        var start = reparsed.Records[Find(reparsed, BamlRecordType.DeferableContentStart)];
        await Assert.That(start.Anchor).IsNotNull();
        await Assert.That(start.Anchor!.Type).IsEqualTo(BamlRecordType.ElementEnd);
        await Assert.That(RoundTrip(bytes)).IsEquivalentTo(bytes);
    }

    /// <summary>A stream without the signature is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsAMissingSignature()
    {
        var bytes = new BamlTestDocument().Start().End().ToBytes();
        bytes[sizeof(int)] = (byte)'X';

        await Assert.That(() => BamlRecordParser.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>A stream with an unsupported version is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsAnUnsupportedVersion()
    {
        var bytes = new BamlTestDocument().Start().End().ToBytes();
        bytes[HeaderLength - 1] = 1;

        await Assert.That(() => BamlRecordParser.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>A record type that has no meaning is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsAnUnknownRecordType()
    {
        var bytes = new BamlTestDocument().Start().End().ToBytes();
        bytes[HeaderLength] = UnknownRecordType;

        await Assert.That(() => BamlRecordParser.Parse(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>A stream that ends inside a record is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsATruncatedRecord()
    {
        var bytes = new BamlTestDocument().Start().Text("truncated").End().ToBytes();
        var truncated = bytes.AsSpan(0, bytes.Length - CutLength).ToArray();

        await Assert.That(() => BamlRecordParser.Parse(truncated)).Throws<InvalidDataException>();
    }

    /// <summary>Gets the BAML that the Microsoft SDK compiled for the tests.</summary>
    /// <returns>The streams.</returns>
    private static List<byte[]> CompiledFixtures()
    {
        List<byte[]> fixtures = [];
        foreach (var type in typeof(BamlRecordRoundTripTests).Assembly.GetTypes())
        {
            var field = type.GetField(FixtureConstant, BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly);
            if (field is { IsLiteral: true } && field.GetRawConstantValue() is string base64)
            {
                fixtures.Add(Convert.FromBase64String(base64));
            }
        }

        return fixtures;
    }

    /// <summary>Finds the first record of a type.</summary>
    /// <param name="document">The document.</param>
    /// <param name="type">The record type.</param>
    /// <returns>The index of the record.</returns>
    private static int Find(BamlDocument document, BamlRecordType type)
    {
        for (var index = 0; index < document.Records.Count; index++)
        {
            if (document.Records[index].Type == type)
            {
                return index;
            }
        }

        throw new InvalidOperationException($"The document has no {type} record.");
    }

    /// <summary>Reads and writes a stream.</summary>
    /// <param name="bytes">The bytes of the stream.</param>
    /// <returns>The bytes that the writer produced.</returns>
    private static byte[] RoundTrip(byte[] bytes)
    {
        using MemoryStream output = new();
        BamlRecordWriter.Write(BamlRecordParser.Parse(bytes), output);
        return output.ToArray();
    }
}
