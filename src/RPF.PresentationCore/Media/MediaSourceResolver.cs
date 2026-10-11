// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/MediaPlayerState.cs.
using System.IO.Packaging;

namespace RPF.Media;

/// <summary>Turns the source a caller selected into the absolute URI a media provider opens, as WPF's media player state does.</summary>
internal static class MediaSourceResolver
{
    /// <summary>The documented failure for pack authorities other than the site of origin.</summary>
    private const string PackNotSupportedMessage = "Only site-of-origin pack URIs are supported for media.";

    /// <summary>The package URI text of the site-of-origin authority.</summary>
    private const string SiteOfOriginPackage = "siteoforigin:///";

    /// <summary>Gets the directory relative and site-of-origin sources resolve against.</summary>
    internal static Uri ApplicationDirectory => new(Path.GetFullPath(AppContext.BaseDirectory));

    /// <summary>Resolves a source to an absolute provider URI.</summary>
    /// <param name="source">The relative or absolute source.</param>
    /// <returns>The absolute URI: relative sources against the application directory, site-of-origin pack URIs to files below it, others unchanged.</returns>
    /// <exception cref="NotSupportedException">The source is a pack URI of any authority but the site of origin.</exception>
    internal static Uri Resolve(Uri source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!source.IsAbsoluteUri)
        {
            return new(ApplicationDirectory, source);
        }

        return string.Equals(source.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase) ? ResolvePack(source) : source;
    }

    /// <summary>Resolves a base URI given by a caller the way an element does: pack base URIs are ignored.</summary>
    /// <param name="source">The relative or absolute source.</param>
    /// <param name="baseUri">The caller's absolute base URI, or null.</param>
    /// <returns>The source combined with a non-pack base, otherwise the source itself.</returns>
    internal static Uri CombineWithBase(Uri source, Uri? baseUri)
    {
        ArgumentNullException.ThrowIfNull(source);
        return !source.IsAbsoluteUri && IgnorePackBase(baseUri) is { IsAbsoluteUri: true } absolute ? new(absolute, source) : source;
    }

    /// <summary>Drops a pack base URI, as WPF does for media; relative sources then resolve against the application directory.</summary>
    /// <param name="baseUri">The base URI a caller set.</param>
    /// <returns>The base URI, or null when it is a pack URI.</returns>
    internal static Uri? IgnorePackBase(Uri? baseUri) =>
        baseUri is { IsAbsoluteUri: true } absolute && string.Equals(absolute.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase) ? null : baseUri;

    /// <summary>Resolves a pack URI to the file below the application directory, or rejects other authorities.</summary>
    /// <param name="source">The absolute pack URI.</param>
    /// <returns>The absolute file URI.</returns>
    private static Uri ResolvePack(Uri source)
    {
        var package = PackUriHelper.GetPackageUri(source).GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped);
        if (!string.Equals(package, SiteOfOriginPackage, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException(PackNotSupportedMessage);
        }

        var part = PackUriHelper.GetPartUri(source);
        return part is null ? ApplicationDirectory : new(ApplicationDirectory, part.OriginalString.TrimStart('/'));
    }
}
