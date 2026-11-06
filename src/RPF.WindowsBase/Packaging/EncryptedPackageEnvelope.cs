// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace System.IO.Packaging;

/// <summary>Provides structural detection of encrypted package envelopes.</summary>
/// <remarks>Opening, creating, and decrypting envelopes are not yet implemented.</remarks>
[SuppressMessage("Design", "RCS1225:Make class sealed", Justification = "WPF exposes this type as a nonsealed class.")]
[SuppressMessage("Style", "SST2451", Justification = "WPF exposes a nonstatic envelope created by factories that remain to be implemented.")]
public class EncryptedPackageEnvelope
{
    /// <summary>The root stream name used by encrypted package envelopes.</summary>
    private const string EncryptedPackageName = "EncryptedPackage";

    /// <summary>The structured-storage error for a corrupt compound file.</summary>
    private const int CompoundFileFailure = unchecked((int)0x80030109);

    /// <summary>Initializes a new instance of the <see cref="EncryptedPackageEnvelope"/> class.</summary>
    private EncryptedPackageEnvelope()
    {
    }

    /// <summary>Determines whether a file contains the encrypted-package root stream.</summary>
    /// <param name="fileName">The file to inspect.</param>
    /// <returns>Whether the file is a compound file with an encrypted-package stream.</returns>
    public static bool IsEncryptedPackageEnvelope(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentException.ThrowIfNullOrEmpty(fileName, nameof(Path));
        using var stream = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Probe(stream, CompoundFileMessages.ContainerCanNotOpen);
    }

    /// <summary>Determines whether a stream contains the encrypted-package root stream.</summary>
    /// <param name="stream">The readable, seekable stream to inspect.</param>
    /// <returns>Whether the stream is a compound file with an encrypted-package stream.</returns>
    /// <remarks>The caller retains ownership of the stream.</remarks>
    public static bool IsEncryptedPackageEnvelope(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead)
        {
            throw new ArgumentException(CompoundFileMessages.CanNotCreateStorageRootOnNonReadableStream);
        }

        if (!stream.CanSeek)
        {
            throw new NotSupportedException("Streams for exposure as ILockBytes must be seekable.");
        }

        return Probe(stream, CompoundFileMessages.UnableToCreateOnStream);
    }

    /// <summary>Reads the storage header and, when present, inspects its root directory.</summary>
    /// <param name="stream">The caller-owned stream.</param>
    /// <param name="errorMessage">The WPF file or stream failure message.</param>
    /// <returns>Whether the root contains the marker stream.</returns>
    private static bool Probe(Stream stream, string errorMessage)
    {
        using var input = new CallbackStream(stream);
        try
        {
            var length = ReadLength(input);
            _ = input.Seek(0, SeekOrigin.Begin);
            Span<byte> header = stackalloc byte[CompoundFileConstants.HeaderSize];
            var count = input.Read(header);
            if (count != header.Length || BinaryPrimitives.ReadUInt64LittleEndian(header) != CompoundFileConstants.Signature)
            {
                return false;
            }

            ValidateInitialSectors(input, header, length, errorMessage);
            _ = input.Length;
            var storageLength = input.Length;
            _ = input.Seek(0, SeekOrigin.Begin);
            count = input.Read(header);
            if (count != header.Length || BinaryPrimitives.ReadUInt64LittleEndian(header) != CompoundFileConstants.Signature)
            {
                return false;
            }

            using var probe = OpenProbe(input, header, storageLength, errorMessage);
            ValidateDataSpaces(input, probe);
            return probe.HasRootStream(EncryptedPackageName);
        }
        catch (Exception exception) when (ReferenceEquals(exception, input.CallbackFailure))
        {
            throw CreateStorageException(errorMessage, exception.HResult);
        }
    }

    /// <summary>Reads a metadata-phase length callback with WPF's direct HRESULT translation.</summary>
    /// <param name="input">The caller stream adapter.</param>
    private static void ReadMetadataLength(CallbackStream input)
    {
        try
        {
            _ = input.Length;
        }
        catch (Exception exception) when (ReferenceEquals(exception, input.CallbackFailure))
        {
            var translated = Marshal.GetExceptionForHR(exception.HResult, new(-1));
            if (translated is not null)
            {
                input.MetadataFailure = translated;
                throw translated;
            }

            throw;
        }
    }

    /// <summary>Reads the stream length using WPF's retry on a failed callback.</summary>
    /// <param name="input">The caller stream adapter.</param>
    /// <returns>The stream length.</returns>
    private static long ReadLength(CallbackStream input)
    {
        try
        {
            return input.Length;
        }
        catch (Exception exception) when (ReferenceEquals(exception, input.CallbackFailure))
        {
            _ = input.Length;
            throw;
        }
    }

    /// <summary>Checks header sector references before reopening the compound storage.</summary>
    /// <param name="input">The caller stream adapter.</param>
    /// <param name="header">The initial compound-file header.</param>
    /// <param name="length">The caller stream length.</param>
    /// <param name="errorMessage">The WPF file or stream failure message.</param>
    private static void ValidateInitialSectors(CallbackStream input, ReadOnlySpan<byte> header, long length, string errorMessage)
    {
        var shift = BinaryPrimitives.ReadUInt16LittleEndian(header[CompoundFileLayoutOffsets.SectorShift..]);
        if (shift is not (CompoundFileConstants.Shift512 or CompoundFileConstants.Shift4096))
        {
            throw CreateStorageException(errorMessage, CompoundFileFailure);
        }

        var fatCount = BinaryPrimitives.ReadUInt32LittleEndian(header[CompoundFileLayoutOffsets.FatSectorCount..]);
        var directory = BinaryPrimitives.ReadInt32LittleEndian(header[CompoundFileLayoutOffsets.FirstDirectorySector..]);
        if (fatCount == 0 || directory < 0)
        {
            throw CreateStorageException(errorMessage, CompoundFileFailure);
        }

        var headerFatCount = (int)Math.Min(fatCount, CompoundFileConstants.HeaderDifatEntries);
        for (var index = 0; index < headerFatCount; index++)
        {
            if (BinaryPrimitives.ReadInt32LittleEndian(header[(CompoundFileLayoutOffsets.HeaderDifat + (index * sizeof(int)))..]) < 0)
            {
                throw CreateStorageException(errorMessage, CompoundFileFailure);
            }
        }

        var sectorSize = 1 << shift;
        ValidateSectorAvailable(input, directory, sectorSize, length, errorMessage);
        for (var index = 0; index < headerFatCount; index++)
        {
            var sector = BinaryPrimitives.ReadInt32LittleEndian(header[(CompoundFileLayoutOffsets.HeaderDifat + (index * sizeof(int)))..]);
            ValidateSectorAvailable(input, sector, sectorSize, length, errorMessage);
        }

        ValidateInitialMiniFat(input, header, sectorSize, length, errorMessage);
    }

    /// <summary>Checks the header's initial mini allocation sector.</summary>
    /// <param name="input">The caller stream adapter.</param>
    /// <param name="header">The initial compound-file header.</param>
    /// <param name="sectorSize">The compound sector size.</param>
    /// <param name="length">The caller stream length.</param>
    /// <param name="errorMessage">The WPF file or stream failure message.</param>
    private static void ValidateInitialMiniFat(CallbackStream input, ReadOnlySpan<byte> header, int sectorSize, long length, string errorMessage)
    {
        var miniFatCount = BinaryPrimitives.ReadUInt32LittleEndian(header[CompoundFileLayoutOffsets.MiniFatSectorCount..]);
        var miniFat = BinaryPrimitives.ReadInt32LittleEndian(header[CompoundFileLayoutOffsets.FirstMiniFatSector..]);
        if ((miniFatCount == 0) != (miniFat < 0)
            || (miniFatCount == 0 && miniFat < CompoundFileConstants.EndOfChain)
            || (miniFatCount != 0 && (((long)miniFat + 1) * sectorSize) + sectorSize > int.MaxValue))
        {
            throw CreateStorageException(errorMessage, CompoundFileFailure);
        }

        if (miniFatCount == 0)
        {
            return;
        }

        ValidateSectorAvailable(input, miniFat, sectorSize, length, errorMessage);
    }

    /// <summary>Performs WPF's initial read when a referenced sector is truncated.</summary>
    /// <param name="input">The caller stream adapter.</param>
    /// <param name="sector">The zero-based sector number.</param>
    /// <param name="sectorSize">The sector size in bytes.</param>
    /// <param name="length">The caller stream length.</param>
    /// <param name="errorMessage">The WPF file or stream failure message.</param>
    private static void ValidateSectorAvailable(CallbackStream input, int sector, int sectorSize, long length, string errorMessage)
    {
        var offset = ((long)sector + 1) * sectorSize;
        if (sector < 0 || offset + sectorSize <= length)
        {
            return;
        }

        _ = input.Seek(offset, SeekOrigin.Begin);
        Span<byte> buffer = stackalloc byte[CompoundFileConstants.MaxSectorSize];
        _ = input.Read(buffer[..sectorSize]);
        throw CreateStorageException(errorMessage, CompoundFileFailure);
    }

    /// <summary>Opens the compound root while translating structured-storage failures.</summary>
    /// <param name="input">The nonowning caller stream adapter.</param>
    /// <param name="header">The second complete compound-file header read.</param>
    /// <param name="length">The length read during native storage initialization.</param>
    /// <param name="errorMessage">The WPF file or stream failure message.</param>
    /// <returns>The probe session, owned by the caller.</returns>
    private static EncryptedPackageProbeReader.ProbeSession OpenProbe(CallbackStream input, ReadOnlySpan<byte> header, long length, string errorMessage)
    {
        try
        {
            return EncryptedPackageProbeReader.Open(input, header, length, () =>
            {
                ReadMetadataLength(input);
                ReadMetadataLength(input);
            });
        }
        catch (InvalidDataException exception) when (!ReferenceEquals(exception, input.CallbackFailure) && !ReferenceEquals(exception, input.MetadataFailure))
        {
            throw CreateDataSpaceException();
        }
        catch (IOException exception) when (!ReferenceEquals(exception, input.CallbackFailure) && !ReferenceEquals(exception, input.MetadataFailure))
        {
            var errorCode = exception.HResult == unchecked((int)0x800300FA) ? exception.HResult : CompoundFileFailure;
            throw CreateStorageException(errorMessage, errorCode);
        }
    }

    /// <summary>Validates metadata while preserving WPF's callback exception translation.</summary>
    /// <param name="input">The nonowning caller stream adapter.</param>
    /// <param name="probe">The opened compound-file probe.</param>
    private static void ValidateDataSpaces(CallbackStream input, EncryptedPackageProbeReader.ProbeSession probe)
    {
        try
        {
            probe.ValidateDataSpaces();
        }
        catch (Exception exception) when (ReferenceEquals(exception, input.CallbackFailure))
        {
            var translated = Marshal.GetExceptionForHR(exception.HResult, new(-1));
            if (translated is not null)
            {
                throw translated;
            }

            throw;
        }
    }

    /// <summary>Creates the structured-storage exception shape exposed by WPF.</summary>
    /// <param name="message">The outer failure message.</param>
    /// <param name="errorCode">The structured-storage or callback HRESULT.</param>
    /// <returns>The translated I/O exception.</returns>
    [SuppressMessage("Usage", "CA2201:Do not raise reserved exception types", Justification = "WPF exposes a COMException with the structured-storage HRESULT as the inner exception.")]
    private static IOException CreateStorageException(string message, int errorCode) =>
        new(message, new COMException("Compound File API failure.", errorCode));

    /// <summary>Creates the WPF error for a failed data-space storage lookup.</summary>
    /// <returns>The translated I/O exception.</returns>
    [SuppressMessage("Usage", "CA2201:Do not raise reserved exception types", Justification = "WPF exposes the native IStorage COMException as the inner exception.")]
    private static IOException CreateDataSpaceException() =>
        new("Cannot open data storage.", new COMException("Failed call to IStorage::OpenStorage.", CompoundFileFailure));

    /// <summary>Translates caller stream callbacks without taking ownership of their stream.</summary>
    /// <param name="inner">The caller-owned stream.</param>
    private sealed class CallbackStream(Stream inner) : Stream
    {
        /// <inheritdoc />
        public override bool CanRead => inner.CanRead;

        /// <inheritdoc />
        public override bool CanSeek => inner.CanSeek;

        /// <inheritdoc />
        public override bool CanWrite => false;

        /// <inheritdoc />
        public override long Length => Invoke(() => inner.Length);

        /// <inheritdoc />
        public override long Position
        {
            get => Invoke(() => inner.Position);
            set => _ = Seek(value, SeekOrigin.Begin);
        }

        /// <summary>Gets the most recent exception thrown by the caller's stream.</summary>
        internal Exception? CallbackFailure { get; private set; }

        /// <summary>Gets or sets a translated exception raised during metadata initialization.</summary>
        internal Exception? MetadataFailure { get; set; }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count) => Invoke(() => inner.Read(buffer, offset, count));

        /// <inheritdoc />
        public override int Read(Span<byte> buffer)
        {
            var rented = ArrayPool<byte>.Shared.Rent(buffer.Length);
            try
            {
                var count = inner.Read(rented, 0, buffer.Length);
                rented.AsSpan(0, count).CopyTo(buffer);
                return count;
            }
            catch (Exception exception) when (IsCallbackFailure(exception))
            {
                CallbackFailure = exception;
                throw;
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }

        /// <inheritdoc />
        public override long Seek(long offset, SeekOrigin origin) => Invoke(() => inner.Seek(offset, origin));

        /// <inheritdoc />
        public override void Flush() => throw new NotSupportedException();

        /// <inheritdoc />
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <summary>Leaves fatal runtime failures outside the callback translation boundary.</summary>
        /// <param name="exception">The callback failure.</param>
        /// <returns>Whether the exception can be translated.</returns>
        private static bool IsCallbackFailure(Exception exception) =>
            exception is not (OutOfMemoryException or StackOverflowException or AccessViolationException);

        /// <summary>Translates an exception from a caller-provided stream operation.</summary>
        /// <typeparam name="T">The operation's result type.</typeparam>
        /// <param name="operation">The caller stream operation.</param>
        /// <returns>The operation result.</returns>
        private T Invoke<T>(Func<T> operation)
        {
            try
            {
                return operation();
            }
            catch (Exception exception) when (IsCallbackFailure(exception))
            {
                CallbackFailure = exception;
                throw;
            }
        }
    }
}
