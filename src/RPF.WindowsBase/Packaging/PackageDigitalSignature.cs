// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace System.IO.Packaging;

/// <summary>Exposes a package XML signature and the content it authenticates.</summary>
public class PackageDigitalSignature
{
    /// <summary>The OPC time format field name.</summary>
    private const string FormatElement = "Format";

    /// <summary>The OPC time value field name.</summary>
    private const string ValueElement = "Value";

    /// <summary>The number of required OPC time fields.</summary>
    private const int TimeFieldCount = 2;

    /// <summary>The signature property target attribute.</summary>
    private const string TargetAttribute = "Target";

    /// <summary>The owning manager.</summary>
    private readonly PackageDigitalSignatureManager _manager;

    /// <summary>The signature XML part.</summary>
    private readonly PackagePart _part;

    /// <summary>The signature envelope read from the part.</summary>
    private SignatureEnvelope? _envelope;

    /// <summary>The native signature object that <see cref="Signature"/> handed out; its content is read back while it is held.</summary>
    private Signature? _published;

    /// <summary>Whether the signature was removed.</summary>
    private bool _invalidated;

    /// <summary>Initializes a new instance of the <see cref="PackageDigitalSignature"/> class.</summary>
    /// <param name="manager">The manager.</param>
    /// <param name="part">The part.</param>
    internal PackageDigitalSignature(PackageDigitalSignatureManager manager, PackagePart part)
    {
        _manager = manager;
        _part = part;
    }

    /// <summary>Gets the authenticated package part URIs.</summary>
    public ReadOnlyCollection<Uri> SignedParts
    {
        get
        {
            var result = new List<Uri>();
            foreach (var entry in Entries)
            {
                if (!entry.IsRelationshipEntry)
                {
                    result.Add(entry.PartUri);
                }
            }

            return result.AsReadOnly();
        }
    }

    /// <summary>Gets the authenticated relationship selections.</summary>
    public ReadOnlyCollection<PackageRelationshipSelector> SignedRelationshipSelectors
    {
        get
        {
            var result = new List<PackageRelationshipSelector>();
            foreach (var entry in Entries)
            {
                result.AddRange(entry.RelationshipSelectors);
            }

            return result.AsReadOnly();
        }
    }

    /// <summary>Gets the part containing the signature XML.</summary>
    public PackagePart SignaturePart
    {
        get
        {
            ThrowIfInvalidated();
            return _part;
        }
    }

    /// <summary>Gets the embedded signing certificate, or null.</summary>
    public X509Certificate? Signer
    {
        get
        {
            ThrowIfInvalidated();
            var certificate = SignatureCertificateStore.Read(_manager.Package, _part);
            return certificate ?? Envelope.ReadEmbeddedCertificate();
        }
    }

    /// <summary>Gets the signer supplied creation time, which is not a trusted timestamp.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2016:Use DateTimeOffset", Justification = "WPF public API requires DateTime for SigningTime.")]
    public DateTime SigningTime => SignatureTimeFormat.Parse(GetTimeElement(ValueElement).InnerText, TimeFormat);

    /// <summary>Gets the OPC time format recorded by the signer.</summary>
    public string TimeFormat
    {
        get
        {
            var format = GetTimeElement(FormatElement).InnerText;
            _ = SignatureTimeFormat.Parse(GetTimeElement(ValueElement).InnerText, format);
            return format;
        }
    }

    /// <summary>Gets the signature bytes.</summary>
    public byte[] SignatureValue => Envelope.SignatureValue;

    /// <summary>Gets the XML signature content type.</summary>
    public string SignatureType
    {
        get
        {
            ThrowIfInvalidated();
            return SignaturePackageIndex.SignatureContentType;
        }
    }

    /// <summary>Gets or sets the native XML signature, persisting replacements immediately.</summary>
    /// <remarks>
    /// Reading creates a <see cref="Signature"/> with <c>Signature.LoadXml</c>, which System.Security.Cryptography.Xml
    /// does not support under trimming or Native AOT. Verifying, signing and the other members of this class do not read
    /// it, so they work in such an application.
    /// </remarks>
    public Signature Signature
    {
        [RequiresUnreferencedCode("Signature.LoadXml creates the transforms and key information clauses it finds by algorithm name.")]
        [RequiresDynamicCode("Signature.LoadXml creates the transforms and key information clauses it finds by algorithm name.")]
        get
        {
            ThrowIfInvalidated();
            return _published ??= SignatureXmlBridge.ToSignature(Envelope);
        }

        set
        {
            ThrowIfInvalidated();
            ArgumentNullException.ThrowIfNull(value);
            using var stream = _part.GetStream(FileMode.Create, FileAccess.Write);
            SignatureXmlCodec.Serialize(stream, SignatureXmlBridge.Export(value, ReferenceEquals(value, _published) ? _envelope?.Root : null));
            _published = null;
            _envelope = null;
        }
    }

    /// <summary>Gets where the certificate is embedded.</summary>
    public CertificateEmbeddingOption CertificateEmbeddingOption
    {
        get
        {
            ThrowIfInvalidated();
            if (SignatureCertificateStore.FindPart(_manager.Package, _part) is not null)
            {
                return CertificateEmbeddingOption.InCertificatePart;
            }

            return Signer is null ? CertificateEmbeddingOption.NotEmbedded : CertificateEmbeddingOption.InSignaturePart;
        }
    }

    /// <summary>Gets the signature envelope: the persisted XML, or the content of the signature object handed out by <see cref="Signature"/>.</summary>
    private SignatureEnvelope Envelope
    {
        get
        {
            ThrowIfInvalidated();
            if (_published is not null)
            {
                return SignatureEnvelope.Load(SignatureXmlBridge.Export(_published, _envelope?.Root));
            }

            if (_envelope is null)
            {
                using var stream = _part.GetStream(FileMode.Open, FileAccess.Read);
                _envelope = SignatureXmlCodec.Parse(stream);
            }

            return _envelope;
        }
    }

    /// <summary>Gets the parsed manifest entries.</summary>
    private IReadOnlyList<SignatureManifest.Entry> Entries
    {
        get
        {
            var packageObject = SignatureXmlCodec.GetPackageObject(Envelope);
            if (packageObject.ChildNodes.Count != 2)
            {
                throw new XmlException("A package object requires exactly a manifest and signature properties.");
            }

            _ = SigningTime;
            var manifest = FindElement(packageObject, "Manifest", SignatureManifest.Namespace);
            return SignatureManifest.Parse(manifest);
        }
    }

    /// <summary>Returns the canonicalization transforms recorded for a part.</summary>
    /// <param name="partName">The authenticated part URI.</param>
    /// <returns>A separate list of transform URIs.</returns>
    public List<string> GetPartTransformList(Uri partName)
    {
        ThrowIfInvalidated();
        ArgumentNullException.ThrowIfNull(partName);
        foreach (var entry in Entries)
        {
            if (PackUriHelper.ComparePartUri(entry.PartUri, partName) == 0)
            {
                return new(entry.Transforms);
            }
        }

        return [];
    }

    /// <summary>Verifies using the embedded certificate without checking certificate trust.</summary>
    /// <returns>The verification result.</returns>
    public VerifyResult Verify()
    {
        ThrowIfInvalidated();
        var signer = Signer;
        return signer is null ? VerifyResult.CertificateRequired : Verify(signer);
    }

    /// <summary>Verifies authenticated bytes using the supplied certificate.</summary>
    /// <param name="signingCertificate">The certificate containing the verification key.</param>
    /// <returns>The verification result.</returns>
    public VerifyResult Verify(X509Certificate signingCertificate)
    {
        ThrowIfInvalidated();
        ArgumentNullException.ThrowIfNull(signingCertificate);
        var entries = Entries;
        foreach (var entry in entries)
        {
            if (!entry.IsRelationshipEntry && !_manager.Package.PartExists(entry.PartUri))
            {
                return VerifyResult.ReferenceNotFound;
            }
        }

        using var certificate = X509CertificateLoader.LoadCertificate(signingCertificate.GetRawCertData());
        using AsymmetricAlgorithm? key = (AsymmetricAlgorithm?)certificate.GetRSAPublicKey() ?? (AsymmetricAlgorithm?)certificate.GetDSAPublicKey() ?? certificate.GetECDsaPublicKey();
        return key is null || !SignatureXmlCodec.Verify(Envelope, key) ? VerifyResult.InvalidSignature : VerifyEntries(entries);
    }

    /// <summary>Authenticates package manifest and custom XML objects.</summary>
    /// <param name="manager">The manager.</param>
    /// <param name="parts">The parts.</param>
    /// <param name="selectors">The selectors.</param>
    /// <param name="certificate">The certificate.</param>
    /// <param name="signatureId">The signatureId.</param>
    /// <param name="objects">The objects.</param>
    /// <param name="references">The references.</param>
    /// <returns>The operation result.</returns>
    internal static SignatureEnvelope CreateSignature(
        PackageDigitalSignatureManager manager,
        IReadOnlyList<Uri> parts,
        IReadOnlyList<PackageRelationshipSelector> selectors,
        X509Certificate certificate,
        string signatureId,
        IReadOnlyList<DataObject> objects,
        IReadOnlyList<Reference> references)
    {
        var entries = new List<SignatureManifest.Entry>();
        foreach (var uri in parts)
        {
            var part = manager.Package.GetPart(uri);
            IReadOnlyList<string> transforms = manager.TransformMapping.TryGetValue(part.ContentType, out var transform) ? [transform] : [];
            var entry = new SignatureManifest.Entry(uri, part.ContentType, manager.HashAlgorithm, [], transforms, []);
            entries.Add(entry with { DigestValue = SignatureAlgorithms.ComputeDigest(manager.HashAlgorithm, ReadEntry(manager.Package, entry)) });
        }

        var groups = new Dictionary<Uri, List<PackageRelationshipSelector>>();
        foreach (var selector in selectors)
        {
            var uri = PackUriHelper.GetRelationshipPartUri(selector.SourceUri);
            ref var group = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(groups, uri, out _);
            group ??= [];
            group.Add(selector);
        }

        foreach (var group in groups)
        {
            var entry = new SignatureManifest.Entry(
                group.Key,
                "application/vnd.openxmlformats-package.relationships+xml",
                manager.HashAlgorithm,
                [],
                [SignatureManifest.RelationshipTransform, SignatureManifest.Canonicalization],
                group.Value);
            entries.Add(entry with { DigestValue = SignatureAlgorithms.ComputeDigest(manager.HashAlgorithm, ReadEntry(manager.Package, entry)) });
        }

        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        var properties = CreateTimeProperties(document, manager.TimeFormat, signatureId);
        var envelope = SignatureEnvelope.Create(
            signatureId,
            SignatureManifest.Serialize(document, entries),
            properties,
            manager.HashAlgorithm,
            objects,
            references,
            manager.CertificateOption == CertificateEmbeddingOption.InSignaturePart ? certificate : null);
        CompleteSignature(envelope, certificate);

        // As with SignedXml, the references of the application receive their digests.
        for (var index = 0; index < references.Count; index++)
        {
            references[index].DigestValue = envelope.References[index + 1].DigestValue;
        }

        return envelope;
    }

    /// <summary>Marks this signature as removed.</summary>
    internal void Invalidate() => _invalidated = true;

    /// <summary>Signs the envelope with the private key of the certificate.</summary>
    /// <param name="envelope">The signature envelope.</param>
    /// <param name="certificate">The signing certificate.</param>
    private static void CompleteSignature(SignatureEnvelope envelope, X509Certificate certificate)
    {
        if (certificate is X509Certificate2 certificate2)
        {
            SignWithPrivateKey(envelope, certificate2);
        }
        else
        {
            using var converted = X509CertificateLoader.LoadCertificate(certificate.GetRawCertData());
            SignWithPrivateKey(envelope, converted);
        }
    }

    /// <summary>Creates the OPC signing time property.</summary>
    /// <param name="document">The owner document.</param>
    /// <param name="timeFormat">The OPC time format.</param>
    /// <param name="signatureId">The signature identifier.</param>
    /// <returns>The signature properties element.</returns>
    private static XmlElement CreateTimeProperties(XmlDocument document, string timeFormat, string signatureId)
    {
        var properties = document.CreateElement("SignatureProperties", SignatureManifest.Namespace);
        var property = document.CreateElement("SignatureProperty", SignatureManifest.Namespace);
        property.SetAttribute("Id", "idSignatureTime");
        property.SetAttribute(TargetAttribute, $"#{signatureId}");
        var time = document.CreateElement("SignatureTime", SignatureManifest.OpcNamespace);
        var format = document.CreateElement(FormatElement, SignatureManifest.OpcNamespace);
        format.InnerText = timeFormat;
        _ = time.AppendChild(format);
        var value = document.CreateElement(ValueElement, SignatureManifest.OpcNamespace);
        value.InnerText = SignatureTimeFormat.Format(TimeProvider.System.GetLocalNow().DateTime, timeFormat);
        _ = time.AppendChild(value);
        _ = property.AppendChild(time);
        _ = properties.AppendChild(property);
        return properties;
    }

    /// <summary>Chooses the digest that the signature method of a key uses.</summary>
    /// <param name="key">The signing key.</param>
    /// <param name="digest">The digest of the package reference.</param>
    /// <returns>The package digest for DSA keys, and SHA-2 digests, defaulting to SHA-256, for RSA and ECDSA keys.</returns>
    private static string SelectDigest(AsymmetricAlgorithm key, string digest)
    {
        if (key is DSA)
        {
            return digest;
        }

        var matches = digest is SignatureAlgorithms.Sha256 or SignatureAlgorithms.Sha384 or SignatureAlgorithms.Sha512
            && System.Windows.BaseCompatibilityPreferences.MatchPackageSignatureMethodToPackagePartDigestMethod;
        return matches ? digest : SignatureAlgorithms.Sha256;
    }

    /// <summary>Signs with the certificate private key.</summary>
    /// <param name="envelope">The signature envelope.</param>
    /// <param name="certificate">The certificate.</param>
    private static void SignWithPrivateKey(SignatureEnvelope envelope, X509Certificate2 certificate)
    {
        using AsymmetricAlgorithm key = (AsymmetricAlgorithm?)certificate.GetRSAPrivateKey() ?? (AsymmetricAlgorithm?)certificate.GetDSAPrivateKey() ?? certificate.GetECDsaPrivateKey()
            ?? throw new CryptographicException("The signing certificate has no supported private key.");

        envelope.SetSignatureMethod(SignatureAlgorithms.GetSignatureMethod(key, SelectDigest(key, envelope.References[0].DigestMethod)));
        try
        {
            SignatureXmlCodec.Sign(envelope, key);
        }
        catch (CryptographicException) when (key is RSA && System.Windows.BaseCompatibilityPreferences.MatchPackageSignatureMethodToPackagePartDigestMethod)
        {
            System.Windows.BaseCompatibilityPreferences.MatchPackageSignatureMethodToPackagePartDigestMethod = false;
            envelope.SetSignatureMethod(SignatureAlgorithms.RsaSha256);
            SignatureXmlCodec.Sign(envelope, key);
        }
    }

    /// <summary>Reads and transforms the authenticated bytes of a manifest entry.</summary>
    /// <param name="package">The package.</param>
    /// <param name="entry">The authenticated entry.</param>
    /// <returns>The transformed bytes.</returns>
    private static byte[] ReadEntry(Package package, SignatureManifest.Entry entry)
    {
        if (entry.IsRelationshipEntry)
        {
            return SignatureRelationshipTransform.Transform(package, entry.RelationshipSelectors, HasTransform(entry.Transforms, SignatureManifest.CanonicalizationWithComments));
        }

        using var input = package.GetPart(entry.PartUri).GetStream(FileMode.Open, FileAccess.Read);
        using var bytes = new MemoryStream();
        input.CopyTo(bytes);
        var result = bytes.ToArray();
        foreach (var algorithm in entry.Transforms)
        {
            if (!SignatureManifest.IsSupportedCanonicalization(algorithm))
            {
                throw new InvalidOperationException("Unsupported canonicalization transform.");
            }

            result = SignatureCanonicalizer.Canonicalize(result, algorithm == SignatureManifest.CanonicalizationWithComments);
        }

        return result;
    }

    /// <summary>Finds the unique package signing time property, allowing custom properties.</summary>
    /// <param name="properties">The XML signature properties.</param>
    /// <returns>The package signing time property.</returns>
    private static XmlElement FindTimeProperty(XmlElement properties)
    {
        var matches = new List<XmlElement>();
        foreach (XmlNode node in properties.ChildNodes)
        {
            if (node is not XmlElement element || element.LocalName != "SignatureProperty" || element.NamespaceURI != SignatureManifest.Namespace)
            {
                throw new XmlException("Invalid signature property element.");
            }

            if (element.GetAttribute("Id") == "idSignatureTime")
            {
                matches.Add(element);
            }
        }

        return matches.Count == 1 ? matches[0] : throw new XmlException("Exactly one signature time property is required.");
    }

    /// <summary>Validates the OPC signature time element shape.</summary>
    /// <param name="time">The signature time element.</param>
    private static void ValidateTimeElement(XmlElement time)
    {
        RequireNoAttributes(time);
        var count = 0;
        foreach (XmlNode node in time.ChildNodes)
        {
            if (node is not XmlElement element || element.NamespaceURI != SignatureManifest.OpcNamespace || element.LocalName is not (FormatElement or ValueElement))
            {
                throw new XmlException("Invalid signature time element.");
            }

            RequireNoAttributes(element);
            foreach (XmlNode content in element.ChildNodes)
            {
                if (content is XmlElement)
                {
                    throw new XmlException("Signature time fields require text content.");
                }
            }

            count++;
        }

        if (count == TimeFieldCount)
        {
            return;
        }

        throw new XmlException("Signature time requires a format and value.");
    }

    /// <summary>Rejects attributes other than namespace declarations.</summary>
    /// <param name="element">The element to validate.</param>
    private static void RequireNoAttributes(XmlElement element)
    {
        foreach (XmlAttribute attribute in element.Attributes)
        {
            if (attribute.NamespaceURI != "http://www.w3.org/2000/xmlns/")
            {
                throw new XmlException("Unexpected signature time attribute.");
            }
        }
    }

    /// <summary>Finds a unique child with the required qualified name.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="name">The name.</param>
    /// <param name="xmlNamespace">The xmlNamespace.</param>
    /// <returns>The operation result.</returns>
    private static XmlElement FindElement(XmlElement parent, string name, string xmlNamespace)
    {
        XmlElement? result = null;
        foreach (XmlNode node in parent.ChildNodes)
        {
            if (node is XmlElement element && element.LocalName == name && element.NamespaceURI == xmlNamespace)
            {
                if (result is not null)
                {
                    throw new XmlException("Duplicate signature element.");
                }

                result = element;
            }
        }

        return result ?? throw new XmlException("Required signature element is missing.");
    }

    /// <summary>Finds a transform without exposing mutable manifest storage.</summary>
    /// <param name="transforms">The transforms.</param>
    /// <param name="algorithm">The algorithm.</param>
    /// <returns>The operation result.</returns>
    private static bool HasTransform(IReadOnlyList<string> transforms, string algorithm)
    {
        foreach (var transform in transforms)
        {
            if (transform == algorithm)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks package bytes against the authenticated manifest.</summary>
    /// <param name="entries">The manifest entries.</param>
    /// <returns>The package digest verification result.</returns>
    private VerifyResult VerifyEntries(IReadOnlyList<SignatureManifest.Entry> entries)
    {
        foreach (var entry in entries)
        {
            if (!entry.IsRelationshipEntry && !_manager.Package.PartExists(entry.PartUri))
            {
                return VerifyResult.ReferenceNotFound;
            }

            if (!entry.IsRelationshipEntry && !string.Equals(_manager.Package.GetPart(entry.PartUri).ContentType, entry.ContentType, StringComparison.Ordinal))
            {
                return VerifyResult.InvalidSignature;
            }

            var bytes = ReadEntry(_manager.Package, entry);
            if (!SignatureAlgorithms.VerifyDigest(entry.DigestAlgorithm, bytes, entry.DigestValue))
            {
                return VerifyResult.InvalidSignature;
            }
        }

        return VerifyResult.Success;
    }

    /// <summary>Reads a field from the OPC signature time property.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The operation result.</returns>
    private XmlElement GetTimeElement(string name)
    {
        var envelope = Envelope;
        var packageObject = SignatureXmlCodec.GetPackageObject(envelope);
        var properties = FindElement(packageObject, "SignatureProperties", SignatureManifest.Namespace);
        var property = FindTimeProperty(properties);
        if (!property.HasAttribute(TargetAttribute) || (property.GetAttribute(TargetAttribute) is { Length: > 0 } target && target != $"#{envelope.Id}"))
        {
            throw new XmlException("Invalid signature time property identifier or target.");
        }

        var time = FindElement(property, "SignatureTime", SignatureManifest.OpcNamespace);
        ValidateTimeElement(time);
        return FindElement(time, name, SignatureManifest.OpcNamespace);
    }

    /// <summary>Rejects access after the signature part was removed.</summary>
    private void ThrowIfInvalidated()
    {
        if (!_invalidated)
        {
            return;
        }

        throw new InvalidOperationException("The associated signature has been removed.");
    }
}
