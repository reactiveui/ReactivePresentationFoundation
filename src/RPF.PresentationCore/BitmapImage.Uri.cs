// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using MS.Internal;

namespace System.Windows.Media.Imaging;

/// <summary>Loads bitmap URI sources.</summary>
public sealed partial class BitmapImage
{
    /// <summary>Reads a local file, application resource or registered package part.</summary>
    /// <param name="uri">The source URI.</param>
    /// <param name="origin">The captured XPS package origin.</param>
    /// <returns>Owned image bytes.</returns>
    private static byte[] ReadUriBytes(Uri uri, Uri? origin)
    {
        EnsureUriAllowed(uri, origin);
        if (!uri.IsAbsoluteUri || uri.IsFile)
        {
            return File.ReadAllBytes(uri.IsAbsoluteUri ? uri.LocalPath : uri.OriginalString);
        }

        if (!string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Only local file, relative and pack bitmap URIs are supported.");
        }

        var package = PackageStore.GetPackage(PackUriHelper.GetPackageUri(uri));
        if (package is null && OpenTypeApplicationFontResource.IsApplicationUri(uri))
        {
            using var resource = OpenTypeApplicationFontResource.OpenImageOrProfile(uri);
            using var output = new MemoryStream();
            resource.CopyTo(output);
            return output.ToArray();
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
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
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
