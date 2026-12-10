// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;

using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace System.IO.Packaging;

/// <summary>Creates, discovers, verifies and removes OPC package signatures.</summary>
public sealed class PackageDigitalSignatureManager
{
    /// <summary>The countersigning error message.</summary>
    private const string UnsignedPackageMessage = "An unsigned package cannot be countersigned.";

    /// <summary>The discovered signatures.</summary>
    private readonly List<PackageDigitalSignature> _signatures = [];

    /// <summary>The live signature view.</summary>
    private readonly ReadOnlyCollection<PackageDigitalSignature> _signatureView;

    /// <summary>Whether signatures have been discovered.</summary>
    private bool _loaded;

    /// <summary>Initializes a new instance of the <see cref="PackageDigitalSignatureManager"/> class.</summary>
    /// <param name="package">The package whose signatures are managed.</param>
    public PackageDigitalSignatureManager(Package package)
    {
        ArgumentNullException.ThrowIfNull(package);
        Package = package;
        _signatureView = _signatures.AsReadOnly();
        TransformMapping = new(StringComparer.Ordinal)
        {
            ["application/vnd.openxmlformats-package.relationships+xml"] = SignatureManifest.Canonicalization,
            [SignaturePackageIndex.SignatureContentType] = SignatureManifest.Canonicalization,
        };
    }

    /// <summary>Occurs for each signature that fails verification.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "WPF exposes this specific delegate type.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF exposes this specific delegate type.")]
    public event InvalidSignatureEventHandler? InvalidSignatureEvent;

    /// <summary>Gets the relationship identifying the package signature origin.</summary>
    public static string SignatureOriginRelationshipType => SignaturePackageIndex.OriginRelationshipType;

    /// <summary>Gets the default digest algorithm URI.</summary>
    public static string DefaultHashAlgorithm =>
        AppContext.TryGetSwitch("Switch.MS.Internal.UseSha1AsDefaultHashAlgorithmForDigitalSignatures", out var legacy) && legacy
            ? SignatureAlgorithms.Sha1
            : SignatureAlgorithms.Sha256;

    /// <summary>Gets whether recognized signature parts exist.</summary>
    public bool IsSigned
    {
        get
        {
            EnsureSignatures();
            return _signatures.Count != 0;
        }
    }

    /// <summary>Gets the live collection of recognized signatures.</summary>
    public ReadOnlyCollection<PackageDigitalSignature> Signatures
    {
        get
        {
            EnsureSignatures();
            return _signatureView;
        }
    }

    /// <summary>Gets the content type to canonicalization transform mapping.</summary>
    public Dictionary<string, string> TransformMapping
    {
        get;
    }

    /// <summary>Gets or sets the parent handle used by certificate selection.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2328", Justification = "WPF exposes the parent window as IntPtr.")]
    public IntPtr ParentWindow
    {
        get;
        set;
    }

    /// <summary>Gets or sets an optional certificate selector that returns null to cancel signing.</summary>
    public Func<IntPtr, X509Certificate?>? CertificateSelector
    {
        get;
        set;
    }

    /// <summary>Gets or sets the digest algorithm used for new signatures.</summary>
    public string HashAlgorithm
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            ArgumentException.ThrowIfNullOrEmpty(value);
            field = value;
        }
    } = DefaultHashAlgorithm;

    /// <summary>Gets or sets where new signatures embed their certificate.</summary>
    public CertificateEmbeddingOption CertificateOption
    {
        get;
        set
        {
            if (value is < CertificateEmbeddingOption.InCertificatePart or > CertificateEmbeddingOption.NotEmbedded)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            field = value;
        }
    }

    /// <summary>Gets or sets the OPC signing time format.</summary>
    public string TimeFormat
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!SignatureTimeFormat.IsValid(value))
            {
                throw new FormatException("Invalid signature time format.");
            }

            field = value;
        }
    } = SignatureTimeFormat.Default;

    /// <summary>Gets the discovered origin URI or its default when absent.</summary>
    public Uri SignatureOrigin => SignaturePackageIndex.FindOrigin(Package)?.Uri ?? SignaturePackageIndex.DefaultOriginUri;

    /// <summary>Gets the package being managed.</summary>
    internal Package Package
    {
        get;
    }

    /// <summary>Builds a certificate chain and returns its combined errors.</summary>
    /// <param name="certificate">The certificate to inspect.</param>
    /// <returns>The combined chain error flags.</returns>
    public static X509ChainStatusFlags VerifyCertificate(X509Certificate certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);
        using var chain = new X509Chain();
        using var copy = X509CertificateLoader.LoadCertificate(certificate.GetRawCertData());
        _ = chain.Build(copy);
        var result = X509ChainStatusFlags.NoError;
        foreach (var status in chain.ChainStatus)
        {
            result |= status.Status;
        }

        return result;
    }

    /// <summary>Selects a certificate and signs the specified parts.</summary>
    /// <param name="parts">Parts to sign.</param>
    /// <returns>The signature, or null when selection was canceled.</returns>
    public PackageDigitalSignature? Sign(IEnumerable<Uri> parts)
    {
        var certificate = SignatureCertificateSelector.Select(CertificateSelector, ParentWindow);
        return certificate is null ? null : Sign(parts, certificate);
    }

    /// <summary>Signs parts with the supplied certificate.</summary>
    /// <param name="parts">Parts to sign.</param>
    /// <param name="certificate">The certificate with its private key.</param>
    /// <returns>The newly persisted signature.</returns>
    public PackageDigitalSignature Sign(
        IEnumerable<Uri>? parts,
        X509Certificate certificate) =>
        Sign(parts, certificate, null);

    /// <summary>Signs package parts and selected relationships.</summary>
    /// <param name="parts">Parts to sign.</param>
    /// <param name="certificate">The certificate with its private key.</param>
    /// <param name="relationshipSelectors">Relationships to sign.</param>
    /// <returns>The newly persisted signature.</returns>
    public PackageDigitalSignature Sign(
        IEnumerable<Uri>? parts,
        X509Certificate certificate,
        IEnumerable<PackageRelationshipSelector>? relationshipSelectors) =>
        Sign(parts, certificate, relationshipSelectors, "idPackageSignature");

    /// <summary>Signs package content with a specified XML signature identifier.</summary>
    /// <param name="parts">Parts to sign.</param>
    /// <param name="certificate">The certificate with its private key.</param>
    /// <param name="relationshipSelectors">Relationships to sign.</param>
    /// <param name="signatureId">The XML signature identifier.</param>
    /// <returns>The newly persisted signature.</returns>
    public PackageDigitalSignature Sign(
        IEnumerable<Uri>? parts,
        X509Certificate certificate,
        IEnumerable<PackageRelationshipSelector>? relationshipSelectors,
        string? signatureId) =>
        Sign(parts, certificate, relationshipSelectors, signatureId, null, null);

    /// <summary>Signs package content and custom XML objects.</summary>
    /// <param name="parts">Parts to sign.</param>
    /// <param name="certificate">The certificate with its private key.</param>
    /// <param name="relationshipSelectors">Relationships to sign.</param>
    /// <param name="signatureId">The XML signature identifier.</param>
    /// <param name="signatureObjects">Additional XML objects.</param>
    /// <param name="objectReferences">References authenticating custom objects.</param>
    /// <returns>The newly persisted signature.</returns>
    public PackageDigitalSignature Sign(
        IEnumerable<Uri>? parts,
        X509Certificate certificate,
        IEnumerable<PackageRelationshipSelector>? relationshipSelectors,
        string? signatureId,
        IEnumerable<DataObject>? signatureObjects,
        IEnumerable<Reference>? objectReferences)
    {
        EnsureWritable();
        ArgumentNullException.ThrowIfNull(certificate);
        var partList = CopyItems(parts);
        var selectors = CopyItems(relationshipSelectors);
        var objects = CopyItems(signatureObjects);
        var references = CopyItems(objectReferences);
        if ((parts is null && selectors.Count == 0) ||
            partList.Count + selectors.Count + objects.Count + references.Count == 0)
        {
            throw new ArgumentException("There is nothing to sign.");
        }

        signatureId = string.IsNullOrEmpty(signatureId) ? "packageSignature" : signatureId;
        ValidateSignatureId(signatureId);

        ValidateSigningContent(partList, objects);

        EnsureSignatures();
        var origin = SignaturePackageIndex.EnsureOrigin(Package);
        var signatureUri = PackUriHelper.CreatePartUri(new($"/package/services/digital-signature/xml-signature/{Guid.NewGuid():N}.psdsxs", UriKind.Relative));
        var relationship = origin.CreateRelationship(signatureUri, TargetMode.Internal, SignaturePackageIndex.SignatureRelationshipType);
        try
        {
            Package.Flush();
            var envelope = PackageDigitalSignature.CreateSignature(this, partList, selectors, certificate, signatureId, objects, references);
            var part = Package.CreatePart(signatureUri, SignaturePackageIndex.SignatureContentType);
            using (var output = part.GetStream(FileMode.Create, FileAccess.Write))
            {
                SignatureXmlCodec.Serialize(output, envelope);
            }

            EmbedCertificate(part, certificate);

            var signature = new PackageDigitalSignature(this, part);
            Package.Flush();
            _signatures.Add(signature);
            return signature;
        }
        catch
        {
            origin.DeleteRelationship(relationship.Id);
            if (Package.PartExists(signatureUri))
            {
                Package.DeletePart(signatureUri);
            }

            if (_signatures.Count == 0)
            {
                SignaturePackageIndex.RemoveOrigin(Package, origin);
            }

            Package.Flush();
            throw;
        }
    }

    /// <summary>Selects a certificate and signs all existing signatures.</summary>
    /// <returns>The countersignature, or null when selection was canceled.</returns>
    public PackageDigitalSignature? Countersign()
    {
        if (!IsSigned)
        {
            throw new InvalidOperationException(UnsignedPackageMessage);
        }

        var certificate = SignatureCertificateSelector.Select(CertificateSelector, ParentWindow);
        return certificate is null ? null : Countersign(certificate);
    }

    /// <summary>Signs all recognized signature parts.</summary>
    /// <param name="certificate">The certificate with its private key.</param>
    /// <returns>The countersignature.</returns>
    public PackageDigitalSignature Countersign(X509Certificate certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);
        if (!IsSigned)
        {
            throw new InvalidOperationException(UnsignedPackageMessage);
        }

        return Sign(GetSignatureUris(), certificate);
    }

    /// <summary>Signs a specified set of signature parts.</summary>
    /// <param name="certificate">The certificate with its private key.</param>
    /// <param name="signatures">Signature part URIs.</param>
    /// <returns>The countersignature.</returns>
    public PackageDigitalSignature Countersign(X509Certificate certificate, IEnumerable<Uri> signatures)
    {
        ArgumentNullException.ThrowIfNull(certificate);
        ArgumentNullException.ThrowIfNull(signatures);
        if (!IsSigned)
        {
            throw new InvalidOperationException(UnsignedPackageMessage);
        }

        var uris = CopyItems(signatures);
        foreach (var uri in uris)
        {
            if (Package.GetPart(uri).ContentType != SignaturePackageIndex.SignatureContentType)
            {
                throw new ArgumentException("Only signature parts can be countersigned.", nameof(signatures));
            }
        }

        return Sign(uris, certificate);
    }

    /// <summary>Verifies recognized signatures and raises failure events.</summary>
    /// <param name="exitOnFailure">Whether to stop after the first failure.</param>
    /// <returns>The last failure, success, or not signed.</returns>
    public VerifyResult VerifySignatures(bool exitOnFailure)
    {
        EnsureSignatures();
        var result = _signatures.Count == 0 ? VerifyResult.NotSigned : VerifyResult.Success;
        for (var index = 0; index < _signatures.Count; index++)
        {
            var signature = _signatures[index];
            var current = signature.Verify();
            if (current == VerifyResult.Success)
            {
                continue;
            }

            result = current;
            InvalidSignatureEvent?.Invoke(this, new SignatureVerificationEventArgs(signature, current));
            if (exitOnFailure)
            {
                break;
            }
        }

        return result;
    }

    /// <summary>Finds a recognized signature by part URI.</summary>
    /// <param name="signatureUri">The signature part URI.</param>
    /// <returns>The matching signature or null.</returns>
    public PackageDigitalSignature? GetSignature(Uri signatureUri)
    {
        ArgumentNullException.ThrowIfNull(signatureUri);
        EnsureSignatures();
        foreach (var signature in _signatures)
        {
            if (PackUriHelper.ComparePartUri(signature.SignaturePart.Uri, signatureUri) == 0)
            {
                return signature;
            }
        }

        return null;
    }

    /// <summary>Removes a signature and its unshared embedded certificate.</summary>
    /// <param name="signatureUri">The signature part URI.</param>
    public void RemoveSignature(Uri signatureUri)
    {
        EnsureWritable();
        ArgumentNullException.ThrowIfNull(signatureUri);
        var signature = GetSignature(signatureUri);
        if (signature is null)
        {
            return;
        }

        var origin = SignaturePackageIndex.FindOrigin(Package)!;
        SignatureCertificateStore.Remove(Package, signature.SignaturePart, GetSignatureParts());
        foreach (var relation in CopyItems(origin.GetRelationshipsByType(SignaturePackageIndex.SignatureRelationshipType)))
        {
            if (PackUriHelper.ComparePartUri(PackUriHelper.ResolvePartUri(relation.SourceUri, relation.TargetUri), signatureUri) == 0)
            {
                origin.DeleteRelationship(relation.Id);
            }
        }

        Package.DeletePart(signatureUri);
        signature.Invalidate();
        _ = _signatures.Remove(signature);
        if (_signatures.Count != 0)
        {
            return;
        }

        SignaturePackageIndex.RemoveOrigin(Package, origin);
    }

    /// <summary>Removes recognized signatures, certificates and their origin.</summary>
    public void RemoveAllSignatures()
    {
        EnsureWritable();
        EnsureSignatures();
        foreach (var signature in CopyItems(_signatures))
        {
            RemoveSignature(signature.SignaturePart.Uri);
        }
    }

    /// <summary>Checks an XML signature identifier.</summary>
    /// <param name="signatureId">The identifier to validate.</param>
    private static void ValidateSignatureId(string signatureId)
    {
        try
        {
            _ = XmlConvert.VerifyNCName(signatureId);
        }
        catch (XmlException exception)
        {
            throw new ArgumentException("Invalid XML signature identifier.", nameof(signatureId), exception);
        }
    }

    /// <summary>Copies an optional sequence.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="items">The sequence to copy.</param>
    /// <returns>The copied items.</returns>
    private static List<T> CopyItems<T>(IEnumerable<T>? items)
    {
        return items is null ? [] : new(items);
    }

    /// <summary>Embeds a certificate when requested.</summary>
    /// <param name="part">The signature part.</param>
    /// <param name="certificate">The signing certificate.</param>
    private void EmbedCertificate(PackagePart part, X509Certificate certificate)
    {
        if (CertificateOption != CertificateEmbeddingOption.InCertificatePart)
        {
            return;
        }

        if (certificate is X509Certificate2 certificate2)
        {
            _ = SignatureCertificateStore.Embed(Package, part, certificate2);
            return;
        }

        using var converted = X509CertificateLoader.LoadCertificate(certificate.GetRawCertData());
        _ = SignatureCertificateStore.Embed(Package, part, converted);
    }

    /// <summary>Validates signed objects and package parts.</summary>
    /// <param name="partList">The parts to sign.</param>
    /// <param name="objects">The XML objects to sign.</param>
    private void ValidateSigningContent(List<Uri> partList, List<DataObject> objects)
    {
        HashSet<string?> ids = [with(StringComparer.Ordinal), "idPackageObject"];
        foreach (var item in objects)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (!ids.Add(item.Id))
            {
                throw new ArgumentException("XML object identifiers must be unique.", "signatureObjects");
            }
        }

        foreach (var uri in partList)
        {
            ArgumentNullException.ThrowIfNull(uri);
            if (!Package.PartExists(uri))
            {
                throw new ArgumentException("A part to sign does not exist.", "parts");
            }
        }
    }

    /// <summary>Gets signature part URIs.</summary>
    /// <returns>The current signature URIs.</returns>
    private List<Uri> GetSignatureUris()
    {
        List<Uri> result = [];
        foreach (var signature in _signatures)
        {
            result.Add(signature.SignaturePart.Uri);
        }

        return result;
    }

    /// <summary>Gets signature parts.</summary>
    /// <returns>The current signature parts.</returns>
    private IEnumerable<PackagePart> GetSignatureParts()
    {
        foreach (var signature in _signatures)
        {
            yield return signature.SignaturePart;
        }
    }

    /// <summary>Discovers signatures once.</summary>
    private void EnsureSignatures()
    {
        if (_loaded)
        {
            return;
        }

        var origin = SignaturePackageIndex.FindOrigin(Package);
        if (origin is not null)
        {
            foreach (var part in SignaturePackageIndex.GetSignatureParts(origin))
            {
                _signatures.Add(new(this, part));
            }
        }

        _loaded = true;
    }

    /// <summary>Checks package write access.</summary>
    private void EnsureWritable()
    {
        if (Package.FileOpenAccess != FileAccess.Read)
        {
            return;
        }

        throw new InvalidOperationException("The package is read only.");
    }
}
