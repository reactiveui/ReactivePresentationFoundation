// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// XPS font deobfuscation follows dotnet/wpf v10.0.13 DeobfuscatingStream.cs,
// licensed to the .NET Foundation under the MIT license.
using System.IO.Packaging;
using MS.Internal;

namespace System.Windows.Media;

/// <summary>Loads bounded font snapshots from filesystem URIs and stored package parts.</summary>
/// <remarks>
/// The caller resolves relative locations and removes font-face index fragments first.
/// File URIs follow the operating system's filesystem semantics, including Windows UNC access.
/// HTTP/FTP requests and application-resource discovery are outside this loader's contract.
/// A captured XPS origin is checked again at load time, including for deferred loading.
/// </remarks>
internal sealed class OpenTypeFontSource
{
    /// <summary>The stack buffer size used by bounded reads.</summary>
    private const int ReadBufferSize = 4096;

    /// <summary>The number of leading bytes obfuscated by XPS.</summary>
    private const int ObfuscatedLength = 32;

    /// <summary>The exact XPS MIME type that requests font deobfuscation.</summary>
    private const string ObfuscatedContentType = "application/vnd.ms-package.obfuscated-opentype";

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

    /// <summary>Snapshots the remaining readable stream bytes within a strict budget.</summary>
    /// <param name="stream">The caller-owned stream, which remains open.</param>
    /// <param name="maximumBytes">The positive maximum number of returned bytes.</param>
    /// <returns>The remaining bytes, independent of the source stream.</returns>
    /// <exception cref="InvalidDataException">The stream contains more bytes than allowed.</exception>
    internal static byte[] ReadBoundedBytes(Stream stream, int maximumBytes)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);
        using var result = new MemoryStream();
        Span<byte> buffer = stackalloc byte[ReadBufferSize];
        while (true)
        {
            // One extra byte detects overflow even for nonseekable streams without trusting Length.
            var requested = (int)Math.Min(ReadBufferSize, (long)maximumBytes - result.Length + 1);
            var read = stream.Read(buffer[..requested]);
            if (read == 0)
            {
                return result.ToArray();
            }

            if (read > maximumBytes - result.Length)
            {
                throw new InvalidDataException("The font source exceeds the configured byte limit.");
            }

            result.Write(buffer[..read]);
        }
    }

    /// <summary>Loads, optionally deobfuscates, and validates an owned font snapshot.</summary>
    /// <param name="faceIndex">The zero-based face index in the source.</param>
    /// <returns>The decoded font bytes and the selected face's validated metrics.</returns>
    /// <exception cref="FileFormatException">The source escapes the captured XPS package.</exception>
    /// <exception cref="FileNotFoundException">The package or part is not registered.</exception>
    /// <exception cref="InvalidDataException">The input exceeds the budget or contains malformed SFNT data.</exception>
    /// <exception cref="NotSupportedException">The scheme, container or cmap is unsupported.</exception>
    internal OpenTypeFontData Load(uint faceIndex = 0)
    {
        ValidateOrigin();

        if (SourceUri.IsFile)
        {
            using var file = File.OpenRead(SourceUri.LocalPath);
            return CreateSnapshot(ReadBoundedBytes(file, _maximumBytes), faceIndex);
        }

        if (!string.Equals(SourceUri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Font sources support only filesystem URIs and PackageStore-backed pack part URIs.");
        }

        return LoadPackagePart(faceIndex);
    }

    /// <summary>Opens the current font source without reusing a previously loaded snapshot.</summary>
    /// <returns>A caller-owned read-only stream over the current source bytes.</returns>
    /// <exception cref="FileFormatException">The source escapes the captured XPS package.</exception>
    /// <exception cref="FileNotFoundException">The package or part is not registered.</exception>
    /// <exception cref="InvalidDataException">An obfuscated part exceeds the input budget.</exception>
    /// <exception cref="NotSupportedException">The source URI scheme is not supported.</exception>
    internal Stream OpenRead()
    {
        ValidateOrigin();
        if (SourceUri.IsFile)
        {
            return File.OpenRead(SourceUri.LocalPath);
        }

        if (!string.Equals(SourceUri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Font sources support only filesystem URIs and PackageStore-backed pack part URIs.");
        }

        var part = GetPackagePart();
        var obfuscated = string.Equals(part.ContentType, ObfuscatedContentType, StringComparison.Ordinal);
        var stream = part.GetStream(FileMode.Open, FileAccess.Read);
        if (!obfuscated)
        {
            return stream;
        }

        using (stream)
        {
            var bytes = ReadBoundedBytes(stream, _maximumBytes);
            Deobfuscate(bytes);
            return new MemoryStream(bytes, writable: false);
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

    /// <summary>Loads an existing part while preserving ownership of its package.</summary>
    /// <param name="faceIndex">The zero-based face index in the source.</param>
    /// <returns>The decoded and validated font snapshot.</returns>
    private OpenTypeFontData LoadPackagePart(uint faceIndex)
    {
        var part = GetPackagePart();
        using var stream = part.GetStream(FileMode.Open, FileAccess.Read);
        var bytes = ReadBoundedBytes(stream, _maximumBytes);
        if (string.Equals(part.ContentType, ObfuscatedContentType, StringComparison.Ordinal))
        {
            Deobfuscate(bytes);
        }

        return CreateSnapshot(bytes, faceIndex);
    }

    /// <summary>Resolves the stored font part without taking ownership of its package.</summary>
    /// <returns>The existing font part.</returns>
    private PackagePart GetPackagePart()
    {
        var package = PackageStore.GetPackage(PackUriHelper.GetPackageUri(SourceUri))
            ?? throw new FileNotFoundException("The font package is not registered in PackageStore.", SourceUri.AbsoluteUri);
        var partUri = PackUriHelper.GetPartUri(SourceUri)
            ?? throw new FileNotFoundException("The font pack URI does not name a package part.", SourceUri.AbsoluteUri);
        if (!package.PartExists(partUri))
        {
            throw new FileNotFoundException("The font package part does not exist.", SourceUri.AbsoluteUri);
        }

        return package.GetPart(partUri);
    }

    /// <summary>Applies the XPS canonical GUID key to the leading font bytes.</summary>
    /// <param name="bytes">The privately owned obfuscated bytes to decode in place.</param>
    private void Deobfuscate(Span<byte> bytes)
    {
        var name = Path.GetFileNameWithoutExtension(SourceUri.GetComponents(UriComponents.Path | UriComponents.KeepDelimiter, UriFormat.UriEscaped));
        if (!name.Contains('-', StringComparison.Ordinal))
        {
            throw new ArgumentException("An obfuscated font part name must contain a dashed GUID.");
        }

        // Guid.ToByteArray has mixed endianness; XPS uses the canonical hexadecimal byte order.
        var key = Convert.FromHexString(Guid.Parse(name).ToString("N"));
        var count = Math.Min(bytes.Length, ObfuscatedLength);
        for (var i = 0; i < count; i++)
        {
            bytes[i] ^= key[key.Length - 1 - (i % key.Length)];
        }
    }

    /// <summary>Combines source bytes with their validated, independent metric data.</summary>
    /// <param name="bytes">The privately owned font bytes.</param>
    /// <param name="faceIndex">The zero-based face index in the source.</param>
    /// <returns>The source snapshot.</returns>
    private OpenTypeFontData CreateSnapshot(byte[] bytes, uint faceIndex)
    {
        var directoryOffset = OpenTypeFontMetrics.GetFaceDirectoryOffset(bytes, faceIndex);
        return new(SourceUri, bytes, OpenTypeFontMetrics.Parse(bytes, directoryOffset), directoryOffset);
    }
}
