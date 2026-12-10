// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsDigitalSignature.cs.
using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.IO.Packaging;
using System.Security.Cryptography.X509Certificates;
using System.Xml;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents a digital signature over the content of an XPS document.</summary>
[SuppressMessage("Design", "SST2016", Justification = "WPF declares these members as DateTime.")]
public class XpsDigitalSignature
{
    /// <summary>The content types of parts a signature may leave out or include without changing what it signs.</summary>
    private static readonly FrozenSet<string> OptionalSignedContentTypes = new[]
    {
        "application/vnd.openxmlformats-package.core-properties+xml",
        XpsNames.PrintTicketContentType,
        "application/vnd.openxmlformats-package.digital-signature-origin",
        "application/vnd.openxmlformats-package.digital-signature-certificate",
        "application/vnd.ms-package.xps-discard-control+xml",
        XpsNames.StoryFragmentsContentType,
        "application/vnd.openxmlformats-package.relationships+xml",
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>The document the signature belongs to.</summary>
    private readonly XpsDocument _document;

    /// <summary>Initializes a new instance of the <see cref="XpsDigitalSignature"/> class.</summary>
    /// <param name="packageSignature">The package signature.</param>
    /// <param name="package">The document the signature belongs to.</param>
    public XpsDigitalSignature(PackageDigitalSignature packageSignature, XpsDocument package)
    {
        PackageSignature = packageSignature;
        _document = package;
    }

    /// <summary>Gets a value indicating whether the signature covers the core properties relationship, so that changing the properties breaks it.</summary>
    public bool DocumentPropertiesRestricted => SignsRelationship(XpsDocument.PackageRootUri, XpsNames.CorePropertiesRelationship);

    /// <summary>Gets the identifier of the signature, which refers to a signature definition, or null when the signature has none.</summary>
    public Guid? Id =>
        ReadSignatureId() is { } id && Guid.TryParse(XmlConvert.DecodeName(id), out var parsed) ? parsed : null;

    /// <summary>Gets a value indicating whether the signer's certificate is stored in the package.</summary>
    public bool IsCertificateAvailable => PackageSignature.CertificateEmbeddingOption == CertificateEmbeddingOption.InCertificatePart;

    /// <summary>Gets a value indicating whether the signature covers the signature origin, so that adding a signature breaks it.</summary>
    public bool SignatureOriginRestricted => SignsRelationship(_document.CurrentXpsManager.GetSignatureOriginUri(), XpsNames.DigitalSignatureRelationship);

    /// <summary>Gets the URI that identifies the kind of signature.</summary>
    public string SignatureType => PackageSignature.SignatureType;

    /// <summary>Gets the encrypted hash value of the signature.</summary>
    public byte[] SignatureValue => PackageSignature.SignatureValue;

    /// <summary>Gets the fixed document sequence when the signature covers every part and relationship of it, or null.</summary>
    public IXpsFixedDocumentSequenceReader SignedDocumentSequence
    {
        get
        {
            if (_document.FixedDocumentSequenceReader is not { } sequence)
            {
                return null;
            }

            var dependents = new Dictionary<Uri, Uri>();
            var selectors = new List<PackageRelationshipSelector>();
            _document.CollectSelfAndDependents(dependents, selectors, XpsDigSigPartAlteringRestrictions.None);
            var signedParts = PackageSignature.SignedParts;
            return Covers(signedParts, dependents.Keys) && Covers(dependents.Keys, signedParts) && SignsEvery(selectors) ? sequence : null;
        }
    }

    /// <summary>Gets the certificate of the signer.</summary>
    public X509Certificate SignerCertificate => PackageSignature.Signer;

    /// <summary>Gets the date and time of signing.</summary>
    public DateTime SigningTime => PackageSignature.SigningTime;

    /// <summary>Gets the package signature.</summary>
    internal PackageDigitalSignature PackageSignature { get; }

    /// <summary>Checks the chain of trust of a certificate.</summary>
    /// <param name="certificate">The certificate to check.</param>
    /// <returns>The status of the certificate chain.</returns>
    public static X509ChainStatusFlags VerifyCertificate(X509Certificate certificate) => PackageDigitalSignatureManager.VerifyCertificate(certificate);

    /// <summary>Verifies the signature with the certificate stored in the package.</summary>
    /// <returns>The result of the verification.</returns>
    public VerifyResult Verify() => PackageSignature.Verify();

    /// <summary>Verifies the signature with a given certificate.</summary>
    /// <param name="certificate">The certificate of the signer.</param>
    /// <returns>The result of the verification.</returns>
    public VerifyResult Verify(X509Certificate certificate) => PackageSignature.Verify(certificate);

    /// <summary>Checks the chain of trust of the signer's certificate.</summary>
    /// <returns>The status of the certificate chain.</returns>
    public X509ChainStatusFlags VerifyCertificate() => VerifyCertificate(PackageSignature.Signer);

    /// <summary>Reads the Id attribute of the signature element from the signature part, without creating the native signature object.</summary>
    /// <returns>The attribute value, or null when the element has none.</returns>
    private string ReadSignatureId()
    {
        using var stream = PackageSignature.SignaturePart.GetStream(FileMode.Open, FileAccess.Read);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CloseInput = false });
        return reader.MoveToContent() == XmlNodeType.Element ? reader.GetAttribute(nameof(Id)) : null;
    }

    /// <summary>Determines whether the signature covers the relationships of a type from a source.</summary>
    /// <param name="sourceUri">The source of the relationships.</param>
    /// <param name="relationshipType">The relationship type.</param>
    /// <returns>Whether the signature has such a relationship selector.</returns>
    private bool SignsRelationship(Uri sourceUri, string relationshipType)
    {
        foreach (var selector in PackageSignature.SignedRelationshipSelectors)
        {
            if (selector.SourceUri == sourceUri && selector.SelectionCriteria == relationshipType)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether a set of parts holds every part of another set, ignoring parts that are optional to sign.</summary>
    /// <param name="containing">The set that should hold the parts.</param>
    /// <param name="contained">The parts to look for.</param>
    /// <returns>Whether every required part is held.</returns>
    private bool Covers(ICollection<Uri> containing, ICollection<Uri> contained)
    {
        var known = new HashSet<Uri>(containing);
        var package = _document.CurrentXpsManager.OpenPackage();
        foreach (var uri in contained)
        {
            if (!known.Contains(uri) && !OptionalSignedContentTypes.Contains(package.GetPart(uri).ContentType))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether the signature covers every relationship selector of a list.</summary>
    /// <param name="selectors">The selectors the document content needs.</param>
    /// <returns>Whether every selector is signed.</returns>
    private bool SignsEvery(List<PackageRelationshipSelector> selectors)
    {
        foreach (var selector in selectors)
        {
            if (!SignsRelationship(selector.SourceUri, selector.SelectionCriteria))
            {
                return false;
            }
        }

        return true;
    }
}
