// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, FixedSchema.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.IO.Packaging;
using MS.Internal;

namespace System.Windows.Documents;

/// <summary>Checks the relationship constraints of an XPS fixed payload part.</summary>
/// <remarks>This foundation does not validate XML, required resources, or construct objects and is not an XPS loader.</remarks>
internal static class XpsFixedPayloadRelationshipValidator
{
    /// <summary>The fixed document sequence media type.</summary>
    private const string SequenceType = "application/vnd.ms-package.xps-fixeddocumentsequence+xml";

    /// <summary>The fixed document media type.</summary>
    private const string DocumentType = "application/vnd.ms-package.xps-fixeddocument+xml";

    /// <summary>The fixed page media type.</summary>
    private const string PageType = "application/vnd.ms-package.xps-fixedpage+xml";

    /// <summary>The thumbnail relationship type.</summary>
    private const string ThumbnailRelationship = "http://schemas.openxmlformats.org/package/2006/relationships/metadata/thumbnail";

    /// <summary>Validates target existence, media types, and relationship cardinalities.</summary>
    /// <param name="package">The package containing the part.</param>
    /// <param name="packageUri">The absolute package location.</param>
    /// <param name="partUri">The fixed payload part location.</param>
    /// <param name="contentType">The part's declared content type.</param>
    internal static void Validate(Package package, Uri packageUri, Uri partUri, string contentType)
    {
        ArgumentNullException.ThrowIfNull(package);
        ContentType type = new(contentType);
        bool sequence = Matches(type, SequenceType);
        bool document = Matches(type, DocumentType);
        if (!sequence && !document && !Matches(type, PageType))
        {
            throw new FileFormatException(XpsValidationMessages.UnsupportedMimeType);
        }

        PackagePart part = package.GetPart(partUri);
        ValidatePartRelationships(package, packageUri, partUri, part);
        if (document)
        {
            Check(
                package,
                packageUri,
                partUri,
                part.GetRelationshipsByType("http://schemas.microsoft.com/xps/2005/06/restricted-font"),
                false,
                new(XpsValidationMessages.DuplicateReference, XpsValidationMessages.IncorrectRestrictedFont),
                "application/vnd.ms-opentype",
                "application/vnd.ms-package.obfuscated-opentype");
        }

        if (!sequence)
        {
            return;
        }

        ValidatePackageRelationships(package, packageUri, partUri);
    }

    /// <summary>Compares media types ignoring ASCII case and rejecting parameters, as the WPF relationship checks do.</summary>
    /// <param name="actual">The declared media type.</param>
    /// <param name="expected">The accepted media type.</param>
    /// <returns>Whether the type and subtype agree.</returns>
    private static bool Matches(ContentType actual, string expected) => new ContentType(expected).AreTypeAndSubTypeEqual(actual);

    /// <summary>Checks print-ticket and thumbnail relationships belonging to a fixed payload part.</summary>
    /// <param name="package">The originating package.</param>
    /// <param name="packageUri">The absolute package location.</param>
    /// <param name="partUri">The source part location.</param>
    /// <param name="part">The source fixed payload part.</param>
    private static void ValidatePartRelationships(Package package, Uri packageUri, Uri partUri, PackagePart part)
    {
        Check(
            package,
            packageUri,
            partUri,
            part.GetRelationshipsByType("http://schemas.microsoft.com/xps/2005/06/printticket"),
            true,
            new(XpsValidationMessages.MultiplePrintTickets, XpsValidationMessages.IncorrectPrintTicket),
            "application/vnd.ms-printing.printticket+xml");
        Check(
            package,
            packageUri,
            partUri,
            part.GetRelationshipsByType(ThumbnailRelationship),
            true,
            new(XpsValidationMessages.MultiplePartThumbnails, XpsValidationMessages.IncorrectThumbnail),
            "image/jpeg",
            "image/png");
    }

    /// <summary>Checks package relationships required by the fixed document sequence schema.</summary>
    /// <param name="package">The originating package.</param>
    /// <param name="packageUri">The absolute package location.</param>
    /// <param name="partUri">The source sequence part location.</param>
    private static void ValidatePackageRelationships(Package package, Uri packageUri, Uri partUri)
    {
        Check(
            package,
            packageUri,
            partUri,
            package.GetRelationshipsByType("http://schemas.microsoft.com/xps/2005/06/discard-control"),
            true,
            new(XpsValidationMessages.MultipleDiscardControls, XpsValidationMessages.IncorrectDiscardControl),
            "application/vnd.ms-package.xps-discard-control+xml");
        Check(
            package,
            packageUri,
            partUri,
            package.GetRelationshipsByType(ThumbnailRelationship),
            true,
            new(XpsValidationMessages.MultiplePackageThumbnails, XpsValidationMessages.IncorrectThumbnail),
            "image/jpeg",
            "image/png");
    }

    /// <summary>Checks a relationship group against its cardinality and target type constraints.</summary>
    /// <param name="package">The source package.</param>
    /// <param name="packageUri">The absolute package location.</param>
    /// <param name="partUri">The source fixed payload part.</param>
    /// <param name="relationships">The group to examine.</param>
    /// <param name="atMostOne">Whether a second relationship is forbidden.</param>
    /// <param name="errors">The duplicate and incorrect target-type diagnostics.</param>
    /// <param name="allowedTypes">The permitted target media types.</param>
    private static void Check(
        Package package,
        Uri packageUri,
        Uri partUri,
        PackageRelationshipCollection relationships,
        bool atMostOne,
        RelationshipErrors errors,
        params string[] allowedTypes)
    {
        int count = 0;
        foreach (PackageRelationship relationship in relationships)
        {
            count++;
            if (count > 1 && atMostOne)
            {
                throw new FileFormatException(errors.Duplicate);
            }

            Uri targetUri = PackUriHelper.ResolvePartUri(partUri, relationship.TargetUri);

            // Preserve WPF's pack URI validation, including for package-level relationships.
            _ = PackUriHelper.Create(packageUri, targetUri);
            ContentType targetType = new(package.GetPart(targetUri).ContentType);
            bool allowed = false;
            foreach (string candidate in allowedTypes)
            {
                allowed |= Matches(targetType, candidate);
            }

            if (!allowed)
            {
                throw new FileFormatException(errors.IncorrectType);
            }
        }
    }

    /// <summary>Groups the two diagnostics associated with a relationship constraint.</summary>
    /// <param name="Duplicate">The duplicate relationship diagnostic.</param>
    /// <param name="IncorrectType">The unsupported target content-type diagnostic.</param>
    private readonly record struct RelationshipErrors(string Duplicate, string IncorrectType);
}
