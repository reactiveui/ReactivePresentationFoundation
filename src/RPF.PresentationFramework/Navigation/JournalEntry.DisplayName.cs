// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Navigation/JournalEntry.cs.
namespace System.Windows.Navigation;

/// <content>The display name of the address of an entry.</content>
public partial class JournalEntry
{
    /// <summary>The scheme of pack URIs.</summary>
    private const string PackScheme = "pack";

    /// <summary>The prefix of the authority of a site of origin pack URI.</summary>
    private const string SiteOfOriginAuthority = "siteoforigin:";

    /// <summary>The suffix of the first segment of a resource that is in a referenced assembly.</summary>
    private const string ComponentSuffix = ";component";

    /// <summary>The character that separates the segments of a path.</summary>
    private const char SegmentSeparator = '/';

    /// <summary>Gets the address of the folder that holds the application, which the site of origin URIs are relative to.</summary>
    internal static Uri SiteOfOrigin { get; } = new(AppContext.BaseDirectory, UriKind.Absolute);

    /// <summary>Gets the name that an entry shows for an address when it has no name or title of its own.</summary>
    /// <param name="uri">The address.</param>
    /// <param name="siteOfOrigin">The address of the folder of the application.</param>
    /// <returns>The address as the user sees it: relative addresses unchanged, application resources by their path, files of the site of origin by their address.</returns>
    internal static string GetDisplayName(Uri uri, Uri siteOfOrigin)
    {
        // A fragment of content that was not navigated to by address has no base.
        if (!uri.IsAbsoluteUri)
        {
            return uri.ToString();
        }

        var displayName = string.Equals(uri.Scheme, PackScheme, StringComparison.OrdinalIgnoreCase) ? GetPackDisplayName(uri, siteOfOrigin) : uri.ToString();
        return displayName.Length > 0 && displayName[0] == SegmentSeparator ? displayName[1..] : displayName;
    }

    /// <summary>Gets the display name of a pack address.</summary>
    /// <param name="uri">The address.</param>
    /// <param name="siteOfOrigin">The address of the folder of the application.</param>
    /// <returns>The display name.</returns>
    private static string GetPackDisplayName(Uri uri, Uri siteOfOrigin)
    {
        var path = uri.AbsolutePath + uri.Query + uri.Fragment;
        if (uri.Authority.StartsWith(SiteOfOriginAuthority, StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(siteOfOrigin, path.TrimStart(SegmentSeparator)).ToString();
        }

        // A resource of a referenced assembly is named by its part, the one of the application by its path.
        var start = path.Length > 0 && path[0] == SegmentSeparator ? 1 : 0;
        var end = path.IndexOf(SegmentSeparator, start);
        return end > 0 && path.AsSpan(start, end - start).EndsWith(ComponentSuffix, StringComparison.OrdinalIgnoreCase) ? path[(end + 1)..] : path;
    }
}
