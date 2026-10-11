// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Security.RightsManagement;
using MS.Internal.IO.Packaging.CompoundFile;
using MS.Internal.WindowsBase;

namespace System.IO.Packaging;

/// <summary>Detects encrypted package envelopes and provides access to their compound storage.</summary>
/// <remarks>The encrypted payload requires rights-management support.</remarks>
[SuppressMessage("Design", "RCS1225:Make class sealed", Justification = "WPF exposes this type as a nonsealed class.")]
public class EncryptedPackageEnvelope : IDisposable
{
    /// <summary>The root stream name used by encrypted package envelopes.</summary>
    internal const string EncryptedPackageName = "EncryptedPackage";

    /// <summary>The structured-storage error for a corrupt compound file.</summary>
    internal const int CompoundFileFailure = unchecked((int)0x80030109);

    /// <summary>The structured-storage error for a file that is not a compound document.</summary>
    private const int NotCompoundFile = unchecked((int)0x80030050);

    /// <summary>The Linux error code reported when an advisory file lock would block.</summary>
    private const int LinuxLockWouldBlock = 11;

    /// <summary>The macOS error code reported when an advisory file lock would block.</summary>
    private const int MacOSLockWouldBlock = 35;

    /// <summary>The rights metadata bound to the mapped transform instance.</summary>
    private readonly RightsManagementInformation _rightsManagementInformation;

    /// <summary>The backing compound file.</summary>
    private CompoundFileContainer? _container;

    /// <summary>Whether the envelope has been disposed.</summary>
    private bool _disposed;

    /// <summary>The lazily opened OLE package metadata.</summary>
    private StorageBasedPackageProperties? _packageProperties;

    /// <summary>The package opened over the transformed envelope stream.</summary>
    private Package? _package;

    /// <summary>The transformed stream owned by the envelope.</summary>
    private Stream? _packageStream;

    /// <summary>Initializes a new instance of the <see cref="EncryptedPackageEnvelope"/> class.</summary>
    /// <param name="container">The backing compound file.</param>
    /// <param name="transform">The mapped rights-management transform instance.</param>
    private EncryptedPackageEnvelope(CompoundFileContainer container, EncryptedPackageDataSpaceReader.TransformDefinition transform)
    {
        _container = container;
        _rightsManagementInformation = new(container, transform);
    }

    /// <summary>Gets the access with which the envelope was opened.</summary>
    public FileAccess FileOpenAccess => GetContainer().OpenAccess;

    /// <summary>Gets the root storage for accessing the streams outside the encrypted package.</summary>
    public StorageInfo StorageInfo => GetContainer().Root;

    /// <summary>Gets the package metadata stored outside the encrypted payload.</summary>
    /// <remarks>
    /// RPF preserves opaque property-stream bytes by appending replacement sections. The resulting stream image is limited to 16 MiB;
    /// an append that would exceed that limit rewrites the stream with the sections the descriptors refer to, and a stream whose sections alone
    /// exceed it throws <see cref="NotSupportedException"/>, as does adding a missing standard section to an existing property stream.
    /// For tested Windows-origin property sets, string writes support code pages 437, 850, 932, 936, 949, 950, 1200, 1250–1258, 9999, 28591, 65000 and 65001.
    /// The code page that converts between ANSI and UTF-16 is the system ANSI code page on Windows and code page 1252 on Linux and macOS.
    /// Strings fall back to UTF-8 when an ANSI round trip changes the string. Reading other ANSI code pages remains partial.
    /// CP1200 strings store that byte sequence transcoded through the ANSI code page into UTF-16LE. Existing CP1200 strings requiring
    /// best-fit conversion are converted through the system on Windows and through the code page tables of the runtime on other systems;
    /// characters without a best fit, surrogates and strings containing malformed serialized values throw <see cref="NotSupportedException"/>.
    /// </remarks>
    public PackageProperties PackageProperties
    {
        get
        {
            var container = GetContainer();
            return _packageProperties ??= new(container);
        }
    }

    /// <summary>Gets the rights-management metadata of the encrypted package.</summary>
    public RightsManagementInformation RightsManagementInformation
    {
        get
        {
            _ = GetContainer();
            return _rightsManagementInformation;
        }
    }

    /// <summary>Opens an existing envelope for exclusive read and write access.</summary>
    /// <param name="envelopeFileName">The path to the envelope.</param>
    /// <returns>The opened envelope.</returns>
    public static EncryptedPackageEnvelope Open(string envelopeFileName) => Open(envelopeFileName, FileAccess.ReadWrite, FileShare.None);

    /// <summary>Opens an existing envelope for exclusive access.</summary>
    /// <param name="envelopeFileName">The path to the envelope.</param>
    /// <param name="access">The requested file access.</param>
    /// <returns>The opened envelope.</returns>
    public static EncryptedPackageEnvelope Open(string envelopeFileName, FileAccess access) => Open(envelopeFileName, access, FileShare.None);

    /// <summary>Opens an existing envelope with the specified file access and sharing.</summary>
    /// <param name="envelopeFileName">The path to the envelope.</param>
    /// <param name="access">The requested file access.</param>
    /// <param name="sharing">The requested file sharing.</param>
    /// <returns>The opened envelope.</returns>
    public static EncryptedPackageEnvelope Open(string envelopeFileName, FileAccess access, FileShare sharing)
    {
        ArgumentNullException.ThrowIfNull(envelopeFileName);
        ThrowIfEmptyPath(envelopeFileName);
        var readOnly = CompoundFileContainerFactory.ResolveReadOnly(access);
        CompoundFileContainerFactory.ValidateShare(sharing);
        if (sharing != FileShare.None && (!readOnly || sharing != FileShare.Read))
        {
            throw new ArgumentException(CompoundFileMessages.StorageFlagsUnsupported, CreateStorageFailure(unchecked((int)0x800300FF)));
        }

        var path = Path.GetFullPath(envelopeFileName);
        var file = OpenEnvelopeFile(path, FileMode.Open, readOnly ? FileAccess.Read : FileAccess.ReadWrite, sharing);
        try
        {
            return OpenEnvelope(file, readOnly, path, sharing);
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    /// <summary>Opens an envelope from a readable, seekable stream.</summary>
    /// <param name="envelopeStream">The stream containing the envelope.</param>
    /// <returns>The opened envelope.</returns>
    /// <remarks>The caller retains ownership of the stream.</remarks>
    public static EncryptedPackageEnvelope Open(Stream envelopeStream)
    {
        ArgumentNullException.ThrowIfNull(envelopeStream);
        ValidateReadable(envelopeStream);
        var readOnly = !envelopeStream.CanWrite;
        ValidateSeekable(envelopeStream);
        return OpenEnvelope(envelopeStream, readOnly, path: null, FileShare.None);
    }

    /// <summary>Creates a new rights-managed envelope in a file.</summary>
    /// <param name="envelopeFileName">The path of the envelope to create.</param>
    /// <param name="publishLicense">The publish license.</param>
    /// <param name="cryptoProvider">The crypto provider.</param>
    /// <returns>The created envelope.</returns>
    public static EncryptedPackageEnvelope Create(string envelopeFileName, PublishLicense publishLicense, CryptoProvider cryptoProvider)
    {
        ArgumentNullException.ThrowIfNull(envelopeFileName);
        ValidateLicenses(publishLicense, cryptoProvider);
        return CreateInFile(envelopeFileName, packageStream: null, publishLicense, cryptoProvider);
    }

    /// <summary>Creates a new rights-managed envelope in a stream.</summary>
    /// <param name="envelopeStream">The writable, seekable stream that receives the envelope.</param>
    /// <param name="publishLicense">The publish license.</param>
    /// <param name="cryptoProvider">The crypto provider.</param>
    /// <returns>The created envelope.</returns>
    public static EncryptedPackageEnvelope Create(Stream envelopeStream, PublishLicense publishLicense, CryptoProvider cryptoProvider)
    {
        ArgumentNullException.ThrowIfNull(envelopeStream);
        ValidateLicenses(publishLicense, cryptoProvider);
        return CreateOnStream(envelopeStream, packageStream: null, publishLicense, cryptoProvider);
    }

    /// <summary>Creates a rights-managed envelope in a file around an existing package.</summary>
    /// <param name="envelopeFileName">The path of the envelope to create.</param>
    /// <param name="packageStream">The stream containing the package to protect.</param>
    /// <param name="publishLicense">The publish license.</param>
    /// <param name="cryptoProvider">The crypto provider.</param>
    /// <returns>The created envelope.</returns>
    public static EncryptedPackageEnvelope CreateFromPackage(string envelopeFileName, Stream packageStream, PublishLicense publishLicense, CryptoProvider cryptoProvider)
    {
        ArgumentNullException.ThrowIfNull(envelopeFileName);
        ArgumentNullException.ThrowIfNull(packageStream);
        ValidateLicenses(publishLicense, cryptoProvider);
        return CreateInFile(envelopeFileName, packageStream, publishLicense, cryptoProvider);
    }

    /// <summary>Creates a rights-managed envelope in a stream around an existing package.</summary>
    /// <param name="envelopeStream">The writable, seekable stream that receives the envelope.</param>
    /// <param name="packageStream">The stream containing the package to protect.</param>
    /// <param name="publishLicense">The publish license.</param>
    /// <param name="cryptoProvider">The crypto provider.</param>
    /// <returns>The created envelope.</returns>
    public static EncryptedPackageEnvelope CreateFromPackage(Stream envelopeStream, Stream packageStream, PublishLicense publishLicense, CryptoProvider cryptoProvider)
    {
        ArgumentNullException.ThrowIfNull(envelopeStream);
        ArgumentNullException.ThrowIfNull(packageStream);
        ValidateLicenses(publishLicense, cryptoProvider);
        return CreateOnStream(envelopeStream, packageStream, publishLicense, cryptoProvider);
    }

    /// <summary>Determines whether a file contains the encrypted-package root stream.</summary>
    /// <param name="fileName">The file to inspect.</param>
    /// <returns>Whether the file is a compound file with an encrypted-package stream.</returns>
    public static bool IsEncryptedPackageEnvelope(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ThrowIfEmptyPath(fileName);
        using var stream = OpenEnvelopeFile(Path.GetFullPath(fileName), FileMode.Open, FileAccess.Read, FileShare.Read);
        return Probe(stream, CompoundFileMessages.ContainerCanNotOpen);
    }

    /// <summary>Determines whether a stream contains the encrypted-package root stream.</summary>
    /// <param name="stream">The readable, seekable stream to inspect.</param>
    /// <returns>Whether the stream is a compound file with an encrypted-package stream.</returns>
    /// <remarks>The caller retains ownership of the stream.</remarks>
    public static bool IsEncryptedPackageEnvelope(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ValidateReadable(stream);
        ValidateSeekable(stream);
        return Probe(stream, CompoundFileMessages.UnableToCreateOnStream);
    }

    /// <summary>Gets the package contained in the encrypted envelope.</summary>
    /// <returns>The package opened over the rights-managed stream.</returns>
    /// <remarks>The envelope owns the returned package. Opening it requires an initialized rights-management transform.</remarks>
    public Package GetPackage()
    {
        var container = GetContainer();
        if (_package is not null)
        {
            return _package;
        }

        if (_packageStream is null)
        {
            var marker = new StreamInfo(container.Root, EncryptedPackageName);
            if (!marker.InternalExists())
            {
                throw new FileFormatException(SR.PackageNotFound);
            }

            _packageStream = OpenPackageStream(marker, container);
        }

        var streamAccess = (_packageStream.CanRead ? FileAccess.Read : 0) | (_packageStream.CanWrite ? FileAccess.Write : 0);
        _package = Package.Open(_packageStream, FileMode.Open, streamAccess & container.OpenAccess);
        return _package;
    }

    /// <summary>Writes pending package and compound-storage changes.</summary>
    public void Flush()
    {
        var container = GetContainer();
        _package?.Flush();
        _packageStream?.Flush();
        container.Flush();
    }

    /// <summary>Closes the envelope and releases its storage.</summary>
    public void Close() => Dispose();

    /// <summary>Closes the envelope and releases its storage.</summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Creates the inner exception exposed by native structured-storage failures.</summary>
    /// <param name="errorCode">The structured-storage HRESULT.</param>
    /// <returns>The native failure.</returns>
    [SuppressMessage("Usage", "CA2201:Do not raise reserved exception types", Justification = "WPF exposes a COMException with the structured-storage HRESULT as the inner exception.")]
    internal static COMException CreateStorageFailure(int errorCode) => new("Compound File API failure.", errorCode);

    /// <summary>Releases the envelope's storage when disposing managed resources.</summary>
    /// <param name="disposing">Whether managed resources should be released.</param>
    protected virtual void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                try
                {
                    _package?.Close();
                }
                finally
                {
                    _package = null;
                    try
                    {
                        _packageStream?.Dispose();
                    }
                    finally
                    {
                        _packageStream = null;
                        try
                        {
                            _packageProperties?.Dispose();
                        }
                        finally
                        {
                            _packageProperties = null;
                            try
                            {
                                _container?.Close();
                            }
                            finally
                            {
                                _container = null;
                            }
                        }
                    }
                }
            }
        }
        finally
        {
            _disposed = true;
        }
    }

    /// <summary>Validates that structured storage can read the input.</summary>
    /// <param name="stream">The caller-owned stream.</param>
    private static void ValidateReadable(Stream stream)
    {
        if (stream.CanRead)
        {
            return;
        }

        throw new ArgumentException(CompoundFileMessages.CanNotCreateStorageRootOnNonReadableStream);
    }

    /// <summary>Rejects an empty envelope path with the WPF message and parameter name.</summary>
    /// <param name="path">The envelope path.</param>
    private static void ThrowIfEmptyPath(string path)
    {
        if (path.Length == 0)
        {
            throw new ArgumentException(SR.StringEmpty, nameof(Path));
        }
    }

    /// <summary>Checks that the licenses of a new envelope are present.</summary>
    /// <param name="publishLicense">The publish license.</param>
    /// <param name="cryptoProvider">The crypto provider.</param>
    private static void ValidateLicenses(PublishLicense publishLicense, CryptoProvider cryptoProvider)
    {
        ArgumentNullException.ThrowIfNull(publishLicense);
        ArgumentNullException.ThrowIfNull(cryptoProvider);
    }

    /// <summary>Creates an envelope in a new file.</summary>
    /// <param name="envelopeFileName">The path of the envelope.</param>
    /// <param name="packageStream">The package to protect, or <see langword="null"/> for an empty package.</param>
    /// <param name="publishLicense">The publish license.</param>
    /// <param name="cryptoProvider">The crypto provider.</param>
    /// <returns>The created envelope.</returns>
    private static EncryptedPackageEnvelope CreateInFile(string envelopeFileName, Stream? packageStream, PublishLicense publishLicense, CryptoProvider cryptoProvider)
    {
        ThrowIfEmptyPath(envelopeFileName);
        var path = Path.GetFullPath(envelopeFileName);
        var file = OpenEnvelopeFile(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        CompoundFileContainer container;
        try
        {
            container = CompoundFileContainerFactory.CreateOnNewFile(file, path, FileShare.None, CompoundFileConstants.Shift512);
        }
        catch
        {
            file.Dispose();
            throw;
        }

        return CreateEnvelope(container, packageStream, publishLicense, cryptoProvider);
    }

    /// <summary>Creates an envelope on a caller-owned stream.</summary>
    /// <param name="envelopeStream">The stream that receives the envelope.</param>
    /// <param name="packageStream">The package to protect, or <see langword="null"/> for an empty package.</param>
    /// <param name="publishLicense">The publish license.</param>
    /// <param name="cryptoProvider">The crypto provider.</param>
    /// <returns>The created envelope.</returns>
    private static EncryptedPackageEnvelope CreateOnStream(Stream envelopeStream, Stream? packageStream, PublishLicense publishLicense, CryptoProvider cryptoProvider)
    {
        // WPF checks readability and writability while attaching the stream and its seekability when it wraps the stream.
        ValidateReadable(envelopeStream);
        if (!envelopeStream.CanWrite)
        {
            throw new ArgumentException(CompoundFileMessages.CanNotCreateContainerOnReadOnlyStream);
        }

        ValidateSeekable(envelopeStream);
        var container = CompoundFileContainerFactory.CreateOnStream(envelopeStream, FileMode.Create);
        if (container.OpenAccess != FileAccess.ReadWrite)
        {
            throw new NotSupportedException(SR.StreamNeedsReadWriteAccess);
        }

        return CreateEnvelope(container, packageStream, publishLicense, cryptoProvider);
    }

    /// <summary>Writes the data spaces and licenses of a new envelope and embeds the package.</summary>
    /// <param name="container">The new container, which the envelope takes over.</param>
    /// <param name="packageStream">The package to protect, or <see langword="null"/> for an empty package.</param>
    /// <param name="publishLicense">The publish license.</param>
    /// <param name="cryptoProvider">The crypto provider.</param>
    /// <returns>The created envelope.</returns>
    private static EncryptedPackageEnvelope CreateEnvelope(CompoundFileContainer container, Stream? packageStream, PublishLicense publishLicense, CryptoProvider cryptoProvider)
    {
        try
        {
            var envelope = new EncryptedPackageEnvelope(container, RightsManagementEnvelopeFormat.CreateDataSpaces(container));
            envelope._rightsManagementInformation.SavePublishLicense(publishLicense);
            envelope._rightsManagementInformation.CryptoProvider = cryptoProvider;
            envelope.EmbedPackage(packageStream);
            return envelope;
        }
        catch
        {
            container.Close();
            throw;
        }
    }

    /// <summary>Validates that structured storage can seek in the input.</summary>
    /// <param name="stream">The caller-owned stream.</param>
    private static void ValidateSeekable(Stream stream)
    {
        if (stream.CanSeek)
        {
            return;
        }

        throw new NotSupportedException("Streams for exposure as ILockBytes must be seekable.");
    }

    /// <summary>Opens the file handle and translates file-system errors to structured-storage errors.</summary>
    /// <param name="path">The full path to the file.</param>
    /// <param name="mode">The file mode.</param>
    /// <param name="access">The requested file access.</param>
    /// <param name="sharing">The requested file sharing.</param>
    /// <returns>The file handle.</returns>
    private static FileStream OpenEnvelopeFile(string path, FileMode mode, FileAccess access, FileShare sharing)
    {
        try
        {
            return new(path, mode, access, sharing);
        }
        catch (FileNotFoundException)
        {
            throw new FileNotFoundException(CompoundFileMessages.ContainerNotFound);
        }
        catch (DirectoryNotFoundException)
        {
            throw CreateStorageException(CompoundFileMessages.ContainerCanNotOpen, unchecked((int)0x80030003));
        }
        catch (UnauthorizedAccessException)
        {
            throw CreateStorageException(CompoundFileMessages.ContainerCanNotOpen, unchecked((int)0x80030005));
        }
        catch (IOException exception)
        {
            var code = exception.HResult is LinuxLockWouldBlock or MacOSLockWouldBlock or unchecked((int)0x80070020)
                ? unchecked((int)0x80030020)
                : exception.HResult;
            throw CreateStorageException(CompoundFileMessages.ContainerCanNotOpen, code);
        }
    }

    /// <summary>Validates the envelope's mapped transform stack and opens its compound storage.</summary>
    /// <param name="stream">The backing stream.</param>
    /// <param name="readOnly">Whether the compound storage is read-only.</param>
    /// <param name="path">The full path of an owned file, or null for a caller's stream.</param>
    /// <param name="sharing">The sharing mode of an owned file.</param>
    /// <returns>The opened envelope.</returns>
    private static EncryptedPackageEnvelope OpenEnvelope(Stream stream, bool readOnly, string? path, FileShare sharing)
    {
        var errorMessage = path is null ? CompoundFileMessages.UnableToCreateOnStream : CompoundFileMessages.ContainerCanNotOpen;
        using var input = new CallbackStream(stream);
        try
        {
            using var probe = ReadProbe(input, errorMessage) ?? throw CreateStorageException(errorMessage, NotCompoundFile);
            ValidateDataSpaces(input, probe);
            if (!probe.HasRootStream(EncryptedPackageName))
            {
                throw new FileFormatException(SR.PackageNotFound);
            }

            var transforms = probe.GetTransforms(EncryptedPackageName);
            var compression = ValidateTransformStack(transforms);
            var rightsTransform = Array.Find(transforms, static transform => string.Equals(
                transform!.Identifier,
                CompoundFileDataSpaces.RightsManagementTransformIdentifier,
                StringComparison.OrdinalIgnoreCase))!;
            var root = LoadStorageTree(stream, probe, errorMessage, out var tables);
            var container = new CompoundFileContainer(tables, ownsStream: path is not null, readOnly, root, path, sharing)
            {
                EnvelopeCompression = compression,
            };
            return new(container, rightsTransform);
        }
        catch (Exception exception) when (ReferenceEquals(exception, input.CallbackFailure))
        {
            throw CreateStorageException(errorMessage, exception.HResult);
        }
    }

    /// <summary>Requires exactly one rights-management transform in the resolved stack.</summary>
    /// <param name="transforms">The resolved transform classes in stack order.</param>
    /// <returns>The compression option of the encrypted stream.</returns>
    private static CompressionOption ValidateTransformStack(EncryptedPackageDataSpaceReader.TransformDefinition?[] transforms)
    {
        var foundRightsManagement = false;
        var compression = CompressionOption.NotCompressed;
        foreach (var transform in transforms)
        {
            // WPF inspects each resolved transform even when an undefined label resolved to null.
            if (!string.Equals(transform!.Identifier, CompoundFileDataSpaces.RightsManagementTransformIdentifier, StringComparison.OrdinalIgnoreCase))
            {
                compression = CompressionOption.Maximum;
                continue;
            }

            if (foundRightsManagement)
            {
                throw new FileFormatException(SR.MultipleRightsManagementEncryptionTransformFound);
            }

            foundRightsManagement = true;
        }

        if (foundRightsManagement)
        {
            return compression;
        }

        throw new FileFormatException(SR.RightsManagementEncryptionTransformNotFound);
    }

    /// <summary>Builds the storage tree using the compound file directory read during validation.</summary>
    /// <param name="stream">The backing stream.</param>
    /// <param name="probe">The validated compound file probe.</param>
    /// <param name="errorMessage">The WPF file or stream failure message.</param>
    /// <param name="tables">The allocation tables bound to the stream.</param>
    /// <returns>The root node.</returns>
    private static CompoundFileNode LoadStorageTree(Stream stream, EncryptedPackageProbeReader.ProbeSession probe, string errorMessage, out CompoundFileTables tables)
    {
        try
        {
            return probe.LoadTree(stream, out tables);
        }
        catch (IOException)
        {
            throw CreateStorageException(errorMessage, CompoundFileFailure);
        }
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
            using var probe = ReadProbe(input, errorMessage);
            if (probe is null)
            {
                return false;
            }

            ValidateDataSpaces(input, probe);
            return probe.HasRootStream(EncryptedPackageName);
        }
        catch (Exception exception) when (ReferenceEquals(exception, input.CallbackFailure))
        {
            throw CreateStorageException(errorMessage, exception.HResult);
        }
    }

    /// <summary>Reads and validates the storage header before opening the compound file probe.</summary>
    /// <param name="input">The nonowning caller stream adapter.</param>
    /// <param name="errorMessage">The WPF file or stream failure message.</param>
    /// <returns>The compound file probe, or null when the stream is not a compound file.</returns>
    private static EncryptedPackageProbeReader.ProbeSession? ReadProbe(CallbackStream input, string errorMessage)
    {
        var length = ReadLength(input);
        _ = input.Seek(0, SeekOrigin.Begin);
        Span<byte> header = stackalloc byte[CompoundFileConstants.HeaderSize];
        if (input.Read(header) != header.Length || BinaryPrimitives.ReadUInt64LittleEndian(header) != CompoundFileConstants.Signature)
        {
            return null;
        }

        ValidateInitialSectors(input, header, length, errorMessage);
        _ = input.Length;
        var storageLength = input.Length;
        _ = input.Seek(0, SeekOrigin.Begin);
        return input.Read(header) != header.Length || BinaryPrimitives.ReadUInt64LittleEndian(header) != CompoundFileConstants.Signature
            ? null
            : OpenProbe(input, header, storageLength, errorMessage);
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
    private static IOException CreateStorageException(string message, int errorCode) =>
        new(message, CreateStorageFailure(errorCode));

    /// <summary>Creates the WPF error for a failed data-space storage lookup.</summary>
    /// <returns>The translated I/O exception.</returns>
    [SuppressMessage("Usage", "CA2201:Do not raise reserved exception types", Justification = "WPF exposes the native IStorage COMException as the inner exception.")]
    private static IOException CreateDataSpaceException() =>
        new("Cannot open data storage.", new COMException("Failed call to IStorage::OpenStorage.", CompoundFileFailure));

    /// <summary>Opens the encrypted package stream and decrypts it with the crypto provider of the rights management information.</summary>
    /// <param name="marker">The stream of the encrypted package.</param>
    /// <param name="container">The container.</param>
    /// <returns>The clear text stream, or the stored stream, which fails, when no crypto provider was set.</returns>
    private Stream OpenPackageStream(StreamInfo marker, CompoundFileContainer container)
    {
        if (_rightsManagementInformation.CryptoProvider is not { } provider)
        {
            return marker.GetStream(FileMode.Open, container.OpenAccess);
        }

        var stream = new RightsManagementEncryptedStream(marker.OpenRaw(container.OpenAccess), provider);
        _rightsManagementInformation.FixedSettings = true;
        return stream;
    }

    /// <summary>Creates the encrypted package stream of a new envelope and the package inside it.</summary>
    /// <param name="packageStream">The package to copy into the envelope, or <see langword="null"/> for an empty package.</param>
    private void EmbedPackage(Stream? packageStream)
    {
        var container = GetContainer();
        _packageStream = new RightsManagementEncryptedStream(new StreamInfo(container.Root, EncryptedPackageName).CreateRaw(), _rightsManagementInformation.CryptoProvider);
        _rightsManagementInformation.FixedSettings = true;
        if (packageStream is not null)
        {
            packageStream.CopyTo(_packageStream);
            _package = Package.Open(_packageStream, FileMode.Open, container.OpenAccess);
            return;
        }

        _package = Package.Open(_packageStream, FileMode.Create, FileAccess.ReadWrite);
        _package.Flush();
        _packageStream.Flush();
    }

    /// <summary>Gets the backing compound file while the envelope is open.</summary>
    /// <returns>The backing compound file.</returns>
    private CompoundFileContainer GetContainer()
    {
        if (_disposed || _container is null)
        {
            throw new ObjectDisposedException(null, SR.EncryptedPackageEnvelopeDisposed);
        }

        return _container;
    }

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
