// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Imaging/BitmapFrame.cs.
using System.Net.Cache;
using System.Windows.Navigation;

namespace System.Windows.Media.Imaging;

/// <content>Creates the first frame of an image that is named by a URI against a base.</content>
public abstract partial class BitmapFrame
{
    /// <summary>Creates the first frame of an image named by a URI that may be relative to a base.</summary>
    /// <param name="baseUri">The base URI that a relative <paramref name="uri"/> is resolved against; the application base when null.</param>
    /// <param name="uri">The image URI.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap cache option.</param>
    /// <param name="uriCachePolicy">The optional request cache policy.</param>
    /// <returns>The first frame of the decoded image.</returns>
    /// <exception cref="ArgumentException">The decoder holds no frame.</exception>
    internal static BitmapFrame CreateFromUri(
        Uri? baseUri,
        Uri uri,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        RequestCachePolicy? uriCachePolicy)
    {
        var decoder = BitmapDecoder.Create(ResolveUri(baseUri, uri), createOptions, cacheOption, uriCachePolicy);
        if (decoder.Frames.Count == 0)
        {
            throw new ArgumentException("The image contains no frames to decode.", nameof(uri));
        }

        return decoder.Frames[0];
    }

    /// <summary>Makes a URI absolute against a base, or against the application base.</summary>
    /// <param name="baseUri">The base URI, or null for the application base.</param>
    /// <param name="uri">The URI to resolve.</param>
    /// <returns>The absolute URI.</returns>
    private static Uri ResolveUri(Uri? baseUri, Uri uri) => uri.IsAbsoluteUri ? uri : new(baseUri ?? BaseUriHelper.BaseUri, uri);
}
