// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedDocument.cs.
using System.IO;
using System.IO.Packaging;
using System.Runtime.CompilerServices;
using System.Windows.Documents.DocumentStructures;
using System.Windows.Markup;
using System.Windows.Navigation;
using MS.Internal;

namespace System.Windows.Documents;

/// <summary>
/// Finds, validates and loads the document structure parts of an XPS package: the DocumentStructure part of a fixed document and the
/// StoryFragments part of a fixed page, which the relationships of the document part and of the page part lead to.
/// </summary>
internal static class FixedStructureParts
{
    /// <summary>The relationship type of the DocumentStructure part of a fixed document.</summary>
    internal const string DocumentStructureRelationship = "http://schemas.microsoft.com/xps/2005/06/documentstructure";

    /// <summary>The relationship type of the StoryFragments part of a fixed page.</summary>
    internal const string StoryFragmentsRelationship = "http://schemas.microsoft.com/xps/2005/06/storyfragments";

    /// <summary>The local name of the root element of a DocumentStructure part.</summary>
    private const string DocumentStructureRoot = "DocumentStructure";

    /// <summary>The content type of a DocumentStructure part.</summary>
    private static readonly ContentType DocumentStructureType = new("application/vnd.ms-package.xps-documentstructure+xml");

    /// <summary>The content type of a StoryFragments part.</summary>
    private static readonly ContentType StoryFragmentsType = new("application/vnd.ms-package.xps-storyfragments+xml");

    /// <summary>The story fragments that were set for pages that do not come from a package.</summary>
    private static readonly ConditionalWeakTable<FixedPage, StoryFragments> Explicit = new();

    /// <summary>Validates the DocumentStructure part that the document part of a fixed document has a relationship to.</summary>
    /// <param name="baseUri">The pack URI of the document part.</param>
    /// <returns>True when the document has a DocumentStructure part that is valid; false when it has none.</returns>
    /// <exception cref="FileFormatException">The part has another content type, or does not fit its schema.</exception>
    internal static bool ValidateDocumentStructure(Uri? baseUri)
    {
        if (FindTarget(baseUri, DocumentStructureRelationship) is not var (package, packageUri, partUri))
        {
            return false;
        }

        try
        {
            var type = XpsFixedPageMaterializer.ValidateStructure(package, packageUri, partUri, DocumentStructureRoot);
            if (!DocumentStructureType.AreTypeAndSubTypeEqual(type))
            {
                throw new FileFormatException(XpsValidationMessages.InvalidDocumentStructureContentType);
            }

            return true;
        }
        catch (InvalidOperationException)
        {
            // The package has no such part, which WPF treats as no structure.
            return false;
        }
    }

    /// <summary>Gets the story fragments of a page: those set for it, else those of the StoryFragments part its page part has a relationship to.</summary>
    /// <param name="page">The fixed page.</param>
    /// <returns>The story fragments, or null when the page has none.</returns>
    /// <exception cref="FileFormatException">The part has another content type, or its root is not a StoryFragments object.</exception>
    internal static StoryFragments? GetStoryFragments(FixedPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (Explicit.TryGetValue(page, out var set))
        {
            return set;
        }

        if (FindTarget(BaseUriHelper.GetBaseUri(page), StoryFragmentsRelationship) is not var (package, packageUri, partUri))
        {
            return null;
        }

        try
        {
            var root = XpsFixedPageMaterializer.LoadStoryFragments(package, packageUri, partUri, out var type);
            if (!StoryFragmentsType.AreTypeAndSubTypeEqual(type))
            {
                throw new FileFormatException(XpsValidationMessages.InvalidStoryFragmentsContentType);
            }

            return root as StoryFragments ?? throw new FileFormatException(XpsValidationMessages.InvalidStoryFragmentsMarkup);
        }
        catch (InvalidOperationException)
        {
            // The package has no such part, which WPF treats as no structure.
            return null;
        }
    }

    /// <summary>Sets the story fragments of a page that does not come from a package, such as a page built in code or loaded from markup.</summary>
    /// <param name="page">The fixed page.</param>
    /// <param name="storyFragments">The story fragments, or null to use those of the package again.</param>
    internal static void SetStoryFragments(FixedPage page, StoryFragments? storyFragments)
    {
        ArgumentNullException.ThrowIfNull(page);
        _ = Explicit.Remove(page);
        if (storyFragments is not null)
        {
            Explicit.Add(page, storyFragments);
        }
    }

    /// <summary>Reads story fragments from markup, as the StoryFragments part of a package holds them.</summary>
    /// <param name="markup">The XAML of a StoryFragments element in the document structure namespace.</param>
    /// <returns>The story fragments.</returns>
    /// <exception cref="FileFormatException">The root of the markup is not a StoryFragments element.</exception>
    internal static StoryFragments ParseStoryFragments(string markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        return XamlReader.Parse(markup) as StoryFragments ?? throw new FileFormatException(XpsValidationMessages.InvalidStoryFragmentsMarkup);
    }

    /// <summary>Finds the part that a part of a package has a relationship of a type to.</summary>
    /// <param name="baseUri">The pack URI of the source part.</param>
    /// <param name="relationshipType">The relationship type.</param>
    /// <returns>The package, its location and the location of the target part; null when the URI is not that of a part of a registered package or has no such relationship.</returns>
    private static (Package Package, Uri PackageUri, Uri PartUri)? FindTarget(Uri? baseUri, string relationshipType)
    {
        if (baseUri is null || !baseUri.Scheme.Equals(PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // The pack URIs of application resources and of the site of origin are not those of an XPS package.
        if (baseUri.Host.Equals(BaseUriHelper.PackAppBaseUri.Host, StringComparison.Ordinal)
            || baseUri.Host.Equals(BaseUriHelper.SiteOfOriginBaseUri.Host, StringComparison.Ordinal))
        {
            return null;
        }

        var sourceUri = PackUriHelper.GetPartUri(baseUri);
        var packageUri = PackUriHelper.GetPackageUri(baseUri);
        if (sourceUri is null || PackageStore.GetPackage(packageUri) is not { } package)
        {
            return null;
        }

        Uri? target = null;
        foreach (var relationship in package.GetPart(sourceUri).GetRelationshipsByType(relationshipType))
        {
            target = PackUriHelper.ResolvePartUri(sourceUri, relationship.TargetUri);
        }

        return target is null ? null : (package, packageUri, target);
    }
}
