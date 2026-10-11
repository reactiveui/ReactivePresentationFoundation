// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO.Packaging;
using System.Runtime.InteropServices;
using System.Text;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the native structured-storage header tolerance without changing generic compound parsing.</summary>
public sealed class EncryptedPackageProbeReaderTests
{
    /// <summary>The marker stream name.</summary>
    private const string MarkerName = "EncryptedPackage";

    /// <summary>The native data-space metadata storage name.</summary>
    private const string DataSpaceStorageName = "\u0006DataSpaces";

    /// <summary>The probe ignores native-ignored header fields without modifying or closing the input.</summary>
    /// <param name="offset">The native-ignored header field offset.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(26)]
    [Arguments(28)]
    public async Task IgnoredHeaderFieldsLeaveInputUnchanged(int offset)
    {
        var bytes = CreateFixture();
        bytes[offset] = 0;
        var original = (byte[])bytes.Clone();
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).IsTrue();
        await Assert.That(bytes.AsSpan().SequenceEqual(original)).IsTrue();
        await Assert.That(stream.CanRead).IsTrue();
        await Assert.That(stream.Position).IsEqualTo(bytes.LongLength);
        await Assert.That(() => CompoundFileReader.Load(stream, out _)).ThrowsExactly<IOException>();
    }

    /// <summary>Sector shift corruption remains an error rather than being normalized.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidSectorShiftThrowsIOException()
    {
        var bytes = CreateFixture();
        bytes[CompoundFileLayoutOffsets.SectorShift] = 0;
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(() => EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).ThrowsExactly<IOException>();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>A referenced directory sector must be complete even when its live directory entries precede the missing byte.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IncompleteReferencedSectorThrowsIOException()
    {
        var bytes = CreateFixture();
        await using var stream = new MemoryStream(bytes[..^1], writable: false);
        await Assert.That(() => EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).ThrowsExactly<IOException>();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Directory allocation rejects a FAT chain that references sectors absent from the file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NonexistentDirectorySectorsThrowBeforeAllocation()
    {
        const int invalidDirectoryAllocation = unchecked((int)0x800300FA);
        const int firstDirectorySector = 1;
        const int lastFatEntry = (CompoundFileConstants.SectorSize512 / sizeof(int)) - 1;
        var bytes = CreateFixture();
        for (var sector = firstDirectorySector; sector < lastFatEntry; sector++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileConstants.HeaderSize + (sector * sizeof(int))), sector + 1);
        }

        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileConstants.HeaderSize + (lastFatEntry * sizeof(int))), CompoundFileConstants.EndOfChain);
        await using var stream = new MemoryStream(bytes, writable: false);
        var exception = await Assert.That(() => EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).ThrowsExactly<IOException>();
        await Assert.That(exception!.HResult).IsEqualTo(invalidDirectoryAllocation);
        await Assert.That(stream.Position).IsEqualTo((long)CompoundFileConstants.HeaderSize + CompoundFileConstants.SectorSize512);
    }

    /// <summary>Unreferenced trailing bytes do not require whole-file sector alignment.</summary>
    /// <param name="extraBytes">The trailing byte count.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(CompoundFileConstants.SectorSize512 - 1)]
    public async Task UnreferencedTrailingBytesAreAccepted(int extraBytes)
    {
        var bytes = CreateFixture();
        Array.Resize(ref bytes, bytes.Length + extraBytes);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).IsTrue();
    }

    /// <summary>A short initial header read returns false without retrying the caller's stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShortHeaderReadReturnsFalse()
    {
        await using var stream = new ShortReadStream(CreateFixture(), maximumSectorRead: 1, fullHeader: false);
        await Assert.That(EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).IsFalse();
        await Assert.That(stream.Position).IsEqualTo(1L);
    }

    /// <summary>A short sector read fails immediately after consuming only the returned bytes.</summary>
    /// <param name="maximumRead">The maximum bytes returned for a sector read.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(16)]
    [Arguments(256)]
    [Arguments(CompoundFileConstants.HeaderSize - 1)]
    public async Task ShortSectorReadThrowsWithoutRetry(int maximumRead)
    {
        await using var stream = new ShortReadStream(CreateFixture(), maximumRead, fullHeader: true);
        await Assert.That(() => EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).ThrowsExactly<IOException>();
        await Assert.That(stream.Position).IsEqualTo((long)CompoundFileConstants.HeaderSize + maximumRead);
    }

    /// <summary>Detection does not open the marker's payload allocation chain.</summary>
    /// <param name="size">The declared payload size.</param>
    /// <param name="start">The declared first payload sector.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1, CompoundFileConstants.EndOfChain)]
    [Arguments(0, int.MaxValue)]
    public async Task MarkerPayloadAllocationIsNotOpened(int size, int start)
    {
        const int markerOffset = 1152;
        var bytes = CreateFixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(markerOffset + CompoundFileLayoutOffsets.EntrySize), size);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(markerOffset + CompoundFileLayoutOffsets.EntryStartSector), start);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).IsTrue();
    }

    /// <summary>Detection does not traverse an unrelated storage's invalid child directory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnrelatedStorageChildrenAreNotTraversed()
    {
        const int markerOffset = 1152;
        const int storageOffset = markerOffset + CompoundFileConstants.DirectoryEntrySize;
        const int storageIdentifier = 2;
        var bytes = CreateFixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(markerOffset + CompoundFileLayoutOffsets.EntryLeft), storageIdentifier);
        WriteEntry(bytes.AsSpan(storageOffset, CompoundFileConstants.DirectoryEntrySize), "Nested", CompoundFileConstants.TypeStorage, int.MaxValue);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).IsTrue();
    }

    /// <summary>Only sibling pointers on the preliminary DataSpaces lookup path are followed.</summary>
    /// <param name="entryIdentifier">The modified directory identifier.</param>
    /// <param name="pointerOffset">The sibling field.</param>
    /// <param name="fails">Whether DataSpaces lookup reaches the corrupt pointer.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1, CompoundFileLayoutOffsets.EntryLeft, true)]
    [Arguments(1, CompoundFileLayoutOffsets.EntryRight, false)]
    [Arguments(2, CompoundFileLayoutOffsets.EntryLeft, false)]
    [Arguments(2, CompoundFileLayoutOffsets.EntryRight, true)]
    public async Task DataSpacesLookupFollowsOnlyComparedSiblingPath(int entryIdentifier, int pointerOffset, bool fails)
    {
        const int directoryOffset = 1024;
        var bytes = CreateUnrelatedFixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(directoryOffset + (entryIdentifier * CompoundFileConstants.DirectoryEntrySize) + pointerOffset), int.MaxValue);
        await using var stream = new MemoryStream(bytes, writable: false);
        if (fails)
        {
            await Assert.That(() => EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).ThrowsExactly<InvalidDataException>();
        }
        else
        {
            await Assert.That(EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).IsTrue();
        }
    }

    /// <summary>Lookup does not validate declared name lengths on unrelated directory entries.</summary>
    /// <param name="nameLength">The invalid declared UTF-16 name length.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(3)]
    [Arguments(66)]
    public async Task UnrelatedNameLengthIsNotValidated(int nameLength)
    {
        const int unrelatedOffset = 1280;
        var bytes = CreateUnrelatedFixture();
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(unrelatedOffset + CompoundFileLayoutOffsets.EntryNameBytes), checked((ushort)nameLength));
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).IsTrue();
    }

    /// <summary>A corrupt marker-only search path reports absence after the preliminary DataSpaces search succeeds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CorruptMarkerOnlySearchPathReturnsFalse()
    {
        const int firstOffset = 1152;
        const int leftIdentifier = 2;
        var bytes = CreateUnrelatedFixture();
        WriteEntry(bytes.AsSpan(firstOffset, CompoundFileConstants.DirectoryEntrySize), "MiddleNameXX", CompoundFileConstants.TypeStorage, CompoundFileConstants.NoStream);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(firstOffset + CompoundFileLayoutOffsets.EntryLeft), leftIdentifier);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(firstOffset + CompoundFileLayoutOffsets.EntryRight), int.MaxValue);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).IsFalse();
    }

    /// <summary>Version parsing precedes validation of an existing map's payload allocation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidVersionPrecedesInvalidMapAllocation()
    {
        const int fileSize = 2048;
        const int markerOffset = 1152;
        const int dataSpacesOffset = 1280;
        const int mapOffset = 1408;
        const int versionOffset = 1536;
        const int dataSpacesIdentifier = 2;
        const int mapIdentifier = 3;
        const int versionIdentifier = 4;
        const int nextDirectorySector = 2;
        var bytes = CreateFixture();
        Array.Resize(ref bytes, fileSize);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileConstants.HeaderSize + sizeof(int)), nextDirectorySector);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileConstants.HeaderSize + (sizeof(int) * nextDirectorySector)), CompoundFileConstants.EndOfChain);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(markerOffset + CompoundFileLayoutOffsets.EntryLeft), dataSpacesIdentifier);
        WriteEntry(bytes.AsSpan(dataSpacesOffset, CompoundFileConstants.DirectoryEntrySize), DataSpaceStorageName, CompoundFileConstants.TypeStorage, mapIdentifier);
        WriteEntry(bytes.AsSpan(mapOffset, CompoundFileConstants.DirectoryEntrySize), "DataSpaceMap", CompoundFileConstants.TypeStream, CompoundFileConstants.NoStream);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(mapOffset + CompoundFileLayoutOffsets.EntryLeft), versionIdentifier);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(mapOffset + CompoundFileLayoutOffsets.EntrySize), 1);
        WriteEntry(bytes.AsSpan(versionOffset, CompoundFileConstants.DirectoryEntrySize), nameof(Version), CompoundFileConstants.TypeStream, CompoundFileConstants.NoStream);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(() => EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).ThrowsExactly<EndOfStreamException>();
    }

    /// <summary>Corrupt metadata child enumeration propagates the native direct COM failure.</summary>
    /// <param name="storageName">The metadata storage whose enumeration fails.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("DataSpaceInfo")]
    [Arguments("TransformInfo")]
    public async Task CorruptMetadataEnumerationThrowsDirectComException(string storageName)
    {
        const int markerOffset = 1152;
        const int dataSpacesOffset = 1280;
        const int metadataOffset = 1408;
        const int dataSpacesIdentifier = 2;
        const int metadataIdentifier = 3;
        const int corruptDocFile = unchecked((int)0x80030109);
        var bytes = CreateFixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(markerOffset + CompoundFileLayoutOffsets.EntryLeft), dataSpacesIdentifier);
        WriteEntry(bytes.AsSpan(dataSpacesOffset, CompoundFileConstants.DirectoryEntrySize), DataSpaceStorageName, CompoundFileConstants.TypeStorage, metadataIdentifier);
        WriteEntry(bytes.AsSpan(metadataOffset, CompoundFileConstants.DirectoryEntrySize), storageName, CompoundFileConstants.TypeStorage, int.MaxValue);
        await using var stream = new MemoryStream(bytes, writable: false);
        var exception = await Assert.That(() => EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).ThrowsExactly<COMException>();
        await Assert.That(exception!.HResult).IsEqualTo(corruptDocFile);
        await Assert.That(exception.InnerException).IsNull();
    }

    /// <summary>Invalid declared names fail during metadata enumeration with the native direct COM error.</summary>
    /// <param name="nameLength">The malformed declared name byte count.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(3)]
    [Arguments(66)]
    public async Task InvalidMetadataEnumerationNameThrowsDirectComException(int nameLength)
    {
        const int fileSize = 2048;
        const int markerOffset = 1152;
        const int dataSpacesOffset = 1280;
        const int metadataOffset = 1408;
        const int brokenOffset = 1536;
        const int dataSpacesIdentifier = 2;
        const int metadataIdentifier = 3;
        const int brokenIdentifier = 4;
        const int nextDirectorySector = 2;
        var bytes = CreateFixture();
        Array.Resize(ref bytes, fileSize);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileConstants.HeaderSize + sizeof(int)), nextDirectorySector);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileConstants.HeaderSize + (sizeof(int) * nextDirectorySector)), CompoundFileConstants.EndOfChain);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(markerOffset + CompoundFileLayoutOffsets.EntryLeft), dataSpacesIdentifier);
        WriteEntry(bytes.AsSpan(dataSpacesOffset, CompoundFileConstants.DirectoryEntrySize), DataSpaceStorageName, CompoundFileConstants.TypeStorage, metadataIdentifier);
        WriteEntry(bytes.AsSpan(metadataOffset, CompoundFileConstants.DirectoryEntrySize), "DataSpaceInfo", CompoundFileConstants.TypeStorage, brokenIdentifier);
        WriteEntry(bytes.AsSpan(brokenOffset, CompoundFileConstants.DirectoryEntrySize), "Broken", CompoundFileConstants.TypeStream, CompoundFileConstants.NoStream);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(brokenOffset + CompoundFileLayoutOffsets.EntryNameBytes), checked((ushort)nameLength));
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(() => EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).ThrowsExactly<COMException>();
    }

    /// <summary>Invalid content in the first cyclic payload sector retains its native parsing error.</summary>
    /// <param name="readBeyondFirstSector">Whether valid initial fields request content beyond the first sector.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CyclicMetadataPayloadPreservesFirstSectorParsingError(bool readBeyondFirstSector)
    {
        const int fileSize = 2048;
        const int markerOffset = 1152;
        const int dataSpacesOffset = 1280;
        const int mapOffset = 1408;
        const int dataSpacesIdentifier = 2;
        const int mapIdentifier = 3;
        const int payloadSector = 2;
        const int declaredSize = 8192;
        const long payloadReadEnd = 2048;
        var bytes = CreateFixture();
        Array.Resize(ref bytes, fileSize);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileConstants.HeaderSize + (payloadSector * sizeof(int))), payloadSector);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(markerOffset + CompoundFileLayoutOffsets.EntryLeft), dataSpacesIdentifier);
        WriteEntry(bytes.AsSpan(dataSpacesOffset, CompoundFileConstants.DirectoryEntrySize), DataSpaceStorageName, CompoundFileConstants.TypeStorage, mapIdentifier);
        WriteEntry(bytes.AsSpan(mapOffset, CompoundFileConstants.DirectoryEntrySize), "DataSpaceMap", CompoundFileConstants.TypeStream, CompoundFileConstants.NoStream);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(mapOffset + CompoundFileLayoutOffsets.EntryStartSector), payloadSector);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(mapOffset + CompoundFileLayoutOffsets.EntrySize), declaredSize);
        if (readBeyondFirstSector)
        {
            const int payloadOffset = 1536;
            const int headerSize = 8;
            const int recordCountOffset = 4;
            const int labelLengthOffset = 16;
            const int labelLength = 8000;
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(payloadOffset), headerSize);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(payloadOffset + recordCountOffset), 1);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(payloadOffset + labelLengthOffset), labelLength);
        }

        await using var stream = new MemoryStream(bytes, writable: false);
        if (readBeyondFirstSector)
        {
            await Assert.That(() => EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).ThrowsExactly<IOException>();
        }
        else
        {
            await Assert.That(() => EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).ThrowsExactly<FileFormatException>();
        }

        await Assert.That(stream.Position).IsEqualTo(payloadReadEnd);
    }

    /// <summary>Unused cyclic mini FAT sectors do not affect native marker detection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnusedCyclicMiniFatIsIgnored()
    {
        const int firstMiniFatSector = 2;
        const int fileSize = 2048;
        var bytes = CreateFixture();
        Array.Resize(ref bytes, fileSize);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.FirstMiniFatSector), firstMiniFatSector);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.MiniFatSectorCount), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileConstants.HeaderSize + (firstMiniFatSector * sizeof(int))), firstMiniFatSector);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).IsTrue();
    }

    /// <summary>Mini FAT location/count inconsistencies fail while opening the compound storage.</summary>
    /// <param name="count">The mini FAT sector count.</param>
    /// <param name="start">The first mini FAT sector.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 1)]
    [Arguments(0, 0)]
    [Arguments(0, CompoundFileConstants.FatSector)]
    [Arguments(0, CompoundFileConstants.DifatSector)]
    [Arguments(1, CompoundFileConstants.EndOfChain)]
    [Arguments(1, int.MaxValue)]
    public async Task InconsistentMiniFatHeaderThrowsIOException(int count, int start)
    {
        var bytes = CreateFixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.MiniFatSectorCount), count);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.FirstMiniFatSector), start);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(() => EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).ThrowsExactly<IOException>();
    }

    /// <summary>Both native absence markers are accepted when the mini FAT count is zero.</summary>
    /// <param name="start">The absent mini FAT marker.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(CompoundFileConstants.FreeSector)]
    [Arguments(CompoundFileConstants.EndOfChain)]
    public async Task AbsentMiniFatMarkersAreAccepted(int start)
    {
        var bytes = CreateFixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.FirstMiniFatSector), start);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageProbeReader.HasRootStream(stream, MarkerName)).IsTrue();
    }

    /// <summary>Creates a marker with a shorter unrelated left sibling for DataSpaces lookup.</summary>
    /// <returns>The compound file bytes.</returns>
    private static byte[] CreateUnrelatedFixture()
    {
        const int markerOffset = 1152;
        const int unrelatedOffset = markerOffset + CompoundFileConstants.DirectoryEntrySize;
        const int unrelatedIdentifier = 2;
        var bytes = CreateFixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(markerOffset + CompoundFileLayoutOffsets.EntryLeft), unrelatedIdentifier);
        WriteEntry(bytes.AsSpan(unrelatedOffset, CompoundFileConstants.DirectoryEntrySize), "Unrelated", CompoundFileConstants.TypeStorage, CompoundFileConstants.NoStream);
        return bytes;
    }

    /// <summary>Builds a minimal independent native-oracle fixture with a root marker stream.</summary>
    /// <returns>The compound file bytes.</returns>
    private static byte[] CreateFixture()
    {
        const int totalSize = 1536;
        const int directoryOffset = 1024;
        const int markerOffset = directoryOffset + CompoundFileConstants.DirectoryEntrySize;
        var bytes = new byte[totalSize];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes, 0xE11AB1A1E011CFD0UL);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.MinorVersion), CompoundFileConstants.MinorVersion);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.MajorVersion), CompoundFileConstants.MajorVersion3);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.ByteOrder), CompoundFileConstants.ByteOrderMark);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.SectorShift), CompoundFileConstants.Shift512);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.MiniSectorShift), CompoundFileConstants.MiniSectorShift);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.FatSectorCount), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.FirstDirectorySector), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.MiniStreamCutoff), CompoundFileConstants.MiniStreamCutoff);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.FirstMiniFatSector), CompoundFileConstants.EndOfChain);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.FirstDifatSector), CompoundFileConstants.EndOfChain);
        for (var offset = CompoundFileLayoutOffsets.HeaderDifat; offset < CompoundFileConstants.SectorSize512; offset += sizeof(int))
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), -1);
        }

        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileLayoutOffsets.HeaderDifat), 0);
        for (var offset = CompoundFileConstants.SectorSize512; offset < directoryOffset; offset += sizeof(int))
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), -1);
        }

        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileConstants.SectorSize512), CompoundFileConstants.FatSector);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(CompoundFileConstants.SectorSize512 + sizeof(int)), CompoundFileConstants.EndOfChain);
        WriteEntry(bytes.AsSpan(directoryOffset, CompoundFileConstants.DirectoryEntrySize), CompoundFileConstants.RootEntryName, CompoundFileConstants.TypeRoot, 1);
        WriteEntry(bytes.AsSpan(markerOffset, CompoundFileConstants.DirectoryEntrySize), MarkerName, CompoundFileConstants.TypeStream, -1);
        return bytes;
    }

    /// <summary>Writes a directory entry with empty content and no siblings.</summary>
    /// <param name="entry">The entry bytes.</param>
    /// <param name="name">The directory name.</param>
    /// <param name="type">The object type.</param>
    /// <param name="child">The first child identifier.</param>
    private static void WriteEntry(Span<byte> entry, string name, byte type, int child)
    {
        var nameLength = Encoding.Unicode.GetBytes(name + '\0', entry);
        BinaryPrimitives.WriteUInt16LittleEndian(entry[CompoundFileLayoutOffsets.EntryNameBytes..], checked((ushort)nameLength));
        entry[CompoundFileLayoutOffsets.EntryObjectType] = type;
        entry[CompoundFileLayoutOffsets.EntryColor] = 1;
        BinaryPrimitives.WriteInt32LittleEndian(entry[CompoundFileLayoutOffsets.EntryLeft..], -1);
        BinaryPrimitives.WriteInt32LittleEndian(entry[CompoundFileLayoutOffsets.EntryRight..], -1);
        BinaryPrimitives.WriteInt32LittleEndian(entry[CompoundFileLayoutOffsets.EntryChild..], child);
        BinaryPrimitives.WriteInt32LittleEndian(entry[CompoundFileLayoutOffsets.EntryStartSector..], CompoundFileConstants.EndOfChain);
    }

    /// <summary>Provides short reads over the independent compound fixture.</summary>
    /// <param name="bytes">The compound file bytes.</param>
    /// <param name="maximumSectorRead">The maximum bytes returned after the header.</param>
    /// <param name="fullHeader">Whether the initial header read is complete.</param>
    private sealed class ShortReadStream(byte[] bytes, int maximumSectorRead, bool fullHeader) : MemoryStream(bytes, writable: false)
    {
        /// <inheritdoc />
        public override int Read(Span<byte> buffer) =>
            base.Read(buffer[..Math.Min(buffer.Length, fullHeader && Position == 0 ? CompoundFileConstants.HeaderSize : maximumSectorRead)]);
    }
}
