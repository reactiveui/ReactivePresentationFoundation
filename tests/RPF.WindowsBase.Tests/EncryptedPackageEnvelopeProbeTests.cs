// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO.Packaging;
using System.Runtime.InteropServices;
using System.Text;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks encrypted-envelope detection using independently assembled OLE compound files.</summary>
public sealed class EncryptedPackageEnvelopeProbeTests
{
    /// <summary>The reserved stream name recognized by WPF.</summary>
    private const string MarkerName = "EncryptedPackage";

    /// <summary>Length callback failures are retried once and wrapped without reading or seeking.</summary>
    /// <param name="errorKind">The caller exception category.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("invalid")]
    [Arguments("io")]
    [Arguments("unsupported")]
    public async Task LengthFailuresAreWrappedAfterTwoCallbacks(string errorKind)
    {
        const int expectedCalls = 2;
        const int packageError = unchecked((int)0x80131620);
        var original = CreateOperationError(errorKind);
        await using var stream = new ProbeStream(readable: true, seekable: true, throwOnRead: false, throwOnSeek: false)
        {
            LengthError = original,
        };
        var exception = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream))
            .ThrowsExactly<IOException>().WithMessageContaining("Cannot create package on stream.");
        await Assert.That(exception!.HResult).IsEqualTo(packageError);
        await Assert.That(exception.InnerException).IsTypeOf<COMException>();
        await Assert.That(exception.InnerException!.HResult).IsEqualTo(original.HResult);
        await Assert.That(stream.LengthCalls).IsEqualTo(expectedCalls);
        await Assert.That(stream.ReadCalls).IsEqualTo(0);
        await Assert.That(stream.SeekCalls).IsEqualTo(0);
        await Assert.That(stream.WasDisposed).IsFalse();
    }

    /// <summary>Capability validation happens before querying a failing length callback.</summary>
    /// <param name="readable">Whether the caller supports reading.</param>
    /// <param name="seekable">Whether the caller supports seeking.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, true)]
    [Arguments(true, false)]
    public async Task CapabilityValidationPrecedesLengthCallback(bool readable, bool seekable)
    {
        await using var stream = new ProbeStream(readable, seekable, throwOnRead: false, throwOnSeek: false)
        {
            LengthError = new IOException("Length failed."),
        };
        if (!readable)
        {
            await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<ArgumentException>();
        }
        else
        {
            await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<NotSupportedException>();
        }

        await Assert.That(stream.LengthCalls).IsEqualTo(0);
        await Assert.That(stream.ReadCalls).IsEqualTo(0);
        await Assert.That(stream.SeekCalls).IsEqualTo(0);
        await Assert.That(stream.WasDisposed).IsFalse();
    }

    /// <summary>Detection requires the first read to fill the compound-file header.</summary>
    /// <param name="maximumRead">The maximum number of bytes returned by each read.</param>
    /// <param name="expected">Whether native detection recognizes the envelope.</param>
    /// <param name="position">The expected caller-stream position after probing.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1, false, 1)]
    [Arguments(16, false, 16)]
    [Arguments(256, false, 256)]
    [Arguments(511, false, 511)]
    [Arguments(512, true, 1536)]
    public async Task ShortHeaderReadsReturnFalseWithoutRetry(int maximumRead, bool expected, long position)
    {
        await using var stream = new ProbeStream(readable: true, seekable: true, throwOnRead: false, throwOnSeek: false, maximumRead: maximumRead);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsEqualTo(expected);
        await Assert.That(stream.Position).IsEqualTo(position);
        await Assert.That(stream.WasDisposed).IsFalse();
    }

    /// <summary>Detection reports sector reads that end before filling the requested buffer as corrupt storage.</summary>
    /// <param name="maximumRead">The maximum read size after the complete first header read.</param>
    /// <param name="position">The expected caller-stream position after the failed sector read.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1, 513)]
    [Arguments(16, 528)]
    [Arguments(256, 768)]
    [Arguments(511, 1023)]
    public async Task ShortSectorReadsThrowIOExceptionWithoutRetry(int maximumRead, long position)
    {
        const int corruptStorage = unchecked((int)0x80030109);
        await using var stream = new ProbeStream(readable: true, seekable: true, throwOnRead: false, throwOnSeek: false, maximumRead: maximumRead, completeFirstRead: true);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<IOException>();
        await Assert.That(exception!.InnerException).IsTypeOf<COMException>();
        await Assert.That(exception.InnerException!.HResult).IsEqualTo(corruptStorage);
        await Assert.That(stream.Position).IsEqualTo(position);
        await Assert.That(stream.WasDisposed).IsFalse();
    }

    /// <summary>A complete header and full subsequent sector reads recognize the envelope.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FullSectorReadsAfterFullHeaderRecognizeEnvelope()
    {
        const int sectorSize = 512;
        const long expectedPosition = 1536;
        await using var stream = new ProbeStream(readable: true, seekable: true, throwOnRead: false, throwOnSeek: false, maximumRead: sectorSize, completeFirstRead: true);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
        await Assert.That(stream.Position).IsEqualTo(expectedPosition);
        await Assert.That(stream.WasDisposed).IsFalse();
    }

    /// <summary>Detection rereads the header and rejects a short second header read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnlyFirstHeaderReadCompleteReturnsFalse()
    {
        const int shortRead = 16;
        await using var stream = new ProbeStream(readable: true, seekable: true, throwOnRead: false, throwOnSeek: false, maximumRead: shortRead)
        {
            CompleteOnlyFirstRead = true,
        };
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsFalse();
        await Assert.That(stream.Position).IsEqualTo(shortRead);
        await Assert.That(stream.WasDisposed).IsFalse();
    }

    /// <summary>Detection recognizes the marker without reading its stream allocation or content.</summary>
    /// <param name="start">The marker's starting sector.</param>
    /// <param name="size">The marker's advertised stream length.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-2, 1)]
    [Arguments(int.MaxValue, 0)]
    public async Task MarkerContentAllocationIsNotValidated(int start, int size)
    {
        const int markerStartOffset = 1024 + 128 + 116;
        const int markerSizeOffset = 1024 + 128 + 120;
        var bytes = CreateCompoundFile(MarkerName, storage: false, nested: false);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(markerStartOffset), start);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(markerSizeOffset), size);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
    }

    /// <summary>Detection does not traverse children of unrelated root storages.</summary>
    /// <param name="includeMarker">Whether the root contains the marker in addition to the unrelated storage.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnrelatedStorageChildrenAreNotTraversed(bool includeMarker)
    {
        const int entrySize = 128;
        const int unrelatedEntryOffset = 1024 + 128;
        const int rightSiblingOffset = 72;
        const int colorOffset = 67;
        const byte storageType = 1;
        const byte streamType = 2;
        const byte red = 0;
        const int markerEntry = 2;
        const int noChild = -1;
        var bytes = CreateCompoundFile("Nested", storage: true, nested: false);
        WriteDirectoryEntry(bytes.AsSpan(unrelatedEntryOffset, entrySize), "Nested", storageType, int.MaxValue);
        if (includeMarker)
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(unrelatedEntryOffset + rightSiblingOffset), markerEntry);
            WriteDirectoryEntry(bytes.AsSpan(unrelatedEntryOffset + entrySize, entrySize), MarkerName, streamType, noChild);
            bytes[unrelatedEntryOffset + entrySize + colorOffset] = red;
        }

        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsEqualTo(includeMarker);
    }

    /// <summary>A malformed allocation-table header still fails before root marker lookup.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InconsistentMiniFatHeaderThrowsIOException()
    {
        const int firstMiniFatOffset = 60;
        const int miniFatCountOffset = 64;
        var bytes = CreateCompoundFile(MarkerName, storage: false, nested: false);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(firstMiniFatOffset), int.MaxValue);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(miniFatCountOffset), 1);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<IOException>();
    }

    /// <summary>The native probe tolerates noncanonical version and byte-order header fields.</summary>
    /// <param name="offset">The offset of the header byte cleared by the native compatibility fixture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(26)]
    [Arguments(28)]
    public async Task NoncanonicalVersionAndByteOrderRemainRecognized(int offset)
    {
        var bytes = CreateCompoundFile(MarkerName, storage: false, nested: false);
        bytes[offset] = 0;
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
    }

    /// <summary>The native probe rejects an unsupported sector shift as a package I/O error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidSectorShiftThrowsIOException()
    {
        const int sectorShiftOffset = 30;
        var bytes = CreateCompoundFile(MarkerName, storage: false, nested: false);
        bytes[sectorShiftOffset] = 0;
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<IOException>();
    }

    /// <summary>A disposed caller stream reports the WPF nonreadable-stream argument error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposedStreamReportsUnreadableArgument()
    {
        var stream = new MemoryStream();
        await stream.DisposeAsync();
        await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream))
            .ThrowsExactly<ArgumentException>().WithMessageContaining("Cannot create StorageRoot on a nonreadable stream.");
    }

    /// <summary>Unsupported capabilities are rejected before reading and preserve caller ownership.</summary>
    /// <param name="readable">Whether the stream reports read support.</param>
    /// <param name="seekable">Whether the stream reports seek support.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, true)]
    [Arguments(true, false)]
    public async Task UnsupportedStreamCapabilitiesPreserveOwnership(bool readable, bool seekable)
    {
        await using var stream = new ProbeStream(readable, seekable, throwOnRead: false, throwOnSeek: false);
        if (!readable)
        {
            await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream))
                .ThrowsExactly<ArgumentException>().WithMessageContaining("Cannot create StorageRoot on a nonreadable stream.");
        }
        else
        {
            await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream))
                .ThrowsExactly<NotSupportedException>().WithMessageContaining("Streams for exposure as ILockBytes must be seekable.");
        }

        await Assert.That(stream.WasDisposed).IsFalse();
    }

    /// <summary>Caller read and seek failures are wrapped as package I/O errors without closing the stream.</summary>
    /// <param name="throwOnRead">Whether reading fails.</param>
    /// <param name="throwOnSeek">Whether seeking fails.</param>
    /// <param name="errorKind">The caller exception category.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, false, "invalid")]
    [Arguments(false, true, "invalid")]
    [Arguments(true, false, "io")]
    [Arguments(false, true, "io")]
    [Arguments(true, false, "unsupported")]
    [Arguments(false, true, "unsupported")]
    public async Task StreamOperationFailuresBecomeIOException(bool throwOnRead, bool throwOnSeek, string errorKind)
    {
        const int packageError = unchecked((int)0x80131620);
        var original = CreateOperationError(errorKind);
        await using var stream = new ProbeStream(readable: true, seekable: true, throwOnRead, throwOnSeek, original);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream))
            .ThrowsExactly<IOException>().WithMessageContaining("Cannot create package on stream.");
        await Assert.That(exception!.HResult).IsEqualTo(packageError);
        await Assert.That(exception.InnerException).IsTypeOf<COMException>();
        await Assert.That(exception.InnerException!.HResult).IsEqualTo(original.HResult);
        await Assert.That(stream.WasDisposed).IsFalse();
    }

    /// <summary>A seekable caller stream remains open and detection starts at its beginning.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProbeIgnoresInitialPositionAndLeavesStreamOpenAtEnd()
    {
        const int initialPosition = 17;
        var bytes = CreateCompoundFile(MarkerName, storage: false, nested: false);
        await using var stream = new MemoryStream(bytes, writable: false);
        stream.Position = initialPosition;
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
        await Assert.That(stream.CanRead).IsTrue();
        await Assert.That(stream.Position).IsEqualTo(bytes.LongLength);
    }

    /// <summary>Noncompound inputs return false after reading no more than the header.</summary>
    /// <param name="length">The input byte count.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(7)]
    [Arguments(8)]
    [Arguments(511)]
    [Arguments(512)]
    [Arguments(1024)]
    public async Task NoncompoundStreamReturnsFalseAndRemainsOpen(int length)
    {
        const int headerLength = 512;
        await using var stream = new MemoryStream(new byte[length], writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsFalse();
        await Assert.That(stream.Position).IsEqualTo(Math.Min(length, headerLength));
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>A partial compound header is treated as a noncompound input.</summary>
    /// <param name="length">The truncated input length.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(8)]
    [Arguments(511)]
    public async Task IncompleteCompoundHeaderReturnsFalse(int length)
    {
        var bytes = CreateCompoundFile(MarkerName, storage: false, nested: false);
        await using var stream = new MemoryStream(bytes[..length], writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsFalse();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>A recognized header with missing sectors reports a corrupt package while preserving caller ownership.</summary>
    /// <param name="length">The truncated input length.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(512)]
    [Arguments(1024)]
    [Arguments(1535)]
    public async Task TruncatedCompoundSectorsThrowIOException(int length)
    {
        var bytes = CreateCompoundFile(MarkerName, storage: false, nested: false);
        await using var stream = new MemoryStream(bytes[..length], writable: false);
        await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<IOException>();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>The overloads validate null arguments using the WPF parameter names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullArgumentsUseWpfParameterNames()
    {
        await Assert.That(static () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope((Stream)null!))
            .ThrowsExactly<ArgumentNullException>().WithParameterName("stream");
        await Assert.That(static () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope((string)null!))
            .ThrowsExactly<ArgumentNullException>().WithParameterName("fileName");
    }

    /// <summary>Empty and missing file paths preserve the native argument and file errors.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidPathsPreserveWpfExceptions()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.cfb");
        await Assert.That(static () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(string.Empty))
            .ThrowsExactly<ArgumentException>().WithParameterName(nameof(Path));
        await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(missing)).ThrowsExactly<FileNotFoundException>();
    }

    /// <summary>Detection recognizes an empty root stream without requiring encryption metadata or payload.</summary>
    /// <param name="name">The root stream name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(MarkerName)]
    [Arguments("encryptedpackage")]
    [Arguments("ENCRYPTEDPACKAGE")]
    public async Task RootMarkerStreamIsRecognizedRegardlessOfCase(string name)
    {
        await using var stream = new MemoryStream(CreateCompoundFile(name, storage: false, nested: false), writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
    }

    /// <summary>Detection requires a root stream with the exact marker name.</summary>
    /// <param name="name">The element name.</param>
    /// <param name="storage">Whether the element is a storage.</param>
    /// <param name="nested">Whether the element is inside a child storage.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("EncryptedPackagx", false, false)]
    [Arguments(MarkerName, true, false)]
    [Arguments(MarkerName, false, true)]
    public async Task OtherElementsAreNotRecognized(string name, bool storage, bool nested)
    {
        await using var stream = new MemoryStream(CreateCompoundFile(name, storage, nested), writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsFalse();
    }

    /// <summary>A valid compound file with an empty root is not an encrypted envelope.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyCompoundRootIsNotRecognized()
    {
        const int rootChildOffset = 1024 + 76;
        const int firstChildOffset = 1024 + 128;
        const int noChild = -1;
        var bytes = CreateCompoundFile(MarkerName, storage: false, nested: false);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(rootChildOffset), noChild);
        bytes.AsSpan(firstChildOffset).Clear();
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsFalse();
    }

    /// <summary>Both overloads identify the same independent compound file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FileProbeRecognizesRootMarkerAndReleasesFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.cfb");
        try
        {
            await File.WriteAllBytesAsync(path, CreateCompoundFile(MarkerName, storage: false, nested: false));
            await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(path)).IsTrue();
            await using var exclusive = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            await Assert.That(exclusive.CanWrite).IsTrue();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Builds representative caller failures without reflection.</summary>
    /// <param name="kind">The exception category.</param>
    /// <returns>The failure reported by stream callbacks.</returns>
    private static Exception CreateOperationError(string kind) => kind switch
    {
        "io" => new IOException("Caller I/O failure."),
        "unsupported" => new NotSupportedException("Caller operation unsupported."),
        _ => new InvalidOperationException("Caller operation invalid."),
    };

    /// <summary>Constructs a minimal version-three CFB image without using the implementation's storage writer.</summary>
    /// <param name="name">The name of the element under test.</param>
    /// <param name="storage">Whether the element is a storage rather than a stream.</param>
    /// <param name="nested">Whether to place the element inside a child storage.</param>
    /// <returns>A header, one FAT sector and one directory sector.</returns>
    private static byte[] CreateCompoundFile(string name, bool storage, bool nested)
    {
        const int sectorSize = 512;
        const int sectorCountWithHeader = 3;
        const int directoryOffset = sectorSize * 2;
        const int entrySize = 128;
        const int free = -1;
        const int end = -2;
        const int fat = -3;
        const byte rootType = 5;
        const byte storageType = 1;
        const byte streamType = 2;
        const int nestedEntry = 2;
        var bytes = new byte[sectorSize * sectorCountWithHeader];
        WriteHeader(bytes.AsSpan(0, sectorSize));
        for (var offset = sectorSize; offset < directoryOffset; offset += sizeof(int))
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), free);
        }

        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(sectorSize), fat);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(sectorSize + sizeof(int)), end);
        WriteDirectoryEntry(bytes.AsSpan(directoryOffset, entrySize), "Root Entry", rootType, 1);
        WriteDirectoryEntry(bytes.AsSpan(directoryOffset + entrySize, entrySize), nested ? "Child" : name, nested || storage ? storageType : streamType, nested ? nestedEntry : free);
        if (nested)
        {
            WriteDirectoryEntry(bytes.AsSpan(directoryOffset + (entrySize * nestedEntry), entrySize), name, storage ? storageType : streamType, free);
        }

        return bytes;
    }

    /// <summary>Writes the independent fixture's version-three header.</summary>
    /// <param name="bytes">The header buffer.</param>
    private static void WriteHeader(Span<byte> bytes)
    {
        const int minorVersionOffset = 24;
        const int majorVersionOffset = 26;
        const int byteOrderOffset = 28;
        const int sectorShiftOffset = 30;
        const int miniSectorShiftOffset = 32;
        const int fatCountOffset = 44;
        const int directorySectorOffset = 48;
        const int cutoffOffset = 56;
        const int miniFatOffset = 60;
        const int difatOffset = 68;
        const int headerFatOffset = 76;
        const ushort minorVersion = 0x003E;
        const ushort majorVersion = 3;
        const ushort byteOrder = 0xFFFE;
        const ushort sectorShift = 9;
        const ushort miniSectorShift = 6;
        const int cutoff = 4096;
        const int free = -1;
        const int end = -2;
        const ulong signature = 0xE11AB1A1E011CFD0UL;
        BinaryPrimitives.WriteUInt64LittleEndian(bytes, signature);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[minorVersionOffset..], minorVersion);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[majorVersionOffset..], majorVersion);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[byteOrderOffset..], byteOrder);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[sectorShiftOffset..], sectorShift);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[miniSectorShiftOffset..], miniSectorShift);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[fatCountOffset..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[directorySectorOffset..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[cutoffOffset..], cutoff);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[miniFatOffset..], end);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[difatOffset..], end);
        for (var offset = headerFatOffset; offset < bytes.Length; offset += sizeof(int))
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes[offset..], free);
        }

        BinaryPrimitives.WriteInt32LittleEndian(bytes[headerFatOffset..], 0);
    }

    /// <summary>Writes an empty stream or storage directory entry with no siblings.</summary>
    /// <param name="entry">The directory entry bytes.</param>
    /// <param name="name">The element name.</param>
    /// <param name="type">The CFB object type.</param>
    /// <param name="child">The identifier of the first child, or minus one.</param>
    private static void WriteDirectoryEntry(Span<byte> entry, string name, byte type, int child)
    {
        const int nameLengthOffset = 64;
        const int typeOffset = 66;
        const int colorOffset = 67;
        const int leftOffset = 68;
        const int rightOffset = 72;
        const int childOffset = 76;
        const int startOffset = 116;
        const int noSibling = -1;
        const int end = -2;
        const byte black = 1;
        var nameBytes = Encoding.Unicode.GetBytes(name + '\0', entry);
        BinaryPrimitives.WriteUInt16LittleEndian(entry[nameLengthOffset..], checked((ushort)nameBytes));
        entry[typeOffset] = type;
        entry[colorOffset] = black;
        BinaryPrimitives.WriteInt32LittleEndian(entry[leftOffset..], noSibling);
        BinaryPrimitives.WriteInt32LittleEndian(entry[rightOffset..], noSibling);
        BinaryPrimitives.WriteInt32LittleEndian(entry[childOffset..], child);
        BinaryPrimitives.WriteInt32LittleEndian(entry[startOffset..], end);
    }

    /// <summary>Exposes controlled capability and operation failures while tracking caller ownership.</summary>
    /// <param name="readable">Whether reading is supported.</param>
    /// <param name="seekable">Whether seeking is supported.</param>
    /// <param name="throwOnRead">Whether a read throws.</param>
    /// <param name="throwOnSeek">Whether a seek throws.</param>
    /// <param name="operationError">The optional exception raised by failing callbacks.</param>
    /// <param name="maximumRead">The maximum number of bytes returned by each read.</param>
    /// <param name="completeFirstRead">Whether to complete reads that begin within the header.</param>
    private sealed class ProbeStream(
        bool readable,
        bool seekable,
        bool throwOnRead,
        bool throwOnSeek,
        Exception? operationError = null,
        int maximumRead = int.MaxValue,
        bool completeFirstRead = false) : Stream
    {
        /// <summary>The independent compound image backing successful operations.</summary>
        private readonly MemoryStream _inner = new(CreateCompoundFile(MarkerName, storage: false, nested: false), writable: false);

        /// <summary>Whether the caller has requested any bytes yet.</summary>
        private bool _hasRead;

        /// <summary>Gets a value indicating whether the probe closed the caller's stream.</summary>
        public bool WasDisposed { get; private set; }

        /// <summary>Gets a value indicating whether only the first read callback returns its complete buffer.</summary>
        public bool CompleteOnlyFirstRead { get; init; }

        /// <summary>Gets the optional error raised by length callbacks.</summary>
        public Exception? LengthError { get; init; }

        /// <summary>Gets the number of length callbacks.</summary>
        public int LengthCalls { get; private set; }

        /// <summary>Gets the number of read callbacks.</summary>
        public int ReadCalls { get; private set; }

        /// <summary>Gets the number of seek callbacks.</summary>
        public int SeekCalls { get; private set; }

        /// <inheritdoc/>
        public override bool CanRead => readable;

        /// <inheritdoc/>
        public override bool CanSeek => seekable;

        /// <inheritdoc/>
        public override bool CanWrite => false;

        /// <inheritdoc/>
        public override long Length
        {
            get
            {
                LengthCalls++;
                return LengthError is { } error ? throw error : _inner.Length;
            }
        }

        /// <inheritdoc/>
        public override long Position
        {
            get => _inner.Position;
            set => Seek(value, SeekOrigin.Begin);
        }

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count)
        {
            ReadCalls++;
            if (throwOnRead)
            {
                throw operationError ?? new InvalidOperationException("Read failed.");
            }

            const int headerLength = 512;
            var completeRead = (completeFirstRead && _inner.Position < headerLength) || (CompleteOnlyFirstRead && !_hasRead);
            var readCount = completeRead ? count : Math.Min(count, maximumRead);
            _hasRead = true;
            return _inner.Read(buffer, offset, readCount);
        }

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin)
        {
            SeekCalls++;
            return throwOnSeek ? throw operationError ?? new InvalidOperationException("Seek failed.") : _inner.Seek(offset, origin);
        }

        /// <inheritdoc/>
        public override void Flush() => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                WasDisposed = true;
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
