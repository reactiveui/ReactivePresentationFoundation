// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, XPSS0ValidatingLoader.cs and FixedSchema.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.IO.Packaging;
using System.Runtime.InteropServices;
using MS.Internal;

namespace System.Windows.Documents;

/// <summary>Captures and checks the required resources declared by an XPS fixed page.</summary>
/// <remarks>
/// This unwired foundation only checks relationship membership and resource content types.
/// It does not parse XML, validate schemas, resolve XAML proxies, or load documents.
/// </remarks>
internal sealed class XpsRequiredResourceSet
{
    /// <summary>The required-resource relationship type.</summary>
    private const string RequiredResourceRelationship = "http://schemas.microsoft.com/xps/2005/06/required-resource";

    /// <summary>The fixed-page schema's accepted required-resource media types.</summary>
    private static readonly ContentType[] AllowedTypes =
    [
        new("application/vnd.ms-package.xps-resourcedictionary+xml"),
        new("application/vnd.ms-opentype"),
        new("application/vnd.ms-color.iccprofile"),
        new("application/vnd.ms-package.obfuscated-opentype"),
        new("image/jpeg"),
        new("image/png"),
        new("image/tiff"),
        new("image/vnd.ms-photo"),
    ];

    /// <summary>The declared absolute resource locations and whether their media types are supported.</summary>
    private readonly Dictionary<Uri, bool> _resources = [];

    /// <summary>Initializes a new instance of the <see cref="XpsRequiredResourceSet"/> class.</summary>
    /// <param name="package">The package containing the fixed page and its resources.</param>
    /// <param name="packageUri">The package's absolute location.</param>
    /// <param name="partUri">The fixed page part location.</param>
    private XpsRequiredResourceSet(Package package, Uri packageUri, Uri partUri)
    {
        ArgumentNullException.ThrowIfNull(package);
        PackagePart part = package.GetPart(partUri);
        foreach (PackageRelationship relationship in part.GetRelationshipsByType(RequiredResourceRelationship))
        {
            Uri targetUri = PackUriHelper.ResolvePartUri(partUri, relationship.TargetUri);
            Uri absoluteTarget = PackUriHelper.Create(packageUri, targetUri);
            ContentType contentType = new(package.GetPart(targetUri).ContentType);
            bool supported = false;
            foreach (ContentType allowed in AllowedTypes)
            {
                supported |= allowed.AreTypeAndSubTypeEqual(contentType);
            }

            _ = _resources.TryAdd(absoluteTarget, supported);
        }
    }

    /// <summary>Captures a fixed page's declared required resources.</summary>
    /// <param name="package">The source package.</param>
    /// <param name="packageUri">The absolute package location.</param>
    /// <param name="partUri">The fixed page part location.</param>
    /// <returns>The captured resource set.</returns>
    internal static XpsRequiredResourceSet Create(Package package, Uri packageUri, Uri partUri) => new(package, packageUri, partUri);

    /// <summary>Checks a resolved resource reference against the captured relationship declarations.</summary>
    /// <param name="resourceUri">The resolved absolute pack URI.</param>
    /// <exception cref="FileFormatException">The resource is undeclared or has an unsupported media type.</exception>
    internal void ValidateReference(Uri resourceUri)
    {
        if (GetResourceSupport(resourceUri))
        {
            return;
        }

        throw new FileFormatException("The XPS required resource has an unsupported content type.");
    }

    /// <summary>Finds and caches declared resources using WPF's pack URI comparison.</summary>
    /// <param name="resourceUri">The resolved resource location.</param>
    /// <returns>Whether the declared resource has a supported media type.</returns>
    private bool GetResourceSupport(Uri resourceUri)
    {
        if (_resources.TryGetValue(resourceUri, out bool supported))
        {
            return supported;
        }

        foreach (KeyValuePair<Uri, bool> resource in _resources)
        {
            if (PackUriHelper.ComparePackUri(resource.Key, resourceUri) == 0)
            {
                supported = resource.Value;
                CollectionsMarshal.GetValueRefOrAddDefault(_resources, resourceUri, out _) = supported;
                return supported;
            }
        }

        throw new FileFormatException("The XPS resource is not declared by a required-resource relationship.");
    }
}
