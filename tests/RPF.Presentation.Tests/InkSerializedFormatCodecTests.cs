// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using I = RPF.Presentation.Tests.InkSerializedFormatInternals;

namespace RPF.Presentation.Tests;

/// <summary>Checks the codecs of the Ink Serialized Format on their own, with values that follow from the rules of the format.</summary>
public sealed class InkSerializedFormatCodecTests
{
    /// <summary>The name of the seven bit codec.</summary>
    private const string MultiByteCodec = "MultiByteCodec";

    /// <summary>The name of the second difference transform.</summary>
    private const string DeltaDelta = "DeltaDelta";

    /// <summary>The name of the bit writer.</summary>
    private const string BitStreamWriter = "BitStreamWriter";

    /// <summary>The name of the bit reader.</summary>
    private const string BitStreamReader = "BitStreamReader";

    /// <summary>The name of the Huffman codec.</summary>
    private const string HuffCodec = "HuffCodec";

    /// <summary>The name of the module that picks the compression.</summary>
    private const string AlgoModule = "AlgoModule";

    /// <summary>The name of the helper for variable length numbers.</summary>
    private const string SerializationHelper = "SerializationHelper";

    /// <summary>The name of the table of GUIDs.</summary>
    private const string GuidList = "GuidList";

    /// <summary>The name of the method that writes a signed number.</summary>
    private const string SignEncode = "SignEncode";

    /// <summary>The name of the method that reads a number.</summary>
    private const string Decode = "Decode";

    /// <summary>The name of the method that reads a signed number.</summary>
    private const string SignDecode = "SignDecode";

    /// <summary>The name of the method that transforms a number.</summary>
    private const string Transform = "Transform";

    /// <summary>The name of the method that undoes the transform of a number.</summary>
    private const string InverseTransform = "InverseTransform";

    /// <summary>The name of the method that writes bits.</summary>
    private const string Write = "Write";

    /// <summary>The name of the method that reads a byte of bits.</summary>
    private const string ReadByte = "ReadByte";

    /// <summary>The name of the method that finds the GUID of a tag.</summary>
    private const string FindGuid = "FindGuid";

    /// <summary>The name of the method that gets a default codec.</summary>
    private const string GetDefault = "GetDefault";

    /// <summary>A value that needs two bytes in the seven bit encoding.</summary>
    private const uint TwoByteNumber = 300;

    /// <summary>A small positive value.</summary>
    private const int Five = 5;

    /// <summary>Two, which is the number of bytes of 300 in the seven bit encoding.</summary>
    private const uint Two = 2;

    /// <summary>Three, which is a number of bits and a number of bytes.</summary>
    private const int Three = 3;

    /// <summary>Seven, which is a number of bits.</summary>
    private const int Seven = 7;

    /// <summary>Twelve, which is a number of bits.</summary>
    private const int Twelve = 12;

    /// <summary>Sixteen, which is a number of bits and the size of a GUID.</summary>
    private const int Sixteen = 16;

    /// <summary>A number of bits that no writer accepts.</summary>
    private const int TooManyBits = 33;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The algorithm byte for numbers that fit in eight bits.</summary>
    private const byte EightBitAlgorithm = 0x08;

    /// <summary>The algorithm byte for numbers that fit in nine bits.</summary>
    private const byte NineBitAlgorithm = 0x09;

    /// <summary>The algorithm byte that asks for the best default compression.</summary>
    private const byte DefaultCompression = 0xC0;

    /// <summary>The algorithm byte of data that is not compressed.</summary>
    private const byte NoCompression = 0x00;

    /// <summary>The algorithm byte flag of Lempel-Ziv compressed data.</summary>
    private const byte LempelZiv = 0x80;

    /// <summary>A value that fits in seven bits.</summary>
    private const int Hundred = 100;

    /// <summary>A value that fits in eight bits.</summary>
    private const int TwoHundred = 200;

    /// <summary>The number of bytes of the largest variable length block.</summary>
    private const uint FiveByteSize = 5;

    /// <summary>The seed of the generator of the values that the round trips use.</summary>
    private const uint Seed = 7;

    /// <summary>The number of values that the round trips use.</summary>
    private const int ManyValues = 1000;

    /// <summary>The range of the small values that the round trips use.</summary>
    private const int SmallRange = 50;

    /// <summary>The number of bytes of an integer.</summary>
    private const int IntegerBytes = 4;

    /// <summary>The factor of the generator of the values that the round trips use.</summary>
    private const uint GeneratorFactor = 1_664_525;

    /// <summary>The increment of the generator of the values that the round trips use.</summary>
    private const uint GeneratorIncrement = 1_013_904_223;

    /// <summary>The bytes of 300 in the seven bit encoding.</summary>
    private static readonly byte[] EncodedTwoByteNumber = [0xAC, 0x02];

    /// <summary>The bytes of the largest unsigned 32-bit number in the seven bit encoding.</summary>
    private static readonly byte[] EncodedLargestNumber = [0xFF, 0xFF, 0xFF, 0xFF, 0x0F];

    /// <summary>The numbers whose second differences are one.</summary>
    private static readonly int[] TriangularNumbers = [1, 3, 6, 10];

    /// <summary>Numbers that a Huffman table codes in a known number of bits.</summary>
    private static readonly int[] HuffmanSample = [0, 1, -1, 0];

    /// <summary>The compressed form of the Huffman sample with the first table: the codes 0, 100, 101 and 0.</summary>
    private static readonly byte[] CompressedHuffmanSample = [0x4A];

    /// <summary>Numbers that need eight bits and a sign.</summary>
    private static readonly int[] EightBitPair = [0, Hundred];

    /// <summary>Numbers that need nine bits and a sign.</summary>
    private static readonly int[] NineBitPair = [0, TwoHundred];

    /// <summary>The compressed form of the numbers that fit in eight bits.</summary>
    private static readonly byte[] CompressedEightBitPair = [EightBitAlgorithm, 0x00, 0x64];

    /// <summary>The compressed form of the numbers that fit in nine bits.</summary>
    private static readonly byte[] CompressedNineBitPair = [NineBitAlgorithm, 0x00, 0x32, 0x00];

    /// <summary>Four zeros, for which the Huffman coding is picked.</summary>
    private static readonly int[] FourZeros = [0, 0, 0, 0];

    /// <summary>The compressed form of four zeros: the algorithm byte of the third table and four bits that are all zero.</summary>
    private static readonly byte[] CompressedFourZeros = [0x82, 0x00];

    /// <summary>Property data that is compressed as bytes with the full width.</summary>
    private static readonly byte[] SingleFullByte = [0xFF];

    /// <summary>The literal bytes that the Lempel-Ziv sample holds.</summary>
    private static readonly byte[] LiteralBytes = [0x41, 0x42, 0x43];

    /// <summary>The Lempel-Ziv compressed form of the literal bytes: the algorithm flag, a flag byte that marks eight literals, and the literals.</summary>
    private static readonly byte[] CompressedLiteralBytes = [0x80, 0xFF, 0x41, 0x42, 0x43];

    /// <summary>The bytes of the smallest 32-bit integer in the signed variable length encoding.</summary>
    private static readonly byte[] EncodedMinimumInteger = [0x81, 0x80, 0x80, 0x80, 0x10];

    /// <summary>The numbers that stand at the edges of what the codecs handle.</summary>
    private static readonly int[] EdgeNumbers = [0, 1, -1, int.MaxValue, int.MinValue, int.MaxValue, int.MinValue, 0, 12_345, -12_345];

    /// <summary>An argument list that holds only a missing value.</summary>
    private static readonly object?[] NullArgument = [null];

    /// <summary>A byte that opens a seven bit number which never ends.</summary>
    private static readonly byte[] UnfinishedNumber = [0x80];

    /// <summary>A byte that is one position before the end of the buffer.</summary>
    private static readonly byte[] SingleByte = [1];

    /// <summary>A packet that is too short.</summary>
    private static readonly byte[] ShortPacket = [0x08];

    /// <summary>A packet that names an algorithm that does not exist.</summary>
    private static readonly byte[] UnknownAlgorithmPacket = [0x40, 0x00];

    /// <summary>Compressed property data that is too short.</summary>
    private static readonly byte[] ShortProperty = [0x00];

    /// <summary>Compressed property data that has the Lempel-Ziv flag and other bits.</summary>
    private static readonly byte[] MixedLempelZivProperty = [0x81, 0x00];

    /// <summary>The numbers that the Huffman tables are tried with, without and with the second difference transform.</summary>
    private static readonly bool[] TransformChoices = [false, true];

    /// <summary>The spreads of the numbers that the packet round trips use.</summary>
    private static readonly int[] Spreads = [SmallRange, Hundred * Hundred, int.MaxValue];

    /// <summary>The algorithm bytes that the round trips use.</summary>
    private static readonly byte[] Algorithms = [DefaultCompression, NoCompression];

    /// <summary>The seven bit encoding writes the low seven bits first, with the high bit set while more bytes follow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiByteCodecWritesSevenBitGroups()
    {
        await Assert.That(Hex(EncodeUnsigned(TwoByteNumber))).IsEqualTo(Hex(EncodedTwoByteNumber));
        await Assert.That(Hex(EncodeUnsigned(0))).IsEqualTo("00");
        await Assert.That(Hex(EncodeUnsigned(uint.MaxValue))).IsEqualTo(Hex(EncodedLargestNumber));
        var signed = new List<byte>();
        _ = I.Static(MultiByteCodec, SignEncode, Five, signed);
        _ = I.Static(MultiByteCodec, SignEncode, -Five, signed);
        await Assert.That(Hex(signed.ToArray())).IsEqualTo("0A0B");
    }

    /// <summary>The seven bit decoder reads what the encoder wrote, also from the middle of a buffer, and rejects data that stops early.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiByteCodecReadsWhatItWrites()
    {
        List<byte> buffer = [0xFF];
        _ = I.Static(MultiByteCodec, "Encode", TwoByteNumber, buffer);
        object?[] decode = [buffer.ToArray(), 1, null];
        var count = (uint)I.Static(MultiByteCodec, Decode, decode)!;
        await Assert.That((uint)decode[2]!).IsEqualTo(TwoByteNumber);
        await Assert.That(count).IsEqualTo(Two);
        var signedBytes = new List<byte>();
        _ = I.Static(MultiByteCodec, SignEncode, -Five, signedBytes);
        object?[] signDecode = [signedBytes.ToArray(), 0, null];
        _ = I.Static(MultiByteCodec, SignDecode, signDecode);
        await Assert.That((int)signDecode[2]!).IsEqualTo(-Five);
        await Assert.That(static () => I.Static(MultiByteCodec, Decode, UnfinishedNumber, 0, null)).Throws<ArgumentException>();
        await Assert.That(static () => I.Static(MultiByteCodec, SignDecode, SingleByte, 1, null)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>The second difference transform turns the triangular numbers into ones and undoes it, also when a difference needs more than 32 bits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeltaDeltaTransformsToSecondDifferencesAndBack()
    {
        var forward = I.Create(DeltaDelta);
        var transformed = new int[TriangularNumbers.Length];
        for (var index = 0; index < TriangularNumbers.Length; index++)
        {
            object?[] transform = [TriangularNumbers[index], 0, 0];
            _ = I.Call(forward, Transform, transform);
            transformed[index] = (int)transform[1]!;
            await Assert.That((int)transform[2]!).IsEqualTo(0);
        }

        await Assert.That(InkSerializedFormatTestData.Join(transformed)).IsEqualTo("1,1,1,1");
        var inverse = I.Create(DeltaDelta);
        var restored = new int[transformed.Length];
        for (var index = 0; index < transformed.Length; index++)
        {
            restored[index] = (int)I.Call(inverse, InverseTransform, transformed[index], 0)!;
        }

        await Assert.That(InkSerializedFormatTestData.Join(restored)).IsEqualTo(InkSerializedFormatTestData.Join(TriangularNumbers));
        var wide = I.Create(DeltaDelta);
        _ = I.Call(wide, Transform, int.MaxValue, 0, 0);
        object?[] second = [int.MinValue, 0, 0];
        _ = I.Call(wide, Transform, second);
        await Assert.That((int)second[1]!).IsEqualTo(int.MaxValue - 1);
        await Assert.That((int)second[2]!).IsEqualTo(Three);
        var back = I.Create(DeltaDelta);
        _ = I.Call(back, InverseTransform, int.MaxValue, 0);
        await Assert.That((int)I.Call(back, InverseTransform, second[1], second[2])!).IsEqualTo(int.MinValue);
    }

    /// <summary>The bit writer packs from the most significant bit down and the bit reader unpacks the same bits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitStreamPacksBitsMostSignificantFirst()
    {
        var bytes = new List<byte>();
        var writer = I.Create(BitStreamWriter, bytes);
        _ = I.Call(writer, Write, (byte)0b10110, Five);
        _ = I.Call(writer, Write, (byte)0b001, Three);
        _ = I.Call(writer, Write, (byte)1, 1);
        _ = I.Call(writer, Write, (byte)0x78, Seven);
        await Assert.That(Hex(bytes.ToArray())).IsEqualTo("B1F8");
        var reader = I.Create(BitStreamReader, bytes.ToArray());
        await Assert.That((int)(byte)I.Call(reader, ReadByte, Five)!).IsEqualTo(0b10110);
        await Assert.That((int)(byte)I.Call(reader, ReadByte, Three)!).IsEqualTo(1);
        await Assert.That((bool)I.Call(reader, "ReadBit")!).IsTrue();
        await Assert.That((int)(byte)I.Call(reader, ReadByte, Seven)!).IsEqualTo(0x78);
        await Assert.That((bool)I.Call(reader, "get_EndOfStream")!).IsTrue();
        await Assert.That(() => I.Call(reader, ReadByte, 1)).Throws<EndOfStreamException>();
    }

    /// <summary>The bit writer and reader handle widths above eight bits, in both byte orders, and reject widths outside their range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitStreamHandlesWideValuesAndRejectsBadWidths()
    {
        var bytes = new List<byte>();
        _ = I.Call(I.Create(BitStreamWriter, bytes), Write, 0xABCU, Twelve);
        await Assert.That(Hex(bytes.ToArray())).IsEqualTo("ABC0");
        var reverse = new List<byte>();
        _ = I.Call(I.Create(BitStreamWriter, reverse), "WriteReverse", 0x1234U, Sixteen);
        await Assert.That(Hex(reverse.ToArray())).IsEqualTo("3412");
        await Assert.That((uint)I.Call(I.Create(BitStreamReader, reverse.ToArray()), "ReadUInt32Reverse", Sixteen)!).IsEqualTo(0x1234U);
        await Assert.That((uint)I.Call(I.Create(BitStreamReader, bytes.ToArray()), "ReadUInt32", Twelve)!).IsEqualTo(0xABCU);
        await Assert.That(static () => I.Call(I.Create(BitStreamReader, SingleByte), ReadByte, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => I.Call(I.Create(BitStreamReader, SingleByte), ReadByte, ByteBits + 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => I.Call(I.Create(BitStreamWriter, new List<byte>()), Write, (byte)1, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => I.Call(I.Create(BitStreamWriter, new List<byte>()), Write, 1U, TooManyBits)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => I.Create(BitStreamReader, SingleByte, ByteBits + 1U)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>The first Huffman table codes zero as one bit, and one and minus one as a two bit prefix and a sign bit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HuffmanCodecCodesSmallNumbersInFewBits()
    {
        var codec = I.Static(HuffCodec, GetDefault, 0U)!;
        var compressed = new List<byte>();
        _ = I.Call(codec, "Compress", null, HuffmanSample, compressed);
        await Assert.That(Hex(compressed.ToArray())).IsEqualTo(Hex(CompressedHuffmanSample));
        var restored = new int[HuffmanSample.Length];
        compressed.Insert(0, 0);
        var used = (uint)I.Call(codec, "Uncompress", null, compressed.ToArray(), 1, restored)!;
        await Assert.That(InkSerializedFormatTestData.Join(restored)).IsEqualTo(InkSerializedFormatTestData.Join(HuffmanSample));
        await Assert.That(used).IsEqualTo(1U);
    }

    /// <summary>Every default Huffman table round trips values at the edges of the number range, with and without the second difference transform.</summary>
    /// <param name="table">The index of the default table.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    [Arguments(6)]
    [Arguments(7)]
    public async Task HuffmanCodecRoundTripsEveryTable(int table)
    {
        var codec = I.Static(HuffCodec, GetDefault, (uint)table)!;
        foreach (var useTransform in TransformChoices)
        {
            List<byte> compressed = [0];
            _ = I.Call(codec, "Compress", useTransform ? I.Create(DeltaDelta) : null, EdgeNumbers, compressed);
            var restored = new int[EdgeNumbers.Length];
            _ = I.Call(codec, "Uncompress", useTransform ? I.Create(DeltaDelta) : null, compressed.ToArray(), 1, restored);
            await Assert.That(InkSerializedFormatTestData.Join(restored)).IsEqualTo(InkSerializedFormatTestData.Join(EdgeNumbers));
        }
    }

    /// <summary>The Huffman code rejects a table that does not exist, and an algorithm byte that selects one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HuffmanCodecRejectsUnknownTables()
    {
        await Assert.That(static () => I.Static(HuffCodec, GetDefault, ByteBits + 0U)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => I.Static(HuffCodec, "FindCodec", (byte)0x88)).Throws<ArgumentException>();
    }

    /// <summary>Packet data that fits in eight or nine bits is packed with the sign bit, and read back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacketDataWithoutCompressionIsPackedToTheNeededBits()
    {
        await Assert.That(Hex(CompressPacket(EightBitPair, NoCompression))).IsEqualTo(Hex(CompressedEightBitPair));
        await Assert.That(Hex(CompressPacket(NineBitPair, NoCompression))).IsEqualTo(Hex(CompressedNineBitPair));
        var restored = new int[NineBitPair.Length];
        var used = DecompressPacket(CompressedNineBitPair, restored);
        await Assert.That(InkSerializedFormatTestData.Join(restored)).IsEqualTo(InkSerializedFormatTestData.Join(NineBitPair));
        await Assert.That(used).IsEqualTo((uint)CompressedNineBitPair.Length);
    }

    /// <summary>The default compression picks Huffman coding for numbers that are all zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultCompressionPicksHuffmanCodingForSmallNumbers()
    {
        await Assert.That((int)(byte)I.Static(AlgoModule, "GetBestDefHuff", FourZeros)!).IsEqualTo(0x82);
        await Assert.That((int)(byte)I.Static(AlgoModule, "GetBestDefHuff", EightBitPair)!).IsEqualTo(0);
        var compressed = CompressPacket(FourZeros, DefaultCompression);
        await Assert.That(Hex(compressed)).IsEqualTo(Hex(CompressedFourZeros));
        var restored = new int[FourZeros.Length];
        await Assert.That(DecompressPacket(compressed, restored)).IsEqualTo((uint)compressed.Length);
        await Assert.That(InkSerializedFormatTestData.Join(restored)).IsEqualTo(InkSerializedFormatTestData.Join(FourZeros));
    }

    /// <summary>Packet data of every size and spread round trips with the default compression and without compression.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacketDataRoundTripsWithEveryCompression()
    {
        var state = Seed;
        List<int[]> samples = [EdgeNumbers, [1], [-1, 1], [int.MinValue, int.MaxValue, 0]];
        foreach (var spread in Spreads)
        {
            var many = new int[ManyValues];
            for (var index = 0; index < many.Length; index++)
            {
                state = unchecked((state * GeneratorFactor) + GeneratorIncrement);
                many[index] = (int)(state % (uint)spread) - (spread >> 1);
            }

            samples.Add(many);
        }

        foreach (var sample in samples)
        {
            foreach (var algorithm in Algorithms)
            {
                var restored = new int[sample.Length];
                _ = DecompressPacket(CompressPacket(sample, algorithm), restored);
                await Assert.That(InkSerializedFormatTestData.Join(restored)).IsEqualTo(InkSerializedFormatTestData.Join(sample));
            }
        }
    }

    /// <summary>Packet data that is too short, has no room, or names an unknown algorithm is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacketDecompressionRejectsMalformedInput()
    {
        await Assert.That(static () => DecompressPacket(ShortPacket, new int[1])).Throws<ArgumentException>();
        await Assert.That(static () => DecompressPacket(CompressedEightBitPair, [])).Throws<ArgumentException>();
        await Assert.That(static () => DecompressPacket(UnknownAlgorithmPacket, new int[1])).Throws<ArgumentException>();
        await Assert.That(static () => I.Static("Compressor", "DecompressPacketData", null, 0U, null)).Throws<InvalidOperationException>();
    }

    /// <summary>Property data of every length round trips, and the single full byte is stored without packing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyDataRoundTripsWithEveryUnitSize()
    {
        await Assert.That((int)(byte)I.Static("GorillaCodec", "FindPropAlgoByte", Array.Empty<byte>())!).IsEqualTo(0);
        await Assert.That(Hex(CompressProperty(SingleFullByte, DefaultCompression))).IsEqualTo("00FF");
        var state = Seed;
        for (var length = 1; length <= ManyValues; length += length < Hundred ? 1 : Hundred - 1)
        {
            var data = new byte[length];
            for (var index = 0; index < data.Length; index++)
            {
                state = unchecked((state * GeneratorFactor) + GeneratorIncrement);
                data[index] = (byte)(state >> ByteBits);
            }

            foreach (var algorithm in Algorithms)
            {
                await Assert.That(Hex(DecompressProperty(CompressProperty(data, algorithm)))).IsEqualTo(Hex(data));
            }
        }
    }

    /// <summary>Property data that holds small integers or shorts is packed into fewer bytes than it takes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyDataOfSmallIntegersIsPacked()
    {
        var integers = new byte[ManyValues * IntegerBytes];
        for (var index = 0; index < ManyValues; index++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(integers.AsSpan(index * IntegerBytes), index % SmallRange);
        }

        var compressed = CompressProperty(integers, DefaultCompression);
        await Assert.That(compressed.Length).IsLessThan(integers.Length >> 1);
        await Assert.That(Hex(DecompressProperty(compressed))).IsEqualTo(Hex(integers));
    }

    /// <summary>Property data that is too short, or uses the Lempel-Ziv flag with other bits, or asks the encoder for Lempel-Ziv, is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyDataRejectsMalformedInput()
    {
        await Assert.That(static () => DecompressProperty(ShortProperty)).Throws<ArgumentException>();
        await Assert.That(static () => DecompressProperty(MixedLempelZivProperty)).Throws<ArgumentException>();
        await Assert.That(static () => CompressProperty(UnknownAlgorithmPacket, LempelZiv)).Throws<ArgumentException>();
        await Assert.That(static () => I.Static("Compressor", "DecompressPropertyData", NullArgument)).Throws<InvalidOperationException>();
    }

    /// <summary>The Lempel-Ziv decoder expands literal bytes, which is the part of the scheme that does not depend on the ring buffer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LempelZivDecoderExpandsLiteralBytes()
    {
        await Assert.That(Hex(DecompressProperty(CompressedLiteralBytes))).IsEqualTo(Hex(LiteralBytes));
    }

    /// <summary>The variable length numbers take the documented number of bytes, and the smallest integer has its own code.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VariableLengthNumbersTakeTheDocumentedSize()
    {
        await Assert.That(VarSize(0x7F)).IsEqualTo(1U);
        await Assert.That(VarSize(0x80)).IsEqualTo(Two);
        await Assert.That(VarSize(0x3FFF)).IsEqualTo(Two);
        await Assert.That(VarSize(0x4000)).IsEqualTo((uint)Three);
        await Assert.That(VarSize(0x1F_FFFF)).IsEqualTo((uint)Three);
        await Assert.That(VarSize(0x20_0000)).IsEqualTo(FiveByteSize - 1);
        await Assert.That(VarSize(0xFFF_FFFF)).IsEqualTo(FiveByteSize - 1);
        await Assert.That(VarSize(0x1000_0000)).IsEqualTo(FiveByteSize);
        await using var stream = new MemoryStream();
        _ = I.Static(SerializationHelper, SignEncode, stream, int.MinValue);
        await Assert.That(Hex(stream.ToArray())).IsEqualTo(Hex(EncodedMinimumInteger));
        stream.Position = 0;
        object?[] decode = [stream, null];
        var count = (uint)I.Static(SerializationHelper, SignDecode, decode)!;
        await Assert.That((int)decode[1]!).IsEqualTo(int.MinValue);
        await Assert.That(count).IsEqualTo(FiveByteSize);
    }

    /// <summary>The GUID table gives the reserved GUIDs their fixed tags, numbers the others from one hundred, and writes only the others.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GuidTableNumbersCustomGuidsFromOneHundred()
    {
        var custom = new Guid("12345678-1234-1234-1234-123456789ABC");
        var colorId = new Guid("5329cda5-fa5b-4ed2-bb32-834601724428");
        var positionXId = new Guid("598a6a8f-52c0-4ba0-93af-af357411a561");
        var list = I.Create(GuidList);
        await Assert.That((bool)I.Call(list, "Add", custom)!).IsTrue();
        await Assert.That((bool)I.Call(list, "Add", custom)!).IsFalse();
        await Assert.That((bool)I.Call(list, "Add", positionXId)!).IsFalse();
        const uint firstCustomTag = 100;
        const uint firstKnownTag = 50;
        const uint colorIndex = 18;
        await Assert.That((uint)I.Call(list, "FindTag", custom, true)!).IsEqualTo(firstCustomTag);
        await Assert.That((uint)I.Call(list, "FindTag", colorId, true)!).IsEqualTo(firstKnownTag + colorIndex);
        await Assert.That((Guid)I.Call(list, FindGuid, firstCustomTag)!).IsEqualTo(custom);
        await Assert.That((Guid)I.Call(list, FindGuid, firstCustomTag + 1)!).IsEqualTo(Guid.Empty);
        await Assert.That(() => I.Call(list, FindGuid, 1U)).Throws<ArgumentException>();
        await using var stream = new MemoryStream();
        var written = (uint)I.Call(list, "Save", stream)!;
        await Assert.That(written).IsEqualTo((uint)stream.Length);
        stream.Position = 0;
        object?[] tagDecode = [stream, null];
        _ = I.Static(SerializationHelper, Decode, tagDecode);
        object?[] sizeDecode = [stream, null];
        _ = I.Static(SerializationHelper, Decode, sizeDecode);
        await Assert.That((uint)tagDecode[1]!).IsEqualTo(1U);
        await Assert.That((uint)sizeDecode[1]!).IsEqualTo((uint)Sixteen);
        var loaded = I.Create(GuidList);
        await Assert.That((uint)I.Call(loaded, "Load", stream, (uint)Sixteen)!).IsEqualTo((uint)Sixteen);
        await Assert.That((Guid)I.Call(loaded, FindGuid, firstCustomTag)!).IsEqualTo(custom);
    }

    /// <summary>Gets bytes as hexadecimal text.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The text.</returns>
    private static string Hex(byte[] bytes) => InkSerializedFormatTestData.Hex(bytes);

    /// <summary>Encodes a number with the seven bit encoding.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The bytes.</returns>
    private static byte[] EncodeUnsigned(uint value)
    {
        var bytes = new List<byte>();
        _ = I.Static(MultiByteCodec, "Encode", value, bytes);
        return bytes.ToArray();
    }

    /// <summary>Gets the size of a variable length number.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The number of bytes.</returns>
    private static uint VarSize(uint value) => (uint)I.Static(SerializationHelper, "VarSize", value)!;

    /// <summary>Compresses packet data.</summary>
    /// <param name="input">The numbers.</param>
    /// <param name="algorithm">The algorithm byte.</param>
    /// <returns>The compressed bytes.</returns>
    private static byte[] CompressPacket(int[] input, byte algorithm) => (byte[])I.Static(AlgoModule, "CompressPacketData", input, algorithm)!;

    /// <summary>Expands packet data.</summary>
    /// <param name="input">The compressed bytes.</param>
    /// <param name="output">Receives the numbers.</param>
    /// <returns>The number of bytes that were used.</returns>
    private static uint DecompressPacket(byte[] input, int[] output) => (uint)I.Static(AlgoModule, "DecompressPacketData", input, output)!;

    /// <summary>Compresses property data.</summary>
    /// <param name="input">The bytes.</param>
    /// <param name="algorithm">The algorithm byte.</param>
    /// <returns>The compressed bytes.</returns>
    private static byte[] CompressProperty(byte[] input, byte algorithm) => (byte[])I.Static(AlgoModule, "CompressPropertyData", input, algorithm)!;

    /// <summary>Expands property data.</summary>
    /// <param name="input">The compressed bytes.</param>
    /// <returns>The bytes.</returns>
    private static byte[] DecompressProperty(byte[] input) => (byte[])I.Static(AlgoModule, "DecompressPropertyData", input)!;
}
