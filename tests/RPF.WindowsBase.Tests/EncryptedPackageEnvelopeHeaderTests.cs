// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Packaging;
using System.Runtime.InteropServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native-confirmed compound header, sector boundaries and caller stream positions.</summary>
public sealed class EncryptedPackageEnvelopeHeaderTests
{
    /// <summary>Header FAT count field.</summary>
    private const int FatCount = 44;

    /// <summary>Header first directory sector field.</summary>
    private const int DirectoryStart = 48;

    /// <summary>Header first inline FAT sector field.</summary>
    private const int FatStart = 76;

    /// <summary>FAT entry for native directory sector1.</summary>
    private const int DirectoryNext = 516;

    /// <summary>Native invalid header HRESULT.</summary>
    private const int InvalidHeader = unchecked((int)0x80030109);

    /// <summary>Native invalid table HRESULT.</summary>
    private const int InvalidTable = unchecked((int)0x800300FA);

    /// <summary>Native outer IOException HRESULT.</summary>
    private const int IoError = unchecked((int)0x80131620);

    /// <summary>Malformed header references fail in the native phase with matching final position.</summary>
    /// <param name="offset">The header or FAT field.</param>
    /// <param name="value">The malformed value.</param>
    /// <param name="position">The native final caller stream position.</param>
    /// <param name="innerHResult">The native inner COM HRESULT.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(DirectoryStart, 2, 1536L, InvalidHeader)]
    [Arguments(FatStart, 2, 1536L, InvalidHeader)]
    [Arguments(DirectoryNext, 2, 1024L, InvalidTable)]
    [Arguments(DirectoryStart, -1, 512L, InvalidHeader)]
    [Arguments(DirectoryStart, -2, 512L, InvalidHeader)]
    [Arguments(DirectoryStart, -3, 512L, InvalidHeader)]
    [Arguments(DirectoryStart, -4, 512L, InvalidHeader)]
    [Arguments(DirectoryStart, 0, 1024L, InvalidTable)]
    [Arguments(FatCount, 0, 512L, InvalidHeader)]
    [Arguments(DirectoryNext, -1, 1024L, InvalidTable)]
    [Arguments(DirectoryNext, -3, 1024L, InvalidTable)]
    [Arguments(DirectoryNext, -4, 1024L, InvalidTable)]
    [Arguments(DirectoryNext, 0, 1024L, InvalidTable)]
    [Arguments(DirectoryNext, 1, 1024L, InvalidTable)]
    public async Task MalformedReferencesMatchNativeErrorsAndPosition(int offset, int value, long position, int innerHResult)
    {
        var bytes = NativeFixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), value);
        await using var stream = new MemoryStream(bytes, writable: false);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<IOException>();
        await Assert.That(exception!.Message).IsEqualTo("Cannot create package on stream.");
        await Assert.That(exception.HResult).IsEqualTo(IoError);
        await Assert.That(exception.InnerException).IsTypeOf<COMException>();
        await Assert.That(exception.InnerException!.HResult).IsEqualTo(innerHResult);
        await Assert.That(exception.InnerException.Message).IsEqualTo("Compound File API failure.");
        await Assert.That(stream.Position).IsEqualTo(position);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Native first-sector prevalidation leaves the stream at its attempted read position.</summary>
    /// <param name="length">The truncated compound length.</param>
    /// <param name="position">The native final position.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(512, 1024L)]
    [Arguments(1024, 1024L)]
    [Arguments(1535, 1535L)]
    public async Task TruncatedReferencesMatchNativePosition(int length, long position)
    {
        await using var stream = new MemoryStream(NativeFixture()[..length], writable: false);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<IOException>();
        await Assert.That(exception!.HResult).IsEqualTo(IoError);
        await Assert.That(exception.InnerException).IsTypeOf<COMException>();
        await Assert.That(exception.InnerException!.HResult).IsEqualTo(InvalidHeader);
        await Assert.That(stream.Position).IsEqualTo(position);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Native detection ignores the FAT sector's own allocation entry.</summary>
    /// <param name="value">The unused self entry value.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(-2)]
    [Arguments(-3)]
    [Arguments(-4)]
    [Arguments(0)]
    [Arguments(1)]
    public async Task FatSelfEntryDoesNotPreventDetection(int value)
    {
        const int fatSelfOffset = 512;
        const long finalPosition = 1536;
        var bytes = NativeFixture();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(fatSelfOffset), value);
        await using var stream = new MemoryStream(bytes, writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
        await Assert.That(stream.Position).IsEqualTo(finalPosition);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Later Length failures before the second header retain the native compound-open wrapper.</summary>
    /// <param name="callback">The first failing Length callback.</param>
    /// <param name="kind">The injected exception category.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(2, 0)]
    [Arguments(2, 1)]
    [Arguments(2, 2)]
    [Arguments(3, 0)]
    [Arguments(3, 1)]
    [Arguments(3, 2)]
    public async Task LaterLengthFailuresMatchNativePhaseAndPosition(int callback, int kind)
    {
        const int nativePosition = 512;
        await using var stream = new LaterLengthStream(NativeFixture(), callback, kind);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<IOException>();
        await Assert.That(exception!.Message).IsEqualTo("Cannot create package on stream.");
        await Assert.That(exception.HResult).IsEqualTo(IoError);
        await Assert.That(exception.InnerException).IsTypeOf<COMException>();
        await Assert.That(exception.InnerException!.HResult).IsEqualTo(stream.CallbackFailure.HResult);
        await Assert.That(exception.InnerException.Message).IsEqualTo("Compound File API failure.");
        await Assert.That(stream.Position).IsEqualTo(nativePosition);
        await Assert.That(stream.LengthReads).IsEqualTo(callback);
        await Assert.That(stream.ReadCalls).IsEqualTo(1);
        await Assert.That(stream.SeekCalls).IsEqualTo(1);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Post-open Length failures are translated directly before eager metadata initialization.</summary>
    /// <param name="metadata">Whether a second directory sector and DataSpaces storage exist.</param>
    /// <param name="callback">The first failing Length callback.</param>
    /// <param name="kind">The injected exception category.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false, 4, 0)]
    [Arguments(false, 4, 1)]
    [Arguments(false, 4, 2)]
    [Arguments(false, 5, 0)]
    [Arguments(false, 5, 1)]
    [Arguments(false, 5, 2)]
    [Arguments(true, 4, 0)]
    [Arguments(true, 4, 1)]
    [Arguments(true, 4, 2)]
    [Arguments(true, 5, 0)]
    [Arguments(true, 5, 1)]
    [Arguments(true, 5, 2)]
    public async Task PostOpenLengthFailuresAreDirectBeforeMetadata(bool metadata, int callback, int kind)
    {
        const long nativePosition = 1536;
        const int nativeReads = 4;
        Exception expected = kind switch
        {
            0 => new InvalidOperationException(),
            1 => new IOException(),
            _ => new NotSupportedException(),
        };
        await using var stream = new LaterLengthStream(LengthFixture(metadata), callback, kind);
        Exception? actual = null;
        try
        {
            _ = EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream);
        }
        catch (Exception exception)
        {
            actual = exception;
        }

        await Assert.That(actual).IsNotNull();
        await Assert.That(actual!.GetType()).IsEqualTo(expected.GetType());
        await Assert.That(actual.HResult).IsEqualTo(expected.HResult);
        await Assert.That(actual.Message).IsEqualTo(expected.Message);
        await Assert.That(actual.InnerException).IsNull();
        await Assert.That(stream.Position).IsEqualTo(nativePosition);
        await Assert.That(stream.LengthReads).IsEqualTo(callback);
        await Assert.That(stream.ReadCalls).IsEqualTo(nativeReads);
        await Assert.That(stream.SeekCalls).IsEqualTo(nativeReads);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Successful marker-only probes never query Length a sixth time.</summary>
    /// <param name="metadata">Whether a second directory sector and DataSpaces storage exist.</param>
    /// <param name="position">The native final stream position.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false, 1536L)]
    [Arguments(true, 2048L)]
    public async Task SixthLengthFailureIsNeverReached(bool metadata, long position)
    {
        const int failAt = 6;
        const int nativeLengthCallbacks = 5;
        await using var stream = new LaterLengthStream(LengthFixture(metadata), failAt, 0);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
        await Assert.That(stream.LengthReads).IsEqualTo(nativeLengthCallbacks);
        await Assert.That(stream.Position).IsEqualTo(position);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Builds an independent native fixture for Length phase verification.</summary>
    /// <param name="metadata">Whether to include a second directory and DataSpaces storage.</param>
    /// <returns>The independent native compound bytes.</returns>
    private static byte[] LengthFixture(bool metadata)
    {
        if (!metadata)
        {
            return NativeFixture();
        }

        const int typeOffset = 66;
        const byte storageType = 1;
        var bytes = EncryptedPackageEnvelopeMetadataNameTests.NativeFixture(transform: false);
        var offset = bytes.AsSpan().IndexOf(System.Text.Encoding.Unicode.GetBytes("Unused\0"));
        bytes[offset + typeOffset] = storageType;
        return bytes;
    }

    /// <summary>Decodes the independent native Windows OLE fixture documented in the validation oracle.</summary>
    /// <returns>The 1536-byte native root-marker compound file.</returns>
    private static byte[] NativeFixture()
    {
        const string encoded = """
            H4sIAAAAAAACCrtwXvDBwo1SDxnQgB0DM8O//5wMbEhijFAMBgIMQPn//0FMGA0C/0fBkAJ/gfjfaDCMWBDEkA+EJQwKDK4MeUC6iKGSgRQgxsAKz/OMhBQrq3tz5t1lRC4vQLYmg20tANqeypDCEMCQCBTJBpLpQD4hoMTAxMiEVO4Q42Zk+0OB9hcB7ckB2gexnzQgAiwRYXYzE/A3nEYCzgwZDJlA20m1FwZ4gP5Hjk9S/Q8AoqkfXgAGAAA=
            """;
        using var compressed = new MemoryStream(Convert.FromBase64String(encoded), writable: false);
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        using var decoded = new MemoryStream();
        gzip.CopyTo(decoded);
        return decoded.ToArray();
    }

    /// <summary>Injects a custom Length failure only after the selected callback.</summary>
    /// <param name="bytes">The independent native compound fixture.</param>
    /// <param name="failAt">The first failing Length callback.</param>
    /// <param name="kind">The injected exception category.</param>
    private sealed class LaterLengthStream(byte[] bytes, int failAt, int kind) : MemoryStream(bytes, writable: false)
    {
        /// <summary>Gets the selected custom callback failure.</summary>
        public Exception CallbackFailure { get; } = CreateFailure(kind);

        /// <summary>Gets the number of Length callbacks.</summary>
        public int LengthReads { get; private set; }

        /// <summary>Gets the number of Read callbacks.</summary>
        public int ReadCalls { get; private set; }

        /// <summary>Gets the number of Seek callbacks.</summary>
        public int SeekCalls { get; private set; }

        /// <inheritdoc/>
        public override long Length
        {
            get
            {
                LengthReads++;
                return LengthReads >= failAt ? throw CallbackFailure : base.Length;
            }
        }

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count)
        {
            ReadCalls++;
            return base.Read(buffer, offset, count);
        }

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin loc)
        {
            SeekCalls++;
            return base.Seek(offset, loc);
        }

        /// <summary>Creates a selected custom callback exception.</summary>
        /// <param name="category">The injected exception category.</param>
        /// <returns>The custom callback exception.</returns>
        private static Exception CreateFailure(int category)
        {
            const int unsupported = 2;
            const string sentinel = "native Length callback sentinel";
            return category switch
            {
                0 => new InvalidOperationException(sentinel),
                1 => new IOException(sentinel),
                unsupported => new NotSupportedException(sentinel),
                _ => throw new ArgumentOutOfRangeException(nameof(category)),
            };
        }
    }
}
