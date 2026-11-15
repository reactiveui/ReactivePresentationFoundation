// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Utility/BindUriHelper.cs.
using System.Windows.Navigation;

namespace MS.Internal.Utility;

/// <summary>Resolves the destinations of links against base URIs and the current navigation source.</summary>
internal static class BindUriHelper
{
    /// <summary>The marker that starts a URI fragment.</summary>
    private const string FragmentMarker = "#";

    /// <summary>A base address used to give relative URIs a fragment.</summary>
    private static readonly Uri PlaceboBase = new("http://microsoft.com/");

    /// <summary>Resolves a relative destination against a base, the navigation source of the element or the application base.</summary>
    /// <param name="element">The element that carries the destination.</param>
    /// <param name="baseUri">The base URI of the element.</param>
    /// <param name="inputUri">The destination.</param>
    /// <returns>The resolved destination.</returns>
    internal static Uri GetUriToNavigate(DependencyObject? element, Uri? baseUri, Uri inputUri)
    {
        if (inputUri.IsAbsoluteUri)
        {
            return inputUri;
        }

        // A base URI has no file name, so a fragment-only destination is resolved against the current navigation source.
        if (StartWithFragment(inputUri))
        {
            baseUri = null;
        }

        if (baseUri is not null)
        {
            return GetResolvedUri(baseUri.IsAbsoluteUri ? baseUri : GetResolvedUri(null, baseUri), inputUri);
        }

        var currentSource = element is null ? null : NavigationService.GetNavigationService(element)?.CurrentSource;
        if (currentSource is null)
        {
            return GetResolvedUri(null, inputUri);
        }

        return GetResolvedUri(currentSource.IsAbsoluteUri ? currentSource : GetResolvedUri(null, currentSource), inputUri);
    }

    /// <summary>Makes a URI absolute against a base, or against the application base.</summary>
    /// <param name="baseUri">The base URI, or null for the application base.</param>
    /// <param name="originalUri">The URI to resolve.</param>
    /// <returns>The absolute URI.</returns>
    internal static Uri GetResolvedUri(Uri? baseUri, Uri originalUri) =>
        originalUri.IsAbsoluteUri ? originalUri : new(baseUri ?? BaseUriHelper.BaseUri, originalUri);

    /// <summary>Determines whether the original text of a URI starts with a fragment marker.</summary>
    /// <param name="uri">The URI.</param>
    /// <returns>True for a fragment-only URI.</returns>
    internal static bool StartWithFragment(Uri uri) => uri.OriginalString.StartsWith(FragmentMarker, StringComparison.Ordinal);

    /// <summary>Gets the fragment of a URI, including the leading number sign.</summary>
    /// <param name="uri">The absolute or relative URI.</param>
    /// <returns>The fragment with its marker, or an empty string.</returns>
    internal static string GetFragmentWithMarker(Uri uri)
    {
        var workUri = uri.IsAbsoluteUri ? uri : new(PlaceboBase, uri);
        return workUri.Fragment ?? string.Empty;
    }
}
