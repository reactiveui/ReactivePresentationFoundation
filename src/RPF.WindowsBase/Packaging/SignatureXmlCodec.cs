// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;

namespace System.IO.Packaging;

/// <summary>Processes the XML signature envelope independently of package manifest contents.</summary>
/// <remarks>
/// Uses explicit cryptographic algorithms rather than SignedXml's reflection-based algorithm registry.
/// Common algorithms use explicit primitives; other algorithms and fragment forms use SignedXml.
/// The SignedXml fallback depends on the runtime algorithm registry and is not Native AOT compatible.
/// Manifest digests and certificate trust must be checked separately by the caller.
/// </remarks>
internal static class SignatureXmlCodec
{
    /// <summary>The reserved package object identifier.</summary>
    internal const string PackageObjectId = "idPackageObject";

    /// <summary>The namespace declaration namespace.</summary>
    private const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

    /// <summary>Original envelope context associated with mutable signatures.</summary>
    private static readonly ConditionalWeakTable<Signature, XmlElement> EnvelopeContexts = new();

    /// <summary>Reads a mutable signature without permitting external XML entities.</summary>
    /// <param name="stream">The signature stream.</param>
    /// <returns>The parsed signature.</returns>
    internal static Signature Parse(Stream stream)
    {
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled || !RuntimeFeature.IsDynamicCodeSupported)
        {
            throw SignatureXmlSupport.Unavailable();
        }

        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CloseInput = false });
        document.Load(reader);
        var root = document.DocumentElement;
        if (root is null || root.LocalName != "Signature" || root.NamespaceURI != SignatureManifest.Namespace)
        {
            throw new XmlException("Expected an XML digital signature.");
        }

        var signature = new Signature();
        signature.LoadXml(root);
        EnvelopeContexts.Add(signature, root);
        return signature;
    }

    /// <summary>Writes the signature and its authenticated envelope context.</summary>
    /// <param name="stream">The destination.</param>
    /// <param name="signature">The mutable signature.</param>
    internal static void Serialize(Stream stream, Signature signature)
    {
        using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), CloseOutput = false });
        writer.WriteStartDocument(true);
        GetXml(signature).WriteTo(writer);
        writer.WriteEndDocument();
    }

    /// <summary>Constructs the reserved package object.</summary>
    /// <param name="manifest">The package manifest.</param>
    /// <param name="signatureProperties">The signature properties.</param>
    /// <returns>The package object.</returns>
    internal static DataObject CreatePackageObject(XmlElement manifest, XmlElement signatureProperties)
    {
        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        var root = document.CreateElement(nameof(Object), SignatureManifest.Namespace);
        _ = document.AppendChild(root);
        _ = root.AppendChild(document.ImportNode(manifest, true));
        _ = root.AppendChild(document.ImportNode(signatureProperties, true));
        return new DataObject { Id = PackageObjectId, Data = root.ChildNodes };
    }

    /// <summary>Finds the reserved package object.</summary>
    /// <param name="signature">The signature.</param>
    /// <returns>The unique package object.</returns>
    internal static XmlElement GetPackageObject(Signature signature)
    {
        DataObject? result = null;
        foreach (DataObject item in signature.ObjectList)
        {
            if (item.Id != PackageObjectId)
            {
                continue;
            }

            if (result is not null)
            {
                throw new XmlException("Duplicate package signature object.");
            }

            result = item;
        }

        return result?.GetXml() ?? throw new XmlException("A package signature object is required.");
    }

    /// <summary>Updates reference digests and the signature value in place.</summary>
    /// <param name="signature">The signature to update.</param>
    /// <param name="key">The private key.</param>
    internal static void Sign(Signature signature, AsymmetricAlgorithm key)
    {
        var info = RequireSignedInfo(signature);
        ValidateReferences(info);
        signature.SignatureValue = [];
        foreach (Reference reference in info.References)
        {
            reference.DigestValue = [];
        }

        if (RequiresFallback(signature))
        {
            SignFallback(signature, key);
            return;
        }

        foreach (Reference reference in info.References)
        {
            var document = GetXml(signature);
            reference.DigestValue = SignatureAlgorithms.ComputeDigest(reference.DigestMethod!, ReferenceBytes(document, reference));
        }

        signature.SignatureValue = SignatureAlgorithms.Sign(info.SignatureMethod!, key, SignedInfoBytes(signature));
    }

    /// <summary>Verifies the live signature envelope and object references.</summary>
    /// <param name="signature">The signature.</param>
    /// <param name="key">The verification key.</param>
    /// <returns>Whether the envelope is authenticated.</returns>
    internal static bool Verify(Signature signature, AsymmetricAlgorithm key)
    {
        var info = RequireSignedInfo(signature);
        ValidateReferences(info);
        if (signature.SignatureValue is null)
        {
            return false;
        }

        if (RequiresFallback(signature))
        {
            return VerifyFallback(signature, key);
        }

        var root = GetXml(signature);
        foreach (Reference reference in info.References)
        {
            if (reference.DigestValue is null || !SignatureAlgorithms.VerifyDigest(reference.DigestMethod!, ReferenceBytes(root, reference), reference.DigestValue))
            {
                return false;
            }
        }

        return SignatureAlgorithms.Verify(info.SignatureMethod!, key, SignedInfoBytes(signature), signature.SignatureValue);
    }

    /// <summary>Canonicalizes a subtree with its inherited context.</summary>
    /// <param name="element">The subtree.</param>
    /// <param name="algorithm">The canonicalization URI.</param>
    /// <returns>The canonical bytes.</returns>
    internal static byte[] Canonicalize(XmlElement element, string algorithm)
    {
        if (!SignatureManifest.IsSupportedCanonicalization(algorithm))
        {
            throw new XmlException("Unsupported XML canonicalization algorithm.");
        }

        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        var root = (XmlElement)document.ImportNode(element, true);
        _ = document.AppendChild(root);

        // Inclusive canonicalization retains the namespace and xml:* context of the selected subtree.
        for (var ancestor = element.ParentNode as XmlElement; ancestor is not null; ancestor = ancestor.ParentNode as XmlElement)
        {
            foreach (XmlAttribute attribute in ancestor.Attributes)
            {
                if ((attribute.NamespaceURI == XmlnsNamespace || attribute.NamespaceURI == "http://www.w3.org/XML/1998/namespace") && !root.HasAttribute(attribute.LocalName, attribute.NamespaceURI))
                {
                    _ = root.SetAttributeNode((XmlAttribute)document.ImportNode(attribute, true));
                }
            }
        }

        var transform = new XmlDsigC14NTransform(algorithm == SignatureManifest.CanonicalizationWithComments);
        transform.LoadInput(document);
        using var output = (Stream)transform.GetOutput(typeof(Stream));
        using var buffer = new MemoryStream();
        output.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>Obtains the required signed information.</summary>
    /// <param name="signature">The signature.</param>
    /// <returns>The signed information.</returns>
    private static SignedInfo RequireSignedInfo(Signature signature) => signature.SignedInfo ?? throw new XmlException("SignedInfo is required.");

    /// <summary>Obtains the canonical signed information.</summary>
    /// <param name="signature">The signature.</param>
    /// <returns>The canonical bytes.</returns>
    private static byte[] SignedInfoBytes(Signature signature)
    {
        var root = GetXml(signature);
        foreach (XmlNode child in root.ChildNodes)
        {
            if (child is XmlElement element && element.LocalName == nameof(SignedInfo) && element.NamespaceURI == SignatureManifest.Namespace)
            {
                return Canonicalize(element, RequireSignedInfo(signature).CanonicalizationMethod);
            }
        }

        throw new XmlException("SignedInfo is required.");
    }

    /// <summary>Enforces OPC restrictions on reference URIs and transforms.</summary>
    /// <param name="info">The signed information.</param>
    private static void ValidateReferences(SignedInfo info)
    {
        var packageReferences = 0;
        foreach (Reference reference in info.References)
        {
            var uri = reference.Uri;
            if (uri is null || uri.Length < 2 || uri[0] != '#')
            {
                throw new XmlException("OPC signature references require fragment identifiers.");
            }

            if (uri == $"#{PackageObjectId}")
            {
                packageReferences++;
            }

            for (var index = 0; index < reference.TransformChain.Count; index++)
            {
                if (!SignatureManifest.IsSupportedCanonicalization(reference.TransformChain[index].Algorithm!))
                {
                    throw new XmlException("Unsupported reference transform.");
                }
            }
        }

        if (packageReferences == 1)
        {
            return;
        }

        throw new XmlException("Exactly one package object reference is required.");
    }

    /// <summary>Reconstructs live XML while retaining authenticated namespace context.</summary>
    /// <param name="signature">The signature.</param>
    /// <returns>The XML envelope.</returns>
    private static XmlElement GetXml(Signature signature)
    {
        var root = signature.GetXml();
        if (EnvelopeContexts.TryGetValue(signature, out var original))
        {
            foreach (XmlAttribute attribute in original.Attributes)
            {
                if ((attribute.NamespaceURI == XmlnsNamespace || attribute.NamespaceURI == "http://www.w3.org/XML/1998/namespace") && !root.HasAttribute(attribute.LocalName, attribute.NamespaceURI))
                {
                    _ = root.SetAttributeNode((XmlAttribute)root.OwnerDocument.ImportNode(attribute, true));
                }
            }
        }

        return root;
    }

    /// <summary>Determines whether runtime XML signature compatibility is needed.</summary>
    /// <param name="signature">The signature.</param>
    /// <returns>Whether the runtime fallback is needed.</returns>
    private static bool RequiresFallback(Signature signature)
    {
        var info = RequireSignedInfo(signature);
        if (!IsBuiltInSignatureAlgorithm(info.SignatureMethod))
        {
            return true;
        }

        foreach (Reference reference in info.References)
        {
            if (reference.DigestMethod is not (SignatureAlgorithms.Sha1 or SignatureAlgorithms.Sha256 or SignatureAlgorithms.Sha384 or SignatureAlgorithms.Sha512))
            {
                return true;
            }

            if (!IsObjectReference(signature, reference))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether the signature method has an explicit implementation.</summary>
    /// <param name="method">The signature method URI.</param>
    /// <returns>Whether explicit primitives support the method.</returns>
    private static bool IsBuiltInSignatureAlgorithm(string? method) => method is
        SignatureAlgorithms.RsaSha1 or SignatureAlgorithms.RsaSha256 or SignatureAlgorithms.RsaSha384 or SignatureAlgorithms.RsaSha512 or SignatureAlgorithms.DsaSha1;

    /// <summary>Checks whether a reference targets an object directly.</summary>
    /// <param name="signature">The signature.</param>
    /// <param name="reference">The reference.</param>
    /// <returns>Whether an object has the referenced ID.</returns>
    private static bool IsObjectReference(Signature signature, Reference reference)
    {
        foreach (DataObject item in signature.ObjectList)
        {
            if (reference.Uri == $"#{item.Id}")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Signs with WPF's runtime algorithm and reference compatibility.</summary>
    /// <param name="signature">The signature.</param>
    /// <param name="key">The private key.</param>
    private static void SignFallback(Signature signature, AsymmetricAlgorithm key)
    {
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled || !RuntimeFeature.IsDynamicCodeSupported)
        {
            throw SignatureXmlSupport.Unavailable();
        }

        var signer = new CompatibleSignedXml { SigningKey = key };
        signer.LoadXml(GetXml(signature));
        signer.ComputeSignature();
        signature.SignatureValue = signer.Signature.SignatureValue;
        var references = RequireSignedInfo(signature).References;
        for (var index = 0; index < references.Count; index++)
        {
            ((Reference)references[index]!).DigestValue = ((Reference)signer.SignedInfo!.References[index]!).DigestValue;
        }
    }

    /// <summary>Verifies with WPF's runtime algorithm and reference compatibility.</summary>
    /// <param name="signature">The signature.</param>
    /// <param name="key">The public key.</param>
    /// <returns>Whether the envelope is authenticated.</returns>
    private static bool VerifyFallback(Signature signature, AsymmetricAlgorithm key)
    {
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled || !RuntimeFeature.IsDynamicCodeSupported)
        {
            throw SignatureXmlSupport.Unavailable();
        }

        var verifier = new CompatibleSignedXml();
        verifier.LoadXml(GetXml(signature));
        return verifier.CheckSignature(key);
    }

    /// <summary>Obtains canonical bytes for an ordinary object reference.</summary>
    /// <param name="root">The signature envelope.</param>
    /// <param name="reference">The reference.</param>
    /// <returns>The transformed reference bytes.</returns>
    private static byte[] ReferenceBytes(XmlElement root, Reference reference)
    {
        root = (XmlElement)root.CloneNode(true);
        var identifier = reference.Uri![1..];
        XmlElement? element = null;
        foreach (XmlElement candidate in root.SelectNodes("descendant-or-self::*")!)
        {
            if (candidate.GetAttribute("Id") != identifier && candidate.GetAttribute("id") != identifier && candidate.GetAttribute("ID") != identifier)
            {
                continue;
            }

            if (element is not null)
            {
                throw new XmlException("Duplicate reference target.");
            }

            element = candidate;
        }

        if (element is null)
        {
            throw new XmlException("A signature reference must resolve to one element.");
        }

        // A bare-name fragment removes comments before any transforms.
        var comments = element.SelectNodes(".//comment()")!;
        for (var index = comments.Count - 1; index >= 0; index--)
        {
            var comment = comments[index]!;
            _ = comment.ParentNode!.RemoveChild(comment);
        }

        var algorithm = reference.TransformChain.Count == 0 ? SignatureManifest.Canonicalization : reference.TransformChain[0].Algorithm!;
        var bytes = Canonicalize(element, algorithm);
        for (var index = 1; index < reference.TransformChain.Count; index++)
        {
            var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            using var stream = new MemoryStream(bytes, false);
            document.Load(stream);
            bytes = Canonicalize(document.DocumentElement!, reference.TransformChain[index].Algorithm!);
        }

        return bytes;
    }

    /// <summary>Uses SignedXml's extension point for WPF object and XAdES resolution.</summary>
    [RequiresUnreferencedCode("SignedXml creates algorithm implementations by name.")]
    [RequiresDynamicCode("SignedXml compiles XSLT transforms.")]
    private sealed class CompatibleSignedXml : SignedXml
    {
        /// <summary>The XAdES version recognized by WPF.</summary>
        private const string XadesNamespace = "http://uri.etsi.org/01903/v1.2.2#";

        /// <inheritdoc/>
        public override XmlElement? GetIdElement(XmlDocument? document, string idValue)
        {
            var result = base.GetIdElement(document, idValue);
            if (result is not null)
            {
                return result;
            }

            try
            {
                _ = XmlConvert.VerifyNCName(idValue);
            }
            catch (XmlException)
            {
                return null;
            }

            result = FindObject(idValue);
            return result ?? FindXades(idValue);
        }

        /// <summary>Finds a unique object with the requested ID.</summary>
        /// <param name="identifier">The target ID.</param>
        /// <returns>The target object, if present.</returns>
        private XmlElement? FindObject(string identifier)
        {
            XmlElement? result = null;
            foreach (DataObject item in Signature.ObjectList)
            {
                if (item.Id != identifier)
                {
                    continue;
                }

                if (result is not null)
                {
                    throw new XmlException("Duplicate object identifier.");
                }

                result = item.GetXml();
            }

            return result;
        }

        /// <summary>Checks whether WPF's XAdES reference type applies.</summary>
        /// <param name="identifier">The target ID.</param>
        /// <returns>Whether this target is an XAdES signed property.</returns>
        private bool HasXadesReference(string identifier)
        {
            foreach (Reference reference in SignedInfo!.References)
            {
                if (reference.Type == $"{XadesNamespace}SignedProperties" && reference.Uri == $"#{identifier}")
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Resolves a unique XAdES signed property outside the package object.</summary>
        /// <param name="identifier">The target ID.</param>
        /// <returns>The XAdES property, if present.</returns>
        private XmlElement? FindXades(string identifier)
        {
            return HasXadesReference(identifier) ? FindXadesCandidate(identifier) : null;
        }

        /// <summary>Finds a unique candidate in the non-package objects.</summary>
        /// <param name="identifier">The target ID.</param>
        /// <returns>The candidate in the supported XAdES namespace.</returns>
        private XmlElement? FindXadesCandidate(string identifier)
        {
            XmlElement? result = null;
            foreach (DataObject item in Signature.ObjectList)
            {
                if (item.Id == PackageObjectId)
                {
                    continue;
                }

                foreach (XmlElement candidate in item.GetXml().SelectNodes(".//*[@Id]")!)
                {
                    if (candidate.GetAttribute("Id") != identifier)
                    {
                        continue;
                    }

                    if (result is not null)
                    {
                        throw new XmlException("Duplicate XAdES identifier.");
                    }

                    result = candidate;
                }
            }

            XmlNode? ancestor = result;
            while (ancestor?.NamespaceURI.Length == 0)
            {
                ancestor = ancestor.ParentNode;
            }

            return ancestor?.NamespaceURI == XadesNamespace ? result : null;
        }
    }
}
