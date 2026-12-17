// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using MS.Internal;

namespace System.Windows.Media.Imaging;

/// <summary>Loads bitmap URI sources.</summary>
public sealed partial class BitmapImage
{
    /// <summary>The maximum encoded image payload retained before decoding.</summary>
    internal const int MaximumEncodedBytes = 32 * 1024 * 1024;

    /// <summary>Reads a local file, FTP file, application resource, site-of-origin file or registered package part.</summary>
    /// <param name="uri">The source URI.</param>
    /// <param name="origin">The captured XPS package origin.</param>
    /// <param name="readStream">An optional reader for enforcing the caller's encoded-input limit.</param>
    /// <returns>Owned image bytes.</returns>
    internal static byte[] ReadUriBytes(Uri uri, Uri? origin, Func<Stream, byte[]>? readStream = null)
    {
        EnsureUriAllowed(uri, origin);
        readStream ??= ReadEncodedBytes;
        if (!uri.IsAbsoluteUri || uri.IsFile)
        {
            return ReadLocalBytes(uri.IsAbsoluteUri ? uri.LocalPath : uri.OriginalString, readStream);
        }

        if (string.Equals(uri.Scheme, Uri.UriSchemeFtp, StringComparison.OrdinalIgnoreCase))
        {
            using var download = FtpDownload.Open(uri);
            return ReadStreamBytes(download, readStream);
        }

        if (!string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Only local file, relative, FTP and pack bitmap URIs are supported.");
        }

        return ReadPackBytes(uri, readStream);
    }

    /// <summary>Reads an encoded image without retaining more than the decoder accepts.</summary>
    /// <param name="stream">The encoded source.</param>
    /// <returns>The independently owned encoded bytes.</returns>
    internal static byte[] ReadEncodedBytes(Stream stream) => OpenTypeFontSource.ReadBoundedBytes(stream, MaximumEncodedBytes);

    /// <summary>Reads an application resource, site-of-origin file or registered package part named by a pack URI.</summary>
    /// <param name="uri">The pack URI.</param>
    /// <param name="readStream">The optional stream reader.</param>
    /// <returns>The encoded bytes.</returns>
    private static byte[] ReadPackBytes(Uri uri, Func<Stream, byte[]>? readStream)
    {
        var package = PackageStore.GetPackage(PackUriHelper.GetPackageUri(uri));
        if (package is null && OpenTypeApplicationFontResource.IsApplicationUri(uri))
        {
            using var resource = OpenTypeApplicationFontResource.OpenImageOrProfile(uri);
            return ReadStreamBytes(resource, readStream);
        }

        if (package is null && PackApplicationParts.Find(PackUriHelper.GetPackageUri(uri)) == PackApplicationParts.Location.SiteOfOrigin)
        {
            return ReadSiteOfOriginBytes(uri, readStream);
        }

        if (package is null)
        {
            throw new NotSupportedException("The bitmap package is not registered in PackageStore.");
        }

        var partUri = PackUriHelper.GetPartUri(uri)
            ?? throw new InvalidOperationException("The bitmap URI does not name a package part.");
        lock (package)
        {
            using var stream = package.GetPart(partUri).GetStream(FileMode.Open, FileAccess.Read);
            return ReadStreamBytes(stream, readStream);
        }
    }

    /// <summary>Reads a file beside the application named by a <c>pack://siteoforigin:,,,/</c> URI.</summary>
    /// <param name="uri">The pack URI.</param>
    /// <param name="readStream">The optional stream reader.</param>
    /// <returns>The encoded bytes.</returns>
    /// <exception cref="FileNotFoundException">No such file exists beside the application.</exception>
    private static byte[] ReadSiteOfOriginBytes(Uri uri, Func<Stream, byte[]>? readStream)
    {
        var partUri = PackUriHelper.GetPartUri(uri)
            ?? throw new FileNotFoundException("The bitmap URI does not name a package part.", uri.AbsoluteUri);
        if (!PackApplicationParts.TryOpen(PackApplicationParts.Location.SiteOfOrigin, partUri, out var stream, out _))
        {
            throw new FileNotFoundException("The bitmap was not found beside the application.", uri.AbsolutePath);
        }

        using (stream)
        {
            return ReadStreamBytes(stream, readStream);
        }
    }

    /// <summary>Reads a local file using the optional bounded reader.</summary>
    /// <param name="path">The local file path.</param>
    /// <param name="readStream">The optional stream reader.</param>
    /// <returns>The encoded bytes.</returns>
    private static byte[] ReadLocalBytes(string path, Func<Stream, byte[]>? readStream)
    {
        using var file = File.OpenRead(path);
        return (readStream ?? ReadEncodedBytes)(file);
    }

    /// <summary>Reads a resource stream using the optional bounded reader.</summary>
    /// <param name="stream">The resource stream.</param>
    /// <param name="readStream">The optional stream reader.</param>
    /// <returns>The encoded bytes.</returns>
    private static byte[] ReadStreamBytes(Stream stream, Func<Stream, byte[]>? readStream)
    {
        return (readStream ?? ReadEncodedBytes)(stream);
    }

    /// <summary>Checks the actual read location against the active XPS package.</summary>
    /// <param name="uri">The requested bitmap URI.</param>
    /// <param name="origin">The captured XPS package origin.</param>
    private static void EnsureUriAllowed(Uri uri, Uri? origin)
    {
        var readLocation = !uri.IsAbsoluteUri && origin is not null ? new Uri(Path.GetFullPath(uri.OriginalString)) : uri;
        if (XpsLoadingContext.IsUriAllowedAgainstPackage(origin, readLocation))
        {
            return;
        }

        throw new FileFormatException("The bitmap URI references a resource outside the originating XPS package.");
    }
}
