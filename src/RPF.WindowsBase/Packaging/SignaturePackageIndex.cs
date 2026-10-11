// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using MS.Internal;

namespace System.IO.Packaging;

/// <summary>Discovers and maintains the OPC signature origin and its signature relationships.</summary>
internal static class SignaturePackageIndex
{
    /// <summary>The package relationship identifying a signature origin.</summary>
    internal const string OriginRelationshipType = "http://schemas.openxmlformats.org/package/2006/relationships/digital-signature/origin";

    /// <summary>The origin relationship identifying a signature.</summary>
    internal const string SignatureRelationshipType = "http://schemas.openxmlformats.org/package/2006/relationships/digital-signature/signature";

    /// <summary>The recognized origin media type.</summary>
    internal const string OriginContentType = "application/vnd.openxmlformats-package.digital-signature-origin";

    /// <summary>The recognized XML signature media type.</summary>
    internal const string SignatureContentType = "application/vnd.openxmlformats-package.digital-signature-xmlsignature+xml";

    /// <summary>Gets the origin name used when a package has no recognized origin.</summary>
    internal static Uri DefaultOriginUri { get; } = PackUriHelper.CreatePartUri(new("/package/services/digital-signature/origin.psdsor", UriKind.Relative));

    /// <summary>Finds the sole recognized origin, rejecting corrupt origin relationships.</summary>
    /// <param name="package">The package to inspect.</param>
    /// <returns>The recognized origin, or null when none exists.</returns>
    internal static PackagePart? FindOrigin(Package package)
    {
        PackagePart? origin = null;
        foreach (var relationship in package.GetRelationshipsByType(OriginRelationshipType))
        {
            var part = ResolveTarget(package, relationship, "The signature origin part was not found.");
            if (HasContentType(part, OriginContentType))
            {
                if (origin is not null)
                {
                    throw new FileFormatException("The package contains multiple signature origins.");
                }

                origin = part;
            }
        }

        return origin;
    }

    /// <summary>Gets recognized signatures in relationship enumeration order, including repeated targets.</summary>
    /// <param name="origin">The recognized signature origin.</param>
    /// <returns>The recognized XML signature parts.</returns>
    internal static List<PackagePart> GetSignatureParts(PackagePart origin)
    {
        var parts = new List<PackagePart>();
        foreach (var relationship in origin.GetRelationshipsByType(SignatureRelationshipType))
        {
            var part = ResolveTarget(origin.Package, relationship, "The package signature is corrupt.");
            if (HasContentType(part, SignatureContentType))
            {
                parts.Add(part);
            }
        }

        return parts;
    }

    /// <summary>Gets the recognized origin, creating the default origin and root relationship if absent.</summary>
    /// <param name="package">The package to update.</param>
    /// <returns>The existing or newly created origin.</returns>
    internal static PackagePart EnsureOrigin(Package package)
    {
        var origin = FindOrigin(package);
        if (origin is null)
        {
            origin = package.CreatePart(DefaultOriginUri, OriginContentType);
            _ = package.CreateRelationship(DefaultOriginUri, TargetMode.Internal, OriginRelationshipType);
        }

        return origin;
    }

    /// <summary>Removes matching root origin relationships and the origin part.</summary>
    /// <param name="package">The package to update.</param>
    /// <param name="origin">The origin to remove.</param>
    internal static void RemoveOrigin(Package package, PackagePart origin)
    {
        foreach (var relationship in new List<PackageRelationship>(package.GetRelationshipsByType(OriginRelationshipType)))
        {
            if (PackUriHelper.ComparePartUri(PackUriHelper.ResolvePartUri(relationship.SourceUri, relationship.TargetUri), origin.Uri) == 0)
            {
                package.DeleteRelationship(relationship.Id);
            }
        }

        package.DeletePart(origin.Uri);
    }

    /// <summary>Checks the type and subtype, rejecting parameterized media types as WPF does.</summary>
    /// <param name="part">The part to inspect.</param>
    /// <param name="contentType">The recognized media type.</param>
    /// <returns>Whether the part has the recognized type and subtype.</returns>
    private static bool HasContentType(PackagePart part, string contentType) => new ContentType(part.ContentType).AreTypeAndSubTypeEqual(new(contentType));

    /// <summary>Resolves an internal relationship and rejects dangling targets.</summary>
    /// <param name="package">The containing package.</param>
    /// <param name="relationship">The relationship to follow.</param>
    /// <param name="missingMessage">The error describing a missing target.</param>
    /// <returns>The relationship target.</returns>
    private static PackagePart ResolveTarget(Package package, PackageRelationship relationship, string missingMessage)
    {
        if (relationship.TargetMode != TargetMode.Internal)
        {
            throw new FileFormatException("The package signature is corrupt.");
        }

        var uri = PackUriHelper.ResolvePartUri(relationship.SourceUri, relationship.TargetUri);
        if (!package.PartExists(uri))
        {
            throw new FileFormatException(missingMessage);
        }

        return package.GetPart(uri);
    }
}
