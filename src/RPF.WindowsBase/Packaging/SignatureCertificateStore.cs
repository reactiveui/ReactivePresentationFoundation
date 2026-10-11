// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Mime;
using System.Security.Cryptography.X509Certificates;

namespace System.IO.Packaging;

/// <summary>Stores the independently embedded certificates used by package signatures.</summary>
internal static class SignatureCertificateStore
{
    /// <summary>The relationship from a signature to its certificate.</summary>
    internal const string RelationshipType = "http://schemas.openxmlformats.org/package/2006/relationships/digital-signature/certificate";

    /// <summary>The certificate part media type.</summary>
    internal const string ContentType = "application/vnd.openxmlformats-package.digital-signature-certificate";

    /// <summary>The WPF certificate stream length limit.</summary>
    private const int MaximumCertificateLength = 0x40000;

    /// <summary>Writes a DER certificate and relates it to the signature, reusing its serial-number part.</summary>
    /// <param name="package">The package.</param>
    /// <param name="signaturePart">The signature part.</param>
    /// <param name="certificate">The signing certificate.</param>
    /// <returns>The certificate part.</returns>
    internal static PackagePart Embed(Package package, PackagePart signaturePart, X509Certificate2 certificate)
    {
        var uri = PackUriHelper.CreatePartUri(new($"/package/services/digital-signature/certificate/{certificate.SerialNumber}.cer", UriKind.Relative));
        var part = package.PartExists(uri) ? Validate(package.GetPart(uri)) : package.CreatePart(uri, ContentType);
        using (var stream = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            stream.Write(certificate.RawData);
        }

        _ = signaturePart.CreateRelationship(uri, TargetMode.Internal, RelationshipType);
        return part;
    }

    /// <summary>Finds the first existing certificate target, rejecting external links and incorrect media types.</summary>
    /// <param name="package">The package.</param>
    /// <param name="signaturePart">The signature part.</param>
    /// <returns>The certificate part, or null when no target exists.</returns>
    internal static PackagePart? FindPart(Package package, PackagePart signaturePart)
    {
        foreach (var relationship in signaturePart.GetRelationshipsByType(RelationshipType))
        {
            var uri = Resolve(relationship);
            if (package.PartExists(uri))
            {
                return Validate(package.GetPart(uri));
            }
        }

        return null;
    }

    /// <summary>Loads the embedded certificate. The caller owns the returned certificate.</summary>
    /// <param name="package">The package.</param>
    /// <param name="signaturePart">The signature part.</param>
    /// <returns>A certificate, or null for a missing or empty certificate part.</returns>
    internal static X509Certificate2? Read(Package package, PackagePart signaturePart)
    {
        var part = FindPart(package, signaturePart);
        if (part is null)
        {
            return null;
        }

        using var stream = part.GetStream(FileMode.Open, FileAccess.Read);
        if (stream.Length == 0)
        {
            return null;
        }

        if (stream.Length > MaximumCertificateLength)
        {
            throw new FileFormatException("The certificate part exceeds the maximum certificate length.");
        }

        var bytes = new byte[checked((int)stream.Length)];
        stream.ReadExactly(bytes);
        return X509CertificateLoader.LoadCertificate(bytes);
    }

    /// <summary>Deletes certificates whose last recognized signature is about to be removed.</summary>
    /// <param name="package">The package.</param>
    /// <param name="signaturePart">The signature about to be deleted by the caller.</param>
    /// <param name="signatureParts">All recognized signatures, including the signature being removed.</param>
    internal static void Remove(Package package, PackagePart signaturePart, IEnumerable<PackagePart> signatureParts)
    {
        var signatures = new List<PackagePart>(signatureParts);
        foreach (var relationship in signaturePart.GetRelationshipsByType(RelationshipType))
        {
            var uri = Resolve(relationship);
            var count = 0;
            foreach (var signature in signatures)
            {
                var certificate = FindPart(package, signature);
                if (certificate is not null && PackUriHelper.ComparePartUri(certificate.Uri, uri) == 0)
                {
                    count++;
                }
            }

            if (count == 1)
            {
                package.DeletePart(uri);
            }
        }
    }

    /// <summary>Resolves a certificate relationship while rejecting external targets.</summary>
    /// <param name="relationship">The relationship.</param>
    /// <returns>The target part URI.</returns>
    private static Uri Resolve(PackageRelationship relationship)
    {
        if (relationship.TargetMode != TargetMode.Internal)
        {
            throw new FileFormatException("A signature certificate relationship must be internal.");
        }

        return PackUriHelper.ResolvePartUri(relationship.SourceUri, relationship.TargetUri);
    }

    /// <summary>Checks the certificate media type, ignoring its optional parameters.</summary>
    /// <param name="part">The certificate part.</param>
    /// <returns>The validated part.</returns>
    private static PackagePart Validate(PackagePart part)
    {
        if (!string.Equals(new ContentType(part.ContentType).MediaType, ContentType, StringComparison.OrdinalIgnoreCase))
        {
            throw new FileFormatException("The signature certificate part has an incorrect content type.");
        }

        return part;
    }
}
