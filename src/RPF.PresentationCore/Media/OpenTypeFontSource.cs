// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// XPS font deobfuscation follows dotnet/wpf v10.0.13 DeobfuscatingStream.cs,
// licensed to the .NET Foundation under the MIT license.
using System.IO.Packaging;
using System.Threading;
using MS.Internal;

namespace System.Windows.Media;

/// <summary>Loads bounded font snapshots from filesystem URIs, stored package parts and supported application resources.</summary>
/// <remarks>
/// The caller resolves relative locations and removes font-face index fragments first.
/// File URIs follow the operating system's filesystem semantics, including Windows UNC access.
/// HTTP and HTTPS sources are downloaded through the web request helper and FTP sources through the FTP download that serves other FTP resources.
/// A captured XPS origin is checked again at load time, including for deferred loading.
/// </remarks>
internal sealed class OpenTypeFontSource
{
    /// <summary>The stack buffer size used by bounded reads.</summary>
    private const int ReadBufferSize = 4096;

    /// <summary>The mask of the index of a face within a font file; the bits above it select a named instance of a variable font.</summary>
    private const uint CollectionIndexMask = 0xFFFF;

    /// <summary>The number of bits of the index of a face within a font file.</summary>
    private const int InstanceShift = 16;

    /// <summary>The exact XPS MIME type that requests font deobfuscation.</summary>
    private const string ObfuscatedContentType = "application/vnd.ms-package.obfuscated-opentype";

    /// <summary>The seconds that a file must be unchanged before its font data is shared.</summary>
    private const long SettleSeconds = 2;

    /// <summary>The ticks of <see cref="SettleSeconds"/>; a file written within one timestamp granule could be replaced by one of the same size and time.</summary>
    private const long SettleTicks = SettleSeconds * TimeSpan.TicksPerSecond;

    /// <summary>The error reported when font bytes exceed the caller's budget.</summary>
    private const string ByteLimitMessage = "The font source exceeds the configured byte limit.";

    /// <summary>Serializes entry-assembly resource cache misses.</summary>
    private static readonly Lock ApplicationResourceGate = new();

    /// <summary>The maximum source bytes accepted by this request.</summary>
    private readonly int _maximumBytes;

    /// <summary>The XPS package origin captured when the request was created.</summary>
    private readonly Uri? _xpsPackageOrigin;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeFontSource"/> class.</summary>
    /// <param name="sourceUri">The absolute, fragment-free font resource location.</param>
    /// <param name="maximumBytes">The caller's positive source-byte budget.</param>
    internal OpenTypeFontSource(Uri sourceUri, int maximumBytes)
    {
        ArgumentNullException.ThrowIfNull(sourceUri);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);
        if (!sourceUri.IsAbsoluteUri || sourceUri.Fragment.Length != 0)
        {
            throw new ArgumentException("Font sources require an absolute URI without a font-face fragment.", nameof(sourceUri));
        }

        SourceUri = sourceUri;
        _maximumBytes = maximumBytes;
        _xpsPackageOrigin = XpsLoadingContext.ActivePackageUri;
    }

    /// <summary>Gets the resolved resource location.</summary>
    internal Uri SourceUri { get; }

    /// <summary>Gets a value indicating whether family selection rounds variable glyph points before assembly.</summary>
    internal bool RoundInstance { get; init; }

    /// <summary>Gets a value indicating whether the source is a web address that is downloaded.</summary>
    private bool IsWebSource => string.Equals(SourceUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
        || string.Equals(SourceUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
        || IsFtpSource;

    /// <summary>Gets a value indicating whether the source is an FTP address that is downloaded.</summary>
    private bool IsFtpSource => string.Equals(SourceUri.Scheme, Uri.UriSchemeFtp, StringComparison.OrdinalIgnoreCase);

    /// <summary>Snapshots the remaining readable stream bytes within a strict budget.</summary>
    /// <param name="stream">The caller-owned stream, which remains open.</param>
    /// <param name="maximumBytes">The positive maximum number of returned bytes.</param>
    /// <returns>The remaining bytes, independent of the source stream.</returns>
    /// <exception cref="InvalidDataException">The stream contains more bytes than allowed.</exception>
    internal static byte[] ReadBoundedBytes(Stream stream, int maximumBytes)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);
        if (stream.CanSeek && TryReadSizedBytes(stream, maximumBytes) is { } sized)
        {
            return sized;
        }

        using var result = new MemoryStream();
        CopyBoundedBytes(stream, result, maximumBytes);
        return result.ToArray();
    }

    /// <summary>Loads, optionally deobfuscates, and validates an owned font snapshot.</summary>
    /// <param name="faceIndex">The zero-based face index in the source.</param>
    /// <returns>The decoded font bytes and the selected face's validated metrics.</returns>
    /// <exception cref="FileFormatException">The source escapes the captured XPS package.</exception>
    /// <exception cref="FileNotFoundException">The package is not registered or the URI does not name a part.</exception>
    /// <exception cref="InvalidOperationException">The named package part does not exist.</exception>
    /// <exception cref="InvalidDataException">The input exceeds the budget or contains malformed SFNT data.</exception>
    /// <exception cref="NotSupportedException">The scheme, container or cmap is unsupported.</exception>
    internal OpenTypeFontData Load(uint faceIndex = 0)
    {
        ValidateOrigin();

        if (SourceUri.IsFile)
        {
            return LoadFile(faceIndex);
        }

        if (IsWebSource)
        {
            return CreateSnapshot(ReadWebBytes(), faceIndex);
        }

        if (!string.Equals(SourceUri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Font sources support only filesystem URIs and PackageStore-backed pack part URIs.");
        }

        return CreateSnapshot(ReadPackageSnapshot(), faceIndex);
    }

    /// <summary>Reads embedding flags for an initialized package face from the current source bytes.</summary>
    /// <param name="faceIndex">The initialized face's zero-based index.</param>
    /// <returns>The flags, or null when the table does not contain enough data.</returns>
    internal ushort? ReadPackageEmbeddingFlags(uint faceIndex)
    {
        ValidateOrigin();
        var bytes = ReadPackageSnapshot();
        try
        {
            var directoryOffset = OpenTypeFontMetrics.GetFaceDirectoryOffset(bytes, faceIndex & CollectionIndexMask);
            return OpenTypeFontData.ReadPackageEmbeddingFlags(bytes, directoryOffset);
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentOutOfRangeException or NotSupportedException)
        {
            throw new FileFormatException(SourceUri, exception);
        }
    }

    /// <summary>Opens the cached package font bytes or the current font source.</summary>
    /// <returns>A caller-owned stream for the cached or current font bytes.</returns>
    /// <exception cref="FileFormatException">The source escapes the captured XPS package.</exception>
    /// <exception cref="FileNotFoundException">The package is not registered or the URI does not name a part.</exception>
    /// <exception cref="InvalidOperationException">The named package part does not exist.</exception>
    /// <exception cref="InvalidDataException">Cached, buffered or obfuscated bytes exceed the input budget.</exception>
    /// <exception cref="NotSupportedException">The source URI scheme is not supported.</exception>
    internal Stream OpenRead()
    {
        ValidateOrigin();
        if (SourceUri.IsFile)
        {
            return File.OpenRead(SourceUri.LocalPath);
        }

        if (IsWebSource)
        {
            return new MemoryStream(ReadWebBytes());
        }

        if (!string.Equals(SourceUri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Font sources support only filesystem URIs and PackageStore-backed pack part URIs.");
        }

        var cached = GetCachedPackageBytes();
        if (cached is not null)
        {
            return new MemoryStream(cached);
        }

        var package = GetRegisteredPackage();
        if (package is null)
        {
            return OpenTypeApplicationFontResource.Open(SourceUri);
        }

        lock (package)
        {
            cached = GetCachedPackageBytes();
            return cached is null ? OpenPackageRead(package) : new MemoryStream(cached);
        }
    }

    /// <summary>Copies the remaining bytes without relying on the source length.</summary>
    /// <param name="stream">The stream to read.</param>
    /// <param name="result">The empty destination buffer.</param>
    /// <param name="maximumBytes">The positive maximum number of bytes to copy.</param>
    private static void CopyBoundedBytes(Stream stream, MemoryStream result, int maximumBytes)
    {
        Span<byte> buffer = stackalloc byte[ReadBufferSize];
        while (true)
        {
            // One extra byte detects overflow even for nonseekable streams without trusting Length.
            var requested = (int)Math.Min(ReadBufferSize, (long)maximumBytes - result.Length + 1);
            var read = stream.Read(buffer[..requested]);
            if (read == 0)
            {
                return;
            }

            if (read > maximumBytes - result.Length)
            {
                throw new InvalidDataException(ByteLimitMessage);
            }

            result.Write(buffer[..read]);
        }
    }

    /// <summary>Reads the remaining bytes of a seekable stream into an array of the exact size.</summary>
    /// <param name="stream">The seekable stream.</param>
    /// <param name="maximumBytes">The positive maximum number of bytes.</param>
    /// <returns>The bytes, or <see langword="null"/> when the length cannot be trusted or exceeds the maximum, so that the caller reads without it.</returns>
    private static byte[]? TryReadSizedBytes(Stream stream, int maximumBytes)
    {
        var remaining = stream.Length - stream.Position;
        if (remaining is <= 0 or > int.MaxValue || remaining > maximumBytes)
        {
            return null;
        }

        var bytes = new byte[remaining];
        var filled = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
        if (filled < bytes.Length)
        {
            Array.Resize(ref bytes, filled);
            return bytes;
        }

        // A stream that holds more than it reported is read to its end within the budget, as a stream without a length is.
        Span<byte> extra = stackalloc byte[1];
        if (stream.Read(extra) == 0)
        {
            return bytes;
        }

        using var result = new MemoryStream(bytes.Length + ReadBufferSize);
        result.Write(bytes);
        result.Write(extra);
        CopyBoundedBytes(stream, result, maximumBytes);
        return result.ToArray();
    }

    /// <summary>Finds the table directory of a face; an index beyond the faces of the file is reported with the whole requested index.</summary>
    /// <param name="bytes">The font bytes.</param>
    /// <param name="faceIndex">The index of the face in the low 16 bits and the instance in the high 16 bits.</param>
    /// <returns>The offset of the table directory.</returns>
    private static int GetDirectoryOffset(byte[] bytes, uint faceIndex)
    {
        try
        {
            return OpenTypeFontMetrics.GetFaceDirectoryOffset(bytes, faceIndex & CollectionIndexMask);
        }
        catch (ArgumentOutOfRangeException) when (faceIndex > CollectionIndexMask)
        {
            return OpenTypeFontMetrics.GetFaceDirectoryOffset(bytes, faceIndex);
        }
    }

    /// <summary>Loads a font file, sharing the parsed data with every typeface that names the file in the same state.</summary>
    /// <param name="faceIndex">The face index, with the named instance in the high 16 bits.</param>
    /// <returns>The shared or newly parsed data.</returns>
    private OpenTypeFontData LoadFile(uint faceIndex)
    {
        var path = SourceUri.LocalPath;

        // The write time is taken before the file is opened, so that a change after it makes the next load read the file again.
        var lastWrite = File.GetLastWriteTimeUtc(path).Ticks;
        using var handle = File.OpenHandle(path);
        var length = RandomAccess.GetLength(handle);
        if (length <= 0)
        {
            // A file without a reported size (a device or a pipe) is read as a stream and not shared.
            using var stream = new FileStream(handle, FileAccess.Read, 1);
            return CreateSnapshot(ReadBoundedBytes(stream, _maximumBytes), faceIndex);
        }

        if (length > _maximumBytes)
        {
            throw new InvalidDataException(ByteLimitMessage);
        }

        var stamp = new FontFileStamp(lastWrite, length);
        var cache = OpenTypeFontDataCache.Shared;
        var settled = TimeProvider.System.GetUtcNow().UtcTicks - lastWrite >= SettleTicks;
        if (settled && cache.TryGet(path, faceIndex, stamp, out var cached, RoundInstance))
        {
            return cached;
        }

        var bytes = new byte[length];
        var filled = 0;
        while (filled < bytes.Length)
        {
            var read = RandomAccess.Read(handle, bytes.AsSpan(filled), filled);
            if (read == 0)
            {
                break;
            }

            filled += read;
        }

        if (filled < bytes.Length || RandomAccess.Read(handle, stackalloc byte[1], filled) != 0)
        {
            // The file changed size while it was read: the bytes belong to no stamp, so they are used once and not shared.
            using var stream = new FileStream(handle, FileAccess.Read, 1);
            return CreateSnapshot(ReadBoundedBytes(stream, _maximumBytes), faceIndex);
        }

        var data = CreateSnapshot(bytes, faceIndex);
        return settled ? cache.Add(path, faceIndex, stamp, data, RoundInstance) : data;
    }

    /// <summary>Downloads the bytes of a web source within the byte budget.</summary>
    /// <returns>The privately owned font bytes.</returns>
    private byte[] ReadWebBytes()
    {
        if (IsFtpSource)
        {
            using var download = MS.Internal.FtpDownload.Open(SourceUri);
            return ReadBoundedBytes(download, _maximumBytes);
        }

        using var response = WpfWebRequestHelper.CreateRequest(SourceUri).GetResponse();
        using var stream = response.GetResponseStream();
        return ReadBoundedBytes(stream, _maximumBytes);
    }

    /// <summary>Opens a seekable part stream that shares its package's synchronization.</summary>
    /// <param name="package">The registered package that contains the source part.</param>
    /// <returns>The caller-owned font stream.</returns>
    private OpenTypeFontPackageStream OpenPackageRead(Package package)
    {
        var part = GetPackagePart(package);
        var obfuscated = string.Equals(part.ContentType, ObfuscatedContentType, StringComparison.Ordinal);
        var stream = OpenSeekablePartStream(part);
        try
        {
            var length = stream.Length;
            if (obfuscated && length > _maximumBytes)
            {
                throw new InvalidDataException(ByteLimitMessage);
            }

            return new(package, stream, obfuscated ? GetObfuscationKey() : null);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>Opens the package part and buffers it only when seeking requires a copy.</summary>
    /// <param name="part">The package part to open.</param>
    /// <returns>The owned seekable stream.</returns>
    private Stream OpenSeekablePartStream(PackagePart part)
    {
        var stream = part.GetStream(FileMode.Open, FileAccess.Read);
        bool canSeek;
        try
        {
            canSeek = stream.CanSeek;
        }
        catch
        {
            stream.Dispose();
            throw;
        }

        return canSeek ? stream : BufferPackageStream(stream);
    }

    /// <summary>Replaces a nonseekable stream with an independent, expandable buffer.</summary>
    /// <param name="stream">The owned original stream, disposed before returning.</param>
    /// <returns>The buffer positioned at the start of the part.</returns>
    private MemoryStream BufferPackageStream(Stream stream)
    {
        MemoryStream? buffer = null;
        try
        {
            using (stream)
            {
                buffer = new();
                CopyBoundedBytes(stream, buffer, _maximumBytes);
            }

            buffer.Position = 0;
            return buffer;
        }
        catch
        {
            buffer?.Dispose();
            throw;
        }
    }

    /// <summary>Checks the captured XPS package boundary before opening a source.</summary>
    private void ValidateOrigin()
    {
        if (XpsLoadingContext.IsUriAllowedAgainstPackage(_xpsPackageOrigin, SourceUri))
        {
            return;
        }

        throw new FileFormatException("The font URI references a resource outside the originating XPS package.");
    }

    /// <summary>Reads private decoded bytes and warms the package cache on a miss.</summary>
    /// <returns>The privately owned decoded font bytes.</returns>
    private byte[] ReadPackageSnapshot()
    {
        if (IsWebSource)
        {
            return ReadWebBytes();
        }

        var cached = GetCachedPackageBytes();
        if (cached is null)
        {
            var package = GetRegisteredPackage();
            if (package is null)
            {
                return ReadApplicationResourceSnapshot();
            }

            lock (package)
            {
                // A concurrent constructor may have published the bytes while this one waited.
                cached = GetCachedPackageBytes();
                if (cached is null)
                {
                    var bytes = ReadPackagePartBytes(package);
                    OpenTypeFontPackageCache.Add(SourceUri, (byte[])bytes.Clone());
                    return bytes;
                }
            }
        }

        // Streams returned to callers can edit the cache bytes.
        return (byte[])cached.Clone();
    }

    /// <summary>Reads and caches an entry-assembly application font resource.</summary>
    /// <returns>The privately owned font bytes.</returns>
    private byte[] ReadApplicationResourceSnapshot()
    {
        lock (ApplicationResourceGate)
        {
            var cached = GetCachedPackageBytes();
            if (cached is not null)
            {
                return (byte[])cached.Clone();
            }

            using var stream = OpenTypeApplicationFontResource.Open(SourceUri);
            var bytes = ReadBoundedBytes(stream, _maximumBytes);
            OpenTypeFontPackageCache.Add(SourceUri, (byte[])bytes.Clone());
            return bytes;
        }
    }

    /// <summary>Gets the shared decoded package bytes within this source's budget.</summary>
    /// <returns>The shared bytes, or <see langword="null"/> when the cache has no entry.</returns>
    private byte[]? GetCachedPackageBytes()
    {
        var bytes = OpenTypeFontPackageCache.Get(SourceUri);
        if (bytes is not null && bytes.Length > _maximumBytes)
        {
            throw new InvalidDataException(ByteLimitMessage);
        }

        return bytes;
    }

    /// <summary>Reads and decodes an existing part while preserving ownership of its package.</summary>
    /// <param name="package">The registered package that contains the source part.</param>
    /// <returns>The privately owned decoded bytes.</returns>
    private byte[] ReadPackagePartBytes(Package package)
    {
        var part = GetPackagePart(package);
        var obfuscated = string.Equals(part.ContentType, ObfuscatedContentType, StringComparison.Ordinal);
        using var stream = part.GetStream(FileMode.Open, FileAccess.Read);
        var bytes = ReadBoundedBytes(stream, _maximumBytes);
        if (obfuscated)
        {
            OpenTypeFontPackageStream.Deobfuscate(bytes, GetObfuscationKey(), position: 0);
        }

        return bytes;
    }

    /// <summary>Looks up the caller-owned package in the package store.</summary>
    /// <returns>The registered package, or null if none is registered.</returns>
    private Package? GetRegisteredPackage() => PackageStore.GetPackage(PackUriHelper.GetPackageUri(SourceUri));

    /// <summary>Resolves the stored font part without taking ownership of its package.</summary>
    /// <param name="package">The registered package that contains the source part.</param>
    /// <returns>The existing font part.</returns>
    private PackagePart GetPackagePart(Package package)
    {
        var partUri = PackUriHelper.GetPartUri(SourceUri)
            ?? throw new FileNotFoundException("The font pack URI does not name a package part.", SourceUri.AbsoluteUri);
        return package.GetPart(partUri);
    }

    /// <summary>Gets the XPS canonical GUID key from the font part name.</summary>
    /// <returns>The key bytes in canonical hexadecimal order.</returns>
    private byte[] GetObfuscationKey()
    {
        var name = Path.GetFileNameWithoutExtension(SourceUri.GetComponents(UriComponents.Path | UriComponents.KeepDelimiter, UriFormat.UriEscaped));
        if (!name.Contains('-', StringComparison.Ordinal))
        {
            throw new ArgumentException("An obfuscated font part name must contain a dashed GUID.");
        }

        // Guid.ToByteArray has mixed endianness; XPS uses the canonical hexadecimal byte order.
        return Convert.FromHexString(Guid.Parse(name).ToString("N"));
    }

    /// <summary>Combines source bytes with their validated, independent metric data.</summary>
    /// <param name="bytes">The privately owned font bytes.</param>
    /// <param name="faceIndex">The index of the face in the low 16 bits; the high 16 bits are zero for the default instance or one more than the index of a named instance.</param>
    /// <returns>The source snapshot.</returns>
    private OpenTypeFontData CreateSnapshot(byte[] bytes, uint faceIndex)
    {
        var directoryOffset = GetDirectoryOffset(bytes, faceIndex);
        var instance = (int)(faceIndex >> InstanceShift) - 1;
        if (instance >= 0)
        {
            var image = OpenTypeVariationInstancer.CreateInstanceImage(bytes, directoryOffset, instance, RoundInstance, out var coordinates);
            if (image is not null)
            {
                return new(SourceUri, image, OpenTypeFontMetrics.Parse(image), 0, coordinates);
            }

            // Only a real named instance uses the high bits. Otherwise WPF checks the full unsigned index.
            directoryOffset = OpenTypeFontMetrics.GetFaceDirectoryOffset(bytes, faceIndex);
        }

        return new(SourceUri, bytes, OpenTypeFontMetrics.Parse(bytes, directoryOffset), directoryOffset);
    }
}
