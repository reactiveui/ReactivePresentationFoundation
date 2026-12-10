// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;

namespace System.IO.Packaging;

/// <summary>Processes the XML signature envelope independently of package manifest contents.</summary>
/// <remarks>
/// Digests, canonicalization and signatures use explicit managed code: the Signature, SignedInfo, Reference and DataObject
/// classes of System.Security.Cryptography.Xml only carry the data that the WPF public API exposes, and SignedXml, its
/// transforms and its algorithm registry are not used. Manifest digests and certificate trust must be checked separately
/// by the caller.
/// </remarks>
internal static class SignatureXmlCodec
{
    /// <summary>The reserved package object identifier.</summary>
    internal const string PackageObjectId = "idPackageObject";

    /// <summary>The XPointer function that selects an element by identifier.</summary>
    private const string XPointerIdPrefix = "xpointer(id(";

    /// <summary>The XPointer expression that selects the whole document.</summary>
    private const string XPointerDocument = "xpointer(/)";

    /// <summary>The XPointer scheme prefix.</summary>
    private const string XPointerPrefix = "xpointer(";

    /// <summary>The closing of an XPointer identifier selection.</summary>
    private const string XPointerIdSuffix = "))";

    /// <summary>The error for XPointer forms other than a whole-document or id selection.</summary>
    private const string UnsupportedXPointer = "Unsupported XPointer reference.";

    /// <summary>The SignedInfo element name.</summary>
    private const string SignedInfoName = nameof(SignedInfo);

    /// <summary>The attribute names XMLDSIG implementations accept as identifiers.</summary>
    private static readonly string[] IdAttributes = ["Id", "ID", "id"];

    /// <summary>Original envelope context associated with mutable signatures.</summary>
    private static readonly ConditionalWeakTable<Signature, XmlElement> EnvelopeContexts = new();

    /// <summary>Reads a mutable signature without permitting external XML entities.</summary>
    /// <param name="stream">The signature stream.</param>
    /// <returns>The parsed signature.</returns>
    internal static Signature Parse(Stream stream)
    {
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled || !RuntimeFeature.IsDynamicCodeSupported)
        {
            throw SignatureXmlSupport.ReflectionRequired("Reading an XML signature");
        }

        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CloseInput = false });
        document.Load(reader);
        var root = document.DocumentElement;
        if (root is null || root.LocalName != nameof(Signature) || root.NamespaceURI != SignatureManifest.Namespace)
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

        ComputeDigests(signature, info);
        signature.SignatureValue = SignatureAlgorithms.Sign(RequireSignatureMethod(info), key, SignedInfoBytes(signature));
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

        var root = GetXml(signature);
        foreach (Reference reference in info.References)
        {
            if (reference.DigestValue is null || !SignatureAlgorithms.VerifyDigest(RequireDigestMethod(reference), ReferenceBytes(root, reference), reference.DigestValue))
            {
                return false;
            }
        }

        return SignatureAlgorithms.Verify(RequireSignatureMethod(info), key, SignedInfoBytes(signature), signature.SignatureValue);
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

        return SignatureCanonicalizer.Canonicalize(element, algorithm == SignatureManifest.CanonicalizationWithComments);
    }

    /// <summary>Obtains the required signed information.</summary>
    /// <param name="signature">The signature.</param>
    /// <returns>The signed information.</returns>
    private static SignedInfo RequireSignedInfo(Signature signature) => signature.SignedInfo ?? throw new XmlException("SignedInfo is required.");

    /// <summary>Obtains the signature method of signed information.</summary>
    /// <param name="info">The signed information.</param>
    /// <returns>The signature method URI.</returns>
    private static string RequireSignatureMethod(SignedInfo info) => info.SignatureMethod ?? throw new XmlException("A signature method is required.");

    /// <summary>Obtains the digest method of a reference.</summary>
    /// <param name="reference">The reference.</param>
    /// <returns>The digest method URI.</returns>
    private static string RequireDigestMethod(Reference reference) => reference.DigestMethod ?? throw new XmlException("A digest method is required.");

    /// <summary>Obtains the canonical signed information.</summary>
    /// <param name="signature">The signature.</param>
    /// <returns>The canonical bytes.</returns>
    private static byte[] SignedInfoBytes(Signature signature)
    {
        var root = GetXml(signature);
        var element = FindSignedInfo(root) ?? throw new XmlException("SignedInfo is required.");
        return Canonicalize(element, RequireSignedInfo(signature).CanonicalizationMethod);
    }

    /// <summary>Finds the SignedInfo child of a signature element.</summary>
    /// <param name="root">The signature element.</param>
    /// <returns>The SignedInfo element, or null.</returns>
    private static XmlElement? FindSignedInfo(XmlElement root)
    {
        for (var child = root.FirstChild; child is not null; child = child.NextSibling)
        {
            if (child is XmlElement element && element.LocalName == SignedInfoName && element.NamespaceURI == SignatureManifest.Namespace)
            {
                return element;
            }
        }

        return null;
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
                if ((attribute.NamespaceURI == SignatureCanonicalizer.XmlnsNamespace || attribute.NamespaceURI == SignatureCanonicalizer.XmlNamespace)
                    && !root.HasAttribute(attribute.LocalName, attribute.NamespaceURI))
                {
                    _ = root.SetAttributeNode((XmlAttribute)root.OwnerDocument.ImportNode(attribute, true));
                }
            }
        }

        return root;
    }

    /// <summary>Computes every reference digest, processing a reference after the references its target contains.</summary>
    /// <param name="signature">The signature whose digests are cleared.</param>
    /// <param name="info">The signed information.</param>
    private static void ComputeDigests(Signature signature, SignedInfo info)
    {
        var pending = new List<int>(info.References.Count);
        for (var index = 0; index < info.References.Count; index++)
        {
            pending.Add(index);
        }

        while (pending.Count != 0)
        {
            var root = GetXml(signature);
            var position = FindReady(root, info, pending);
            var reference = (Reference)info.References[pending[position]]!;
            reference.DigestValue = SignatureAlgorithms.ComputeDigest(RequireDigestMethod(reference), ReferenceBytes(root, reference));
            pending.RemoveAt(position);
        }
    }

    /// <summary>Finds a pending reference whose target contains no other pending reference element.</summary>
    /// <param name="root">The signature envelope.</param>
    /// <param name="info">The signed information.</param>
    /// <param name="pending">The indexes of the references without a digest.</param>
    /// <returns>The position in <paramref name="pending"/> of a reference that can be digested.</returns>
    private static int FindReady(XmlElement root, SignedInfo info, List<int> pending)
    {
        var elements = GetReferenceElements(root);
        for (var position = 0; position < pending.Count; position++)
        {
            var target = ResolveTarget(root, (Reference)info.References[pending[position]]!, out _);
            if (elements.Count != info.References.Count)
            {
                return position;
            }

            if (Contains(target, elements[pending[position]]))
            {
                throw new CryptographicException("An XML signature reference cannot cover its own digest.");
            }

            if (!ContainsAnyPending(target, elements, pending))
            {
                return position;
            }
        }

        throw new CryptographicException("XML signature references depend on each other.");
    }

    /// <summary>Checks whether a target contains the element of a pending reference.</summary>
    /// <param name="target">The referenced node.</param>
    /// <param name="elements">The Reference elements of SignedInfo.</param>
    /// <param name="pending">The indexes of the references without a digest.</param>
    /// <returns>Whether any pending reference element lies inside the target.</returns>
    private static bool ContainsAnyPending(XmlNode target, List<XmlElement> elements, List<int> pending)
    {
        for (var index = 0; index < pending.Count; index++)
        {
            if (Contains(target, elements[pending[index]]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Lists the Reference elements of the SignedInfo element in order.</summary>
    /// <param name="root">The signature envelope.</param>
    /// <returns>The Reference elements.</returns>
    private static List<XmlElement> GetReferenceElements(XmlElement root)
    {
        var result = new List<XmlElement>();
        if (FindSignedInfo(root) is not { } info)
        {
            return result;
        }

        for (var child = info.FirstChild; child is not null; child = child.NextSibling)
        {
            if (child is XmlElement element && element.LocalName == nameof(Reference) && element.NamespaceURI == SignatureManifest.Namespace)
            {
                result.Add(element);
            }
        }

        return result;
    }

    /// <summary>Checks whether a node is, or lies inside, an ancestor node.</summary>
    /// <param name="ancestor">The possible ancestor, a document or an element.</param>
    /// <param name="node">The node to test.</param>
    /// <returns>Whether the node is the ancestor or one of its descendants.</returns>
    private static bool Contains(XmlNode ancestor, XmlNode node)
    {
        for (XmlNode? current = node; current is not null; current = current.ParentNode)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Obtains canonical bytes for a reference after its transforms.</summary>
    /// <param name="root">The signature envelope.</param>
    /// <param name="reference">The reference.</param>
    /// <returns>The transformed reference bytes.</returns>
    private static byte[] ReferenceBytes(XmlElement root, Reference reference)
    {
        var target = ResolveTarget(root, reference, out var keepComments);
        var chain = reference.TransformChain;
        var algorithm = chain.Count == 0 ? SignatureManifest.Canonicalization : chain[0].Algorithm!;

        // A bare-name fragment removes comments before any transform runs; an XPointer selection keeps them.
        var bytes = SignatureCanonicalizer.Canonicalize(target, keepComments && algorithm == SignatureManifest.CanonicalizationWithComments);
        for (var index = 1; index < chain.Count; index++)
        {
            bytes = SignatureCanonicalizer.Canonicalize(bytes, chain[index].Algorithm == SignatureManifest.CanonicalizationWithComments);
        }

        return bytes;
    }

    /// <summary>Resolves a same-document reference to the node it selects.</summary>
    /// <param name="root">The signature envelope.</param>
    /// <param name="reference">The reference.</param>
    /// <param name="keepComments">Whether comments of the target take part in a with-comments canonicalization.</param>
    /// <returns>The selected element, or the document for a whole-document selection.</returns>
    private static XmlNode ResolveTarget(XmlElement root, Reference reference, out bool keepComments)
    {
        var fragment = reference.Uri!.AsSpan(1);
        keepComments = true;
        if (fragment.SequenceEqual(XPointerDocument))
        {
            return root.OwnerDocument;
        }

        string identifier;
        if (fragment.StartsWith(XPointerIdPrefix, StringComparison.Ordinal))
        {
            identifier = ParseXPointerId(fragment);
        }
        else if (fragment.StartsWith(XPointerPrefix, StringComparison.Ordinal))
        {
            throw new XmlException(UnsupportedXPointer);
        }
        else
        {
            identifier = fragment.ToString();
            keepComments = false;
        }

        var element = FindById(root, identifier) ?? throw new CryptographicException("A signature reference must resolve to one element.");
        if (reference.Uri == $"#{PackageObjectId}")
        {
            RequirePackageObject(root, element);
        }

        return element;
    }

    /// <summary>Reads the identifier of an XPointer id() selection.</summary>
    /// <param name="fragment">The URI fragment.</param>
    /// <returns>The identifier.</returns>
    private static string ParseXPointerId(ReadOnlySpan<char> fragment)
    {
        const int minimumQuotedLength = 2;
        if (!fragment.EndsWith(XPointerIdSuffix, StringComparison.Ordinal))
        {
            throw new XmlException(UnsupportedXPointer);
        }

        var quoted = fragment[XPointerIdPrefix.Length..^XPointerIdSuffix.Length];
        if (quoted.Length < minimumQuotedLength || quoted[0] is not ('\'' or '"') || quoted[^1] != quoted[0])
        {
            throw new XmlException(UnsupportedXPointer);
        }

        return quoted[1..^1].ToString();
    }

    /// <summary>Requires the package reference to select the Object child of the signature element.</summary>
    /// <param name="root">The signature envelope.</param>
    /// <param name="element">The selected element.</param>
    private static void RequirePackageObject(XmlElement root, XmlElement element)
    {
        if (ReferenceEquals(element.ParentNode, root) && element.LocalName == nameof(Object) && element.NamespaceURI == SignatureManifest.Namespace)
        {
            return;
        }

        throw new XmlException("The package object reference must select the Object element of the signature.");
    }

    /// <summary>Finds the one element of the envelope that carries an identifier.</summary>
    /// <param name="root">The signature envelope.</param>
    /// <param name="identifier">The identifier.</param>
    /// <returns>The element, or null when none carries the identifier.</returns>
    private static XmlElement? FindById(XmlElement root, string identifier)
    {
        if (identifier.Length == 0)
        {
            return null;
        }

        XmlElement? result = null;
        XmlNode? node = root;
        while (node is not null)
        {
            if (node is XmlElement candidate && HasIdentifier(candidate, identifier))
            {
                result = result is null ? candidate : throw new XmlException("Duplicate reference target.");
            }

            node = NextInDocumentOrder(node, root);
        }

        return result;
    }

    /// <summary>Checks whether an element has an identifier attribute with the given value.</summary>
    /// <param name="element">The element.</param>
    /// <param name="identifier">The identifier.</param>
    /// <returns>Whether an identifier attribute matches.</returns>
    private static bool HasIdentifier(XmlElement element, string identifier)
    {
        for (var index = 0; index < IdAttributes.Length; index++)
        {
            if (element.GetAttributeNode(IdAttributes[index]) is { } attribute && attribute.Value == identifier)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the node after a node in document order, without leaving a subtree.</summary>
    /// <param name="node">The current node.</param>
    /// <param name="root">The subtree root.</param>
    /// <returns>The next node, or null at the end of the subtree.</returns>
    private static XmlNode? NextInDocumentOrder(XmlNode node, XmlNode root)
    {
        if (node.FirstChild is { } child)
        {
            return child;
        }

        for (XmlNode? current = node; current is not null && !ReferenceEquals(current, root); current = current.ParentNode)
        {
            if (current.NextSibling is { } sibling)
            {
                return sibling;
            }
        }

        return null;
    }
}
