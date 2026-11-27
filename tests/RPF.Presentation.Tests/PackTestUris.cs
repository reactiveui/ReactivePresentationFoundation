// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;

namespace RPF.Presentation.Tests;

/// <summary>Parses pack URIs after the pack scheme is registered, which PackUriHelper does when it first runs.</summary>
internal static class PackTestUris
{
    /// <summary>Parses an absolute pack URI.</summary>
    /// <param name="uri">The URI text.</param>
    /// <returns>The URI.</returns>
    internal static Uri Parse(string uri)
    {
        _ = PackUriHelper.Create(new("application://"));
        return new(uri);
    }
}
