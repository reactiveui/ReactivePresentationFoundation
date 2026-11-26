// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks malformed and unsupported collection faces and table directories.</summary>
public sealed class GlyphTypefaceCollectionValidationTests
{
    /// <summary>Rejects malformed collection header fields and selected face offsets.</summary>
    /// <param name="fieldOffset">The changed byte offset in the collection header.</param>
    /// <param name="value">The invalid field value.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(4, 0x00030000U)]
    [Arguments(8, 0U)]
    [Arguments(8, uint.MaxValue)]
    [Arguments(16, 12U)]
    [Arguments(16, 33U)]
    [Arguments(16, uint.MaxValue)]
    public async Task MalformedCollectionHeaderThrowsFileFormatException(int fieldOffset, uint value)
    {
        var bytes = ControlledTrueTypeFont.CreateCollection(version2: true, Guid.NewGuid().ToString("N"));
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(fieldOffset), value);
        var source = WriteSource(bytes);
        await Assert.That(() => new GlyphTypeface(source)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Rejects a version-two header without its digital-signature descriptor.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task MissingVersionTwoDescriptorThrowsFileFormatException()
    {
        const int offsetArrayEnd = 20;
        var bytes = ControlledTrueTypeFont.CreateCollection(version2: true, Guid.NewGuid().ToString("N"));
        var source = WriteSource(bytes.AsSpan(0, offsetArrayEnd));
        await Assert.That(() => new GlyphTypeface(source)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Rejects table payloads inside the selected directory or outside the collection.</summary>
    /// <param name="directoryRelativeOffset">The replacement offset relative to the selected directory.</param>
    /// <param name="length">The replacement table length.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0, 4U)]
    [Arguments(12, 4U)]
    [Arguments(-4, 8U)]
    [Arguments(0, uint.MaxValue)]
    public async Task InvalidSelectedTableThrowsFileFormatException(int directoryRelativeOffset, uint length)
    {
        const int secondFaceOffsetField = 16;
        const int firstTableOffsetField = 20;
        const int firstTableLengthField = 24;
        var bytes = ControlledTrueTypeFont.CreateCollection(version2: false, Guid.NewGuid().ToString("N"));
        var directory = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(secondFaceOffsetField));
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(directory + firstTableOffsetField), (uint)(directory + directoryRelativeOffset));
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(directory + firstTableLengthField), length);
        var source = WriteSource(bytes);
        await Assert.That(() => new GlyphTypeface(source)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Reports an unsigned out-of-range index for a standalone face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StandaloneFontRejectsSecondFaceIndex()
    {
        var source = WriteSource(ControlledTrueTypeFont.Create(), ".ttf");
        var error = await Assert.That(() => new GlyphTypeface(source)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("faceIndex");
        await Assert.That(error.ActualValue).IsEqualTo((object)1U);
    }

    /// <summary>Rejects an unknown signature or an OTTO face without CFF or CFF2 data as a damaged font.</summary>
    /// <param name="signature">The replacement SFNT signature.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0x4F54544FU)] // OTTO without CFF1 data.
    [Arguments(0x12345678U)] // Unknown SFNT signature.
    public async Task CollectionRejectsUnsupportedFaceDirectory(uint signature)
    {
        var bytes = ControlledTrueTypeFont.CreateCollection(version2: false, Guid.NewGuid().ToString("N"));
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(GetSecondFaceDirectoryOffset(bytes)), signature);
        var source = WriteSource(bytes);
        await Assert.That(() => new GlyphTypeface(source)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Opens a collection face with a CFF2 outline table, whose data is read at first use.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task CollectionFaceWithCff2TableIsReadAtFirstUse()
    {
        const uint cffTag = 0x43464620;
        const uint cff2Tag = 0x43464632;
        const int tableCountOffset = 4;
        const int directoryStart = 12;
        const int recordLength = 16;
        var bytes = ControlledTrueTypeFont.CreateCffCollection(version2: true, Guid.NewGuid().ToString("N"));
        var directory = GetSecondFaceDirectoryOffset(bytes);
        var count = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(directory + tableCountOffset));
        var cffRecord = -1;
        for (var index = 0; index < count; index++)
        {
            var record = directory + directoryStart + (index * recordLength);
            if (BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(record)) == cffTag)
            {
                cffRecord = record;
                break;
            }
        }

        await Assert.That(cffRecord).IsGreaterThanOrEqualTo(0);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(cffRecord), cff2Tag);

        var face = new GlyphTypeface(WriteSource(bytes));
        await Assert.That(() => face.AdvanceWidths[1]).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>Leaves SFNT metadata usable when the CFF data of a selected face is malformed.</summary>
    /// <param name="hex">The malformed CFF DICT operator and operands.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("8B8B8B0C1E")] // CID-keyed ROS without FDArray.
    public async Task CollectionRejectsMalformedProfileAtFirstCffUse(string hex)
    {
        const ushort glyphIndex = 2;
        const double em = ControlledTrueTypeFont.UnitsPerEm;
        var bytes = ControlledTrueTypeFont.CreateCffCollection(
            version2: false,
            Guid.NewGuid().ToString("N"),
            secondFaceTopDictionary: Convert.FromHexString(hex));
        var face = new GlyphTypeface(WriteSource(bytes));

        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(glyphIndex);
        await Assert.That(() => face.AdvanceWidths[glyphIndex]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => face.GetGlyphOutline(glyphIndex, em, em)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>Accepts a version-two signature descriptor that points to a bounded payload.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task CollectionSelectsFaceWithSignatureDescriptor()
    {
        const ushort secondFaceLetterAGlyph = 2;
        var source = WriteSource(CreateCollectionWithSignatureDescriptor());
        var face = new GlyphTypeface(source);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(secondFaceLetterAGlyph);
    }

    /// <summary>Accepts a signature descriptor whose payload does not start on a four-byte boundary.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task SignatureDescriptorMayStartOffAFourByteBoundary()
    {
        const int signatureOffsetOffset = 28;
        const uint unalignedOffset = 33;
        const ushort secondFaceLetterAGlyph = 2;
        var bytes = CreateCollectionWithSignatureDescriptor();
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(signatureOffsetOffset), unalignedOffset);
        var face = new GlyphTypeface(WriteSource(bytes));
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(secondFaceLetterAGlyph);
    }

    /// <summary>Rejects inconsistent or out-of-bounds version-two signature descriptors.</summary>
    /// <param name="fieldOffset">The changed byte offset in the collection header.</param>
    /// <param name="value">The invalid field value.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(20, 0U)]
    [Arguments(20, 0x4F54544FU)]
    [Arguments(24, 0U)]
    [Arguments(24, uint.MaxValue)]
    [Arguments(28, 16U)]
    [Arguments(28, uint.MaxValue)]
    public async Task InvalidSignatureDescriptorThrowsFileFormatException(int fieldOffset, uint value)
    {
        var bytes = CreateCollectionWithSignatureDescriptor();
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(fieldOffset), value);
        var source = WriteSource(bytes);
        await Assert.That(() => new GlyphTypeface(source)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Locates the second face's directory in a controlled collection.</summary>
    /// <param name="bytes">The complete collection bytes.</param>
    /// <returns>The absolute offset of the directory.</returns>
    private static int GetSecondFaceDirectoryOffset(byte[] bytes)
    {
        const int secondFaceOffsetField = 16;
        return checked((int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(secondFaceOffsetField)));
    }

    /// <summary>Appends a bounded version-one digital-signature table header.</summary>
    /// <returns>The collection bytes including the descriptor and payload.</returns>
    private static byte[] CreateCollectionWithSignatureDescriptor()
    {
        const int signatureTagOffset = 20;
        const int signatureLengthOffset = 24;
        const int signatureOffsetOffset = 28;
        const uint signatureTag = 0x44534947;
        const uint signatureVersion = 1;
        const int signatureTableLength = 8;
        var bytes = ControlledTrueTypeFont.CreateCollection(version2: true, Guid.NewGuid().ToString("N"));
        var signatureOffset = bytes.Length;
        Array.Resize(ref bytes, signatureOffset + signatureTableLength);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(signatureTagOffset), signatureTag);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(signatureLengthOffset), signatureTableLength);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(signatureOffsetOffset), (uint)signatureOffset);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(signatureOffset), signatureVersion);
        return bytes;
    }

    /// <summary>Writes bytes to an isolated font URI targeting face one.</summary>
    /// <param name="bytes">The font bytes.</param>
    /// <param name="extension">The file extension.</param>
    /// <returns>The selected face URI.</returns>
    private static Uri WriteSource(ReadOnlySpan<byte> bytes, string extension = ".ttc")
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-glyph-collection-invalid-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"fixture{extension}");
        File.WriteAllBytes(path, bytes);
        FixtureFileLifetime.CreatedPaths.Add(path);
        return new($"{new Uri(path).AbsoluteUri}#1");
    }
}
