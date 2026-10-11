// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace System.IO.Packaging;

/// <summary>Processes the XML signature envelope independently of package manifest contents.</summary>
/// <remarks>
/// The envelope XML, the digests, canonicalization and signatures use explicit managed code: the classes of
/// System.Security.Cryptography.Xml are not used to read, build, sign or verify a signature, so none of this needs
/// reflection or dynamic code. Manifest digests and certificate trust must be checked separately by the caller.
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

    /// <summary>The attribute names XMLDSIG implementations accept as identifiers.</summary>
    private static readonly string[] IdAttributes = ["Id", "ID", "id"];

    /// <summary>Reads a signature without permitting external XML entities.</summary>
    /// <param name="stream">The signature stream.</param>
    /// <returns>The parsed signature envelope.</returns>
    internal static SignatureEnvelope Parse(Stream stream)
    {
        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CloseInput = false });
        document.Load(reader);
        var root = document.DocumentElement;
        if (root is null || root.LocalName != "Signature" || root.NamespaceURI != SignatureManifest.Namespace)
        {
            throw new XmlException("Expected an XML digital signature.");
        }

        return SignatureEnvelope.Load(root);
    }

    /// <summary>Writes the signature element with its attributes.</summary>
    /// <param name="stream">The destination.</param>
    /// <param name="envelope">The signature envelope.</param>
    internal static void Serialize(Stream stream, SignatureEnvelope envelope) => Serialize(stream, envelope.Root);

    /// <summary>Writes a signature element as a document.</summary>
    /// <param name="stream">The destination.</param>
    /// <param name="root">The Signature element.</param>
    internal static void Serialize(Stream stream, XmlElement root)
    {
        using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), CloseOutput = false });
        writer.WriteStartDocument(true);
        root.WriteTo(writer);
        writer.WriteEndDocument();
    }

    /// <summary>Finds the reserved package object.</summary>
    /// <param name="envelope">The signature envelope.</param>
    /// <returns>The unique package object element.</returns>
    internal static XmlElement GetPackageObject(SignatureEnvelope envelope)
    {
        XmlElement? result = null;
        foreach (var item in envelope.Objects)
        {
            if (item.GetAttribute("Id") != PackageObjectId)
            {
                continue;
            }

            if (result is not null)
            {
                throw new XmlException("Duplicate package signature object.");
            }

            result = item;
        }

        return result ?? throw new XmlException("A package signature object is required.");
    }

    /// <summary>Updates reference digests and the signature value in place.</summary>
    /// <param name="envelope">The signature envelope to update.</param>
    /// <param name="key">The private key.</param>
    internal static void Sign(SignatureEnvelope envelope, AsymmetricAlgorithm key)
    {
        ValidateReferences(envelope);
        envelope.SetSignatureValue([]);
        foreach (var reference in envelope.References)
        {
            reference.SetDigestValue([]);
        }

        ComputeDigests(envelope);
        envelope.SetSignatureValue(SignatureAlgorithms.Sign(RequireSignatureMethod(envelope), key, SignedInfoBytes(envelope)));
    }

    /// <summary>Verifies the signature envelope and its object references.</summary>
    /// <param name="envelope">The signature envelope.</param>
    /// <param name="key">The verification key.</param>
    /// <returns>Whether the envelope is authenticated.</returns>
    internal static bool Verify(SignatureEnvelope envelope, AsymmetricAlgorithm key)
    {
        ValidateReferences(envelope);
        foreach (var reference in envelope.References)
        {
            if (!SignatureAlgorithms.VerifyDigest(RequireDigestMethod(reference), ReferenceBytes(envelope.Root, reference), reference.DigestValue))
            {
                return false;
            }
        }

        return SignatureAlgorithms.Verify(RequireSignatureMethod(envelope), key, SignedInfoBytes(envelope), envelope.SignatureValue);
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

    /// <summary>Obtains the signature method of an envelope.</summary>
    /// <param name="envelope">The signature envelope.</param>
    /// <returns>The signature method URI.</returns>
    private static string RequireSignatureMethod(SignatureEnvelope envelope) =>
        envelope.SignatureMethod is { Length: > 0 } method ? method : throw new XmlException("A signature method is required.");

    /// <summary>Obtains the digest method of a reference.</summary>
    /// <param name="reference">The reference.</param>
    /// <returns>The digest method URI.</returns>
    private static string RequireDigestMethod(SignatureReferenceNode reference) =>
        reference.DigestMethod is { Length: > 0 } method ? method : throw new CryptographicException("A digest method is required.");

    /// <summary>Obtains the canonical signed information.</summary>
    /// <param name="envelope">The signature envelope.</param>
    /// <returns>The canonical bytes.</returns>
    private static byte[] SignedInfoBytes(SignatureEnvelope envelope) => Canonicalize(envelope.SignedInfo, envelope.CanonicalizationMethod);

    /// <summary>Enforces OPC restrictions on reference URIs and transforms.</summary>
    /// <param name="envelope">The signature envelope.</param>
    private static void ValidateReferences(SignatureEnvelope envelope)
    {
        var packageReferences = 0;
        foreach (var reference in envelope.References)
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

            for (var index = 0; index < reference.Transforms.Length; index++)
            {
                if (!SignatureManifest.IsSupportedCanonicalization(reference.Transforms[index]))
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

    /// <summary>Computes every reference digest, processing a reference after the references its target contains.</summary>
    /// <param name="envelope">The signature envelope whose digests are cleared.</param>
    private static void ComputeDigests(SignatureEnvelope envelope)
    {
        var references = envelope.References;
        var pending = new List<int>(references.Count);
        for (var index = 0; index < references.Count; index++)
        {
            pending.Add(index);
        }

        while (pending.Count != 0)
        {
            var position = FindReady(envelope, pending);
            var reference = references[pending[position]];
            reference.SetDigestValue(SignatureAlgorithms.ComputeDigest(RequireDigestMethod(reference), ReferenceBytes(envelope.Root, reference)));
            pending.RemoveAt(position);
        }
    }

    /// <summary>Finds a pending reference whose target contains no other pending reference element.</summary>
    /// <param name="envelope">The signature envelope.</param>
    /// <param name="pending">The indexes of the references without a digest.</param>
    /// <returns>The position in <paramref name="pending"/> of a reference that can be digested.</returns>
    private static int FindReady(SignatureEnvelope envelope, List<int> pending)
    {
        var references = envelope.References;
        for (var position = 0; position < pending.Count; position++)
        {
            var target = ResolveTarget(envelope.Root, references[pending[position]], out _);
            if (Contains(target, references[pending[position]].Element))
            {
                throw new CryptographicException("An XML signature reference cannot cover its own digest.");
            }

            if (!ContainsAnyPending(target, references, pending))
            {
                return position;
            }
        }

        throw new CryptographicException("XML signature references depend on each other.");
    }

    /// <summary>Checks whether a target contains the element of a pending reference.</summary>
    /// <param name="target">The referenced node.</param>
    /// <param name="references">The references of SignedInfo.</param>
    /// <param name="pending">The indexes of the references without a digest.</param>
    /// <returns>Whether any pending reference element lies inside the target.</returns>
    private static bool ContainsAnyPending(XmlNode target, List<SignatureReferenceNode> references, List<int> pending)
    {
        for (var index = 0; index < pending.Count; index++)
        {
            if (Contains(target, references[pending[index]].Element))
            {
                return true;
            }
        }

        return false;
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
    /// <param name="root">The signature envelope element.</param>
    /// <param name="reference">The reference.</param>
    /// <returns>The transformed reference bytes.</returns>
    private static byte[] ReferenceBytes(XmlElement root, SignatureReferenceNode reference)
    {
        var target = ResolveTarget(root, reference, out var keepComments);
        var chain = reference.Transforms;
        var algorithm = chain.Length == 0 ? SignatureManifest.Canonicalization : chain[0];

        // A bare-name fragment removes comments before any transform runs; an XPointer selection keeps them.
        var bytes = SignatureCanonicalizer.Canonicalize(target, keepComments && algorithm == SignatureManifest.CanonicalizationWithComments);
        for (var index = 1; index < chain.Length; index++)
        {
            bytes = SignatureCanonicalizer.Canonicalize(bytes, chain[index] == SignatureManifest.CanonicalizationWithComments);
        }

        return bytes;
    }

    /// <summary>Resolves a same-document reference to the node it selects.</summary>
    /// <param name="root">The signature envelope element.</param>
    /// <param name="reference">The reference.</param>
    /// <param name="keepComments">Whether comments of the target take part in a with-comments canonicalization.</param>
    /// <returns>The selected element, or the document for a whole-document selection.</returns>
    private static XmlNode ResolveTarget(XmlElement root, SignatureReferenceNode reference, out bool keepComments)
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
    /// <param name="root">The signature envelope element.</param>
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
    /// <param name="root">The signature envelope element.</param>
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
