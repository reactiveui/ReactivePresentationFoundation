// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/IO/Packaging/PackWebRequestFactory.cs.
using System.Net;

namespace System.IO.Packaging;

/// <summary>Creates web requests for pack URIs.</summary>
public sealed class PackWebRequestFactory : IWebRequestCreate
{
    /// <summary>The factory that serves the requests that WPF creates itself, because WPF does not register the pack scheme.</summary>
    private static readonly PackWebRequestFactory FactorySingleton = new();

    /// <summary>Creates a request for a pack URI.</summary>
    /// <param name="uri">The pack URI.</param>
    /// <returns>A request for the URI.</returns>
    /// <exception cref="ArgumentException">The URI is relative or does not use the pack scheme.</exception>
    WebRequest IWebRequestCreate.Create(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri)
        {
            throw new ArgumentException("URI must be absolute. Relative URIs are not supported.", nameof(uri));
        }

        if (!string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.Ordinal))
        {
            throw new ArgumentException($"This factory supports only URIs with the '{PackUriHelper.UriSchemePack}' scheme.", nameof(uri));
        }

        var packageUri = PackUriHelper.GetPackageUri(uri);
        var partUri = PackUriHelper.GetPartUri(uri);
        if (partUri is null)
        {
            return new PackWebRequest(uri, packageUri, null, null, null);
        }

        var location = PackApplicationParts.Find(packageUri);
        return new PackWebRequest(uri, packageUri, partUri, location is null ? PackageStore.GetPackage(packageUri) : null, location);
    }

    /// <summary>Creates a request for a pack URI, or for a URI of another scheme.</summary>
    /// <param name="uri">The absolute URI.</param>
    /// <returns>The request.</returns>
    internal static WebRequest CreateWebRequest(Uri uri) =>
        string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.Ordinal)
            ? ((IWebRequestCreate)FactorySingleton).Create(uri)
            : WpfWebRequestHelper.CreateRequest(uri);
}
