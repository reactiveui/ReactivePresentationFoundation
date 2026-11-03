// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;

namespace System.IO.Packaging;

/// <summary>Creates web requests for pack URIs.</summary>
public sealed class PackWebRequestFactory : IWebRequestCreate
{
    /// <summary>Creates a request for a pack URI.</summary>
    /// <param name="uri">The pack URI.</param>
    /// <returns>A request for the URI.</returns>
    WebRequest IWebRequestCreate.Create(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return new PackWebRequest(uri);
    }
}
