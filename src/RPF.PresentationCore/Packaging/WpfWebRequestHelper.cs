// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/WpfWebRequestHelper.cs.
using System.Net;

namespace System.IO.Packaging;

/// <summary>Creates web requests for pack, file, http and https URIs without the obsolete WebRequest.Create.</summary>
internal static class WpfWebRequestHelper
{
    /// <summary>Creates a request for a URI.</summary>
    /// <param name="uri">The absolute URI.</param>
    /// <returns>The request.</returns>
    /// <exception cref="NotSupportedException">No request type serves the scheme of the URI.</exception>
    internal static WebRequest CreateRequest(Uri uri)
    {
        if (string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.Ordinal))
        {
            return PackWebRequestFactory.CreateWebRequest(uri);
        }

        if (uri.IsFile)
        {
            return new FileStreamWebRequest(new(uri.GetLeftPart(UriPartial.Path)));
        }

        return string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)
            ? new HttpClientWebRequest(uri)
            : throw new NotSupportedException($"The URI prefix '{uri.Scheme}' is not recognized.");
    }
}
