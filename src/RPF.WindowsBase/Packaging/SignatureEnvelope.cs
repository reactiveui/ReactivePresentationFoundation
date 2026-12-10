// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace System.IO.Packaging;

/// <summary>An XML digital signature element and the parts of it that OPC reads, kept in its own document.</summary>
/// <remarks>
/// The envelope reads and writes the XMLDSIG elements itself, with the structure checks of
/// <c>Signature.LoadXml</c>, so signing and verifying do not use the reflection based loader of
/// System.Security.Cryptography.Xml. The element stays in the document it was read from, so the namespace
/// declarations and xml attributes of its ancestors take part in canonicalization.
/// </remarks>
internal sealed partial class SignatureEnvelope
{
    /// <summary>The Signature element name.</summary>
    private const string SignatureName = "Signature";

    /// <summary>The SignedInfo element name.</summary>
    private const string SignedInfoName = "SignedInfo";

    /// <summary>The SignatureValue element name.</summary>
    private const string SignatureValueName = "SignatureValue";

    /// <summary>The KeyInfo element name.</summary>
    private const string KeyInfoName = "KeyInfo";

    /// <summary>The Object element name.</summary>
    private const string ObjectName = "Object";

    /// <summary>The Reference element name.</summary>
    private const string ReferenceName = "Reference";

    /// <summary>The Algorithm attribute name.</summary>
    private const string AlgorithmAttribute = "Algorithm";

    /// <summary>The Id attribute name.</summary>
    private const string IdAttribute = "Id";

    /// <summary>The URI attribute name.</summary>
    private const string UriAttribute = "URI";

    /// <summary>The XMLDSIG object type URI of a reference to an Object element.</summary>
    private const string ObjectType = $"{SignatureManifest.Namespace}Object";

    /// <summary>The X509Data element name.</summary>
    private const string X509DataName = "X509Data";

    /// <summary>The X509Certificate element name.</summary>
    private const string X509CertificateName = "X509Certificate";

    /// <summary>The Object elements of the signature, in document order.</summary>
    private readonly List<XmlElement> _objects = [];

    /// <summary>The Reference elements of SignedInfo, in document order.</summary>
    private readonly List<SignatureReferenceNode> _references = [];

    /// <summary>The SignatureMethod element.</summary>
    private readonly XmlElement _signatureMethodElement;

    /// <summary>The SignatureValue element.</summary>
    private readonly XmlElement _signatureValueElement;

    /// <summary>The KeyInfo element, or null.</summary>
    private readonly XmlElement? _keyInfo;

    /// <summary>The certificate read from the key information.</summary>
    private X509Certificate2? _certificate;

    /// <summary>Whether the key information was searched for a certificate.</summary>
    private bool _certificateRead;

    /// <summary>Gets the Signature element.</summary>
    internal XmlElement Root { get; }

    /// <summary>Gets the SignedInfo element.</summary>
    internal XmlElement SignedInfo { get; }

    /// <summary>Gets the canonicalization algorithm URI of SignedInfo.</summary>
    internal string CanonicalizationMethod { get; }

    /// <summary>Gets the signature algorithm URI.</summary>
    internal string SignatureMethod { get; private set; }

    /// <summary>Gets the decoded signature value.</summary>
    internal byte[] SignatureValue { get; private set; }

    /// <summary>Gets the references of SignedInfo.</summary>
    internal List<SignatureReferenceNode> References => _references;

    /// <summary>Gets the Object elements of the signature.</summary>
    internal List<XmlElement> Objects => _objects;

    /// <summary>Gets the Id attribute of the signature, or null.</summary>
    internal string? Id => Root.HasAttribute(IdAttribute) ? Root.GetAttribute(IdAttribute) : null;

    /// <summary>Creates the unsigned envelope of a package signature.</summary>
    /// <param name="id">The Id of the signature, or null.</param>
    /// <param name="manifest">The package manifest element.</param>
    /// <param name="signatureProperties">The signature properties element.</param>
    /// <param name="packageDigest">The digest algorithm URI of the reference to the package object.</param>
    /// <param name="objects">The additional objects.</param>
    /// <param name="references">The references to the additional objects.</param>
    /// <param name="certificate">The certificate to embed in the key information, or null.</param>
    /// <returns>The envelope with empty digests and signature value.</returns>
    internal static SignatureEnvelope Create(
        string? id,
        XmlElement manifest,
        XmlElement signatureProperties,
        string packageDigest,
        IReadOnlyList<DataObject> objects,
        IReadOnlyList<Reference> references,
        X509Certificate? certificate)
    {
        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        var root = CreateElement(document, SignatureName);
        _ = document.AppendChild(root);
        if (!string.IsNullOrEmpty(id))
        {
            root.SetAttribute(IdAttribute, id);
        }

        var signedInfo = AppendElement(root, SignedInfoName);
        AppendElement(signedInfo, nameof(CanonicalizationMethod)).SetAttribute(AlgorithmAttribute, SignatureManifest.Canonicalization);
        AppendElement(signedInfo, nameof(SignatureMethod)).SetAttribute(AlgorithmAttribute, string.Empty);
        AppendReference(signedInfo, $"#{SignatureXmlCodec.PackageObjectId}", null, ObjectType, packageDigest, []);
        for (var index = 0; index < references.Count; index++)
        {
            AppendReference(signedInfo, references[index]);
        }

        _ = AppendElement(root, SignatureValueName);
        if (certificate is not null)
        {
            var certificateElement = AppendElement(AppendElement(AppendElement(root, KeyInfoName), X509DataName), X509CertificateName);
            _ = certificateElement.AppendChild(document.CreateTextNode(Convert.ToBase64String(certificate.GetRawCertData())));
        }

        var packageObject = AppendElement(root, ObjectName);
        packageObject.SetAttribute(IdAttribute, SignatureXmlCodec.PackageObjectId);
        _ = packageObject.AppendChild(document.ImportNode(manifest, true));
        _ = packageObject.AppendChild(document.ImportNode(signatureProperties, true));
        for (var index = 0; index < objects.Count; index++)
        {
            _ = root.AppendChild(document.ImportNode(objects[index].GetXml(), true));
        }

        return Load(root);
    }

    /// <summary>Reads the first certificate of the key information.</summary>
    /// <returns>The certificate, or null when the key information has none. The envelope keeps ownership.</returns>
    internal X509Certificate2? ReadEmbeddedCertificate()
    {
        if (_certificateRead)
        {
            return _certificate;
        }

        _certificate = FindEmbeddedCertificate();
        _certificateRead = true;
        return _certificate;
    }

    /// <summary>Sets the signature algorithm URI.</summary>
    /// <param name="method">The signature algorithm URI.</param>
    internal void SetSignatureMethod(string method)
    {
        _signatureMethodElement.SetAttribute(AlgorithmAttribute, method);
        SignatureMethod = method;
    }

    /// <summary>Sets the signature value, in the element and in the decoded form.</summary>
    /// <param name="value">The signature bytes.</param>
    internal void SetSignatureValue(byte[] value)
    {
        _signatureValueElement.InnerText = Convert.ToBase64String(value);
        SignatureValue = value;
    }

    /// <summary>Creates an element of the XML signature namespace.</summary>
    /// <param name="document">The owner document.</param>
    /// <param name="name">The local name.</param>
    /// <returns>The new element.</returns>
    private static XmlElement CreateElement(XmlDocument document, string name) => document.CreateElement(name, SignatureManifest.Namespace);

    /// <summary>Appends a new element of the XML signature namespace.</summary>
    /// <param name="parent">The parent element.</param>
    /// <param name="name">The local name.</param>
    /// <returns>The new element.</returns>
    private static XmlElement AppendElement(XmlElement parent, string name)
    {
        var element = CreateElement(parent.OwnerDocument, name);
        _ = parent.AppendChild(element);
        return element;
    }

    /// <summary>Appends a reference supplied by the application, as <c>Reference.GetXml</c> writes it.</summary>
    /// <param name="signedInfo">The SignedInfo element.</param>
    /// <param name="reference">The reference to write.</param>
    private static void AppendReference(XmlElement signedInfo, Reference reference)
    {
        var chain = reference.TransformChain;
        var transforms = new string?[chain.Count];
        for (var index = 0; index < transforms.Length; index++)
        {
            transforms[index] = chain[index].Algorithm;
        }

        AppendReference(signedInfo, reference.Uri, reference.Id, reference.Type, reference.DigestMethod, transforms);
    }

    /// <summary>Appends a reference with an empty digest.</summary>
    /// <param name="signedInfo">The SignedInfo element.</param>
    /// <param name="uri">The URI attribute, or null.</param>
    /// <param name="id">The Id attribute, or null.</param>
    /// <param name="type">The Type attribute, or null.</param>
    /// <param name="digestMethod">The digest algorithm URI, or null.</param>
    /// <param name="transforms">The transform algorithm URIs.</param>
    private static void AppendReference(XmlElement signedInfo, string? uri, string? id, string? type, string? digestMethod, string?[] transforms)
    {
        var reference = AppendElement(signedInfo, ReferenceName);
        if (!string.IsNullOrEmpty(id))
        {
            reference.SetAttribute(IdAttribute, id);
        }

        if (uri is not null)
        {
            reference.SetAttribute(UriAttribute, uri);
        }

        if (!string.IsNullOrEmpty(type))
        {
            reference.SetAttribute(nameof(Type), type);
        }

        if (transforms.Length != 0)
        {
            var chain = AppendElement(reference, TransformsName);
            for (var index = 0; index < transforms.Length; index++)
            {
                AppendElement(chain, nameof(Transform)).SetAttribute(AlgorithmAttribute, transforms[index] ?? string.Empty);
            }
        }

        AppendElement(reference, "DigestMethod").SetAttribute(AlgorithmAttribute, digestMethod ?? string.Empty);
        _ = AppendElement(reference, "DigestValue");
    }

    /// <summary>Finds the first certificate of the first X509Data element of the key information.</summary>
    /// <returns>The certificate, or null.</returns>
    private X509Certificate2? FindEmbeddedCertificate()
    {
        if (_keyInfo is null)
        {
            return null;
        }

        for (var data = _keyInfo.FirstChild; data is not null; data = data.NextSibling)
        {
            if (data is not XmlElement dataElement || !IsSignatureElement(dataElement, X509DataName))
            {
                continue;
            }

            for (var child = dataElement.FirstChild; child is not null; child = child.NextSibling)
            {
                if (child is XmlElement certificate && IsSignatureElement(certificate, X509CertificateName))
                {
                    return X509CertificateLoader.LoadCertificate(DecodeBase64(certificate.InnerText));
                }
            }
        }

        return null;
    }
}
