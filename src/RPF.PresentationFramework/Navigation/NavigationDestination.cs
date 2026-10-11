// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Utility/BindUriHelper.cs.
using RPF.Presentation;

namespace System.Windows.Navigation;

/// <summary>A navigation destination resolved against the application base: its absolute URI, kind, resource part and fragment.</summary>
internal sealed class NavigationDestination
{
    /// <summary>The prefix of the authority of an application pack URI.</summary>
    private const string ApplicationAuthority = "application:";

    /// <summary>The prefix of the authority of a site of origin pack URI.</summary>
    private const string SiteOfOriginAuthority = "siteoforigin:";

    /// <summary>The scheme of pack URIs.</summary>
    private const string PackScheme = "pack";

    /// <summary>The marker that starts a fragment.</summary>
    private const char FragmentMarker = '#';

    /// <summary>Initializes a new instance of the <see cref="NavigationDestination"/> class.</summary>
    /// <param name="resolved">The absolute URI, without a fragment.</param>
    /// <param name="fragment">The fragment without its marker, or an empty string.</param>
    /// <param name="kind">Where the destination is read from.</param>
    /// <param name="assemblyName">The assembly of a component URI, or null.</param>
    /// <param name="path">The resource path of an application or site of origin URI, or the local path of a file.</param>
    private NavigationDestination(Uri resolved, string fragment, NavigationDestinationKind kind, string? assemblyName, string path)
    {
        Resolved = resolved;
        Fragment = fragment;
        Kind = kind;
        AssemblyName = assemblyName;
        Path = path;
    }

    /// <summary>Gets the absolute URI of the destination, without a fragment.</summary>
    internal Uri Resolved { get; }

    /// <summary>Gets the fragment without its marker, or an empty string.</summary>
    internal string Fragment { get; }

    /// <summary>Gets where the destination is read from.</summary>
    internal NavigationDestinationKind Kind { get; }

    /// <summary>Gets the assembly of a component URI, or null for the resource assembly of the application.</summary>
    internal string? AssemblyName { get; }

    /// <summary>Gets the resource path of an application or site of origin URI, or the local path of a file.</summary>
    internal string Path { get; }

    /// <summary>Gets the URI that events and the journal show: relative to the application base for application URIs, as WPF shows it.</summary>
    internal Uri DisplayUri
    {
        get
        {
            var withFragment = Fragment.Length == 0 ? Resolved : new Uri(Resolved.OriginalString + FragmentMarker + Fragment, UriKind.Absolute);
            return Kind == NavigationDestinationKind.Application ? BaseUriHelper.PackAppBaseUri.MakeRelativeUri(withFragment) : withFragment;
        }
    }

    /// <summary>Resolves a destination against a base URI or the application base.</summary>
    /// <param name="uri">The destination, absolute or relative.</param>
    /// <param name="baseUri">The base URI of the navigator, or null for the application base.</param>
    /// <returns>The resolved destination.</returns>
    internal static NavigationDestination Resolve(Uri uri, Uri? baseUri)
    {
        var absolute = uri.IsAbsoluteUri ? uri : new Uri(baseUri is { IsAbsoluteUri: true } ? baseUri : BaseUriHelper.PackAppBaseUri, uri);
        var fragment = absolute.Fragment.TrimStart(FragmentMarker);
        var clean = fragment.Length == 0 ? absolute : new Uri(absolute.GetLeftPart(UriPartial.Query), UriKind.Absolute);
        if (string.Equals(clean.Scheme, PackScheme, StringComparison.OrdinalIgnoreCase))
        {
            return ResolvePack(clean, fragment);
        }

        if (clean.IsFile)
        {
            return new(clean, fragment, NavigationDestinationKind.File, null, clean.LocalPath);
        }

        var web = clean.Scheme is "http" or "https";
        return new(clean, fragment, web ? NavigationDestinationKind.Web : NavigationDestinationKind.Unsupported, null, clean.AbsolutePath);
    }

    /// <summary>Gets whether two destinations name the same document, ignoring fragments.</summary>
    /// <param name="other">The other destination.</param>
    /// <returns><see langword="true"/> when the documents are the same.</returns>
    internal bool IsSameDocument(NavigationDestination other) =>
        Uri.Compare(Resolved, other.Resolved, UriComponents.AbsoluteUri, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;

    /// <summary>Resolves a pack URI.</summary>
    /// <param name="clean">The pack URI without a fragment.</param>
    /// <param name="fragment">The fragment.</param>
    /// <returns>The destination.</returns>
    private static NavigationDestination ResolvePack(Uri clean, string fragment)
    {
        var authority = clean.Authority;
        if (authority.StartsWith(ApplicationAuthority, StringComparison.OrdinalIgnoreCase))
        {
            var path = CompiledRoots.SplitLocator(clean.AbsolutePath, out var assembly);
            return new(clean, fragment, NavigationDestinationKind.Application, assembly, path);
        }

        var siteOfOrigin = authority.StartsWith(SiteOfOriginAuthority, StringComparison.OrdinalIgnoreCase);
        var kind = siteOfOrigin ? NavigationDestinationKind.SiteOfOrigin : NavigationDestinationKind.Unsupported;
        return new(clean, fragment, kind, null, siteOfOrigin ? Uri.UnescapeDataString(clean.AbsolutePath).TrimStart('/') : clean.AbsolutePath);
    }
}
