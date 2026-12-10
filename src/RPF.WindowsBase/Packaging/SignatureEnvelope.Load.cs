// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace System.IO.Packaging;

/// <summary>Reads and validates the XML of a signature envelope.</summary>
internal sealed partial class SignatureEnvelope
{
    /// <summary>The most references a SignedInfo element may have, as in System.Security.Cryptography.Xml.</summary>
    private const int MaxReferencesPerSignedInfo = 100;

    /// <summary>The most transforms a reference may have, as in System.Security.Cryptography.Xml.</summary>
    private const int MaxTransformsPerReference = 10;

    /// <summary>The number of child elements every Signature element has besides KeyInfo and objects: SignedInfo and SignatureValue.</summary>
    private const int RequiredSignatureChildren = 2;

    /// <summary>The number of child elements every SignedInfo element has besides references: two algorithms.</summary>
    private const int RequiredSignedInfoChildren = 2;

    /// <summary>The number of child elements every Reference element has besides transforms: DigestMethod and DigestValue.</summary>
    private const int RequiredReferenceChildren = 2;

    /// <summary>The Transforms element name.</summary>
    private const string TransformsName = "Transforms";

    /// <summary>The DigestMethod element name.</summary>
    private const string DigestMethodName = "DigestMethod";

    /// <summary>The DigestValue element name.</summary>
    private const string DigestValueName = "DigestValue";

    /// <summary>The name reported for a malformed CanonicalizationMethod element.</summary>
    private const string CanonicalizationPath = "SignedInfo/CanonicalizationMethod";

    /// <summary>The name reported for a malformed SignatureMethod element.</summary>
    private const string SignatureMethodPath = "SignedInfo/SignatureMethod";

    /// <summary>The name reported for a malformed DigestMethod element.</summary>
    private const string DigestMethodPath = "Reference/DigestMethod";

    /// <summary>The name reported for a malformed DigestValue element.</summary>
    private const string DigestValuePath = "Reference/DigestValue";

    /// <summary>Initializes a new instance of the <see cref="SignatureEnvelope"/> class from a Signature element.</summary>
    /// <param name="root">The Signature element.</param>
    private SignatureEnvelope(XmlElement root)
    {
        Root = root;
        RequireAttributes(root, SignatureName, IdAttribute);
        SignedInfo = RequireSingle(root, SignedInfoName, SignedInfoName);
        _signatureValueElement = RequireSingle(root, SignatureValueName, SignatureValueName);
        var keyInfo = FindSingle(root, KeyInfoName, KeyInfoName);
        _keyInfo = keyInfo is null ? null : ValidateKeyInfo(keyInfo);
        ReadObjects(root);
        var expected = RequiredSignatureChildren + (keyInfo is null ? 0 : 1) + _objects.Count;
        if (CountElements(root) != expected)
        {
            throw Malformed(SignatureName);
        }

        RequireAttributes(_signatureValueElement, SignatureValueName, IdAttribute);
        SignatureValue = DecodeBase64(_signatureValueElement.InnerText);
        CanonicalizationMethod = ReadSignedInfo(SignedInfo, out _signatureMethodElement);
        SignatureMethod = _signatureMethodElement.GetAttribute(AlgorithmAttribute);
    }

    /// <summary>Reads a Signature element, applying the structure checks of the System.Security.Cryptography.Xml loader.</summary>
    /// <param name="root">The Signature element.</param>
    /// <returns>The envelope over the element.</returns>
    /// <exception cref="CryptographicException">The element is malformed.</exception>
    internal static SignatureEnvelope Load(XmlElement root)
    {
        ArgumentNullException.ThrowIfNull(root);
        return root.LocalName == SignatureName ? new(root) : throw Malformed(SignatureName);
    }

    /// <summary>Checks whether an element has a name in the XML signature namespace.</summary>
    /// <param name="element">The element.</param>
    /// <param name="name">The local name.</param>
    /// <returns>Whether the element has the name.</returns>
    private static bool IsSignatureElement(XmlElement element, string name) =>
        element.LocalName == name && element.NamespaceURI == SignatureManifest.Namespace;

    /// <summary>Creates the exception for a malformed element.</summary>
    /// <param name="element">The name of the element.</param>
    /// <returns>The exception to throw.</returns>
    private static CryptographicException Malformed(string element) => new($"Malformed element {element}.");

    /// <summary>Requires that an element has no attributes other than the named ones and the XML special attributes.</summary>
    /// <param name="element">The element.</param>
    /// <param name="name">The name to report.</param>
    /// <param name="allowed">The allowed attribute names.</param>
    private static void RequireAttributes(XmlElement element, string name, params ReadOnlySpan<string> allowed)
    {
        foreach (XmlAttribute attribute in element.Attributes)
        {
            if (!IsAllowedAttribute(attribute.Name, allowed))
            {
                throw Malformed(name);
            }
        }
    }

    /// <summary>Checks whether an attribute is one of the named ones or an XML special attribute.</summary>
    /// <param name="attributeName">The qualified name of the attribute.</param>
    /// <param name="allowed">The allowed attribute names.</param>
    /// <returns>Whether the attribute is allowed.</returns>
    private static bool IsAllowedAttribute(string attributeName, ReadOnlySpan<string> allowed) =>
        attributeName is "xmlns" or "xml:space" or "xml:lang" or "xml:base"
        || attributeName.StartsWith("xmlns:", StringComparison.Ordinal)
        || allowed.Contains(attributeName);

    /// <summary>Reads the value of an unqualified attribute that the element must have.</summary>
    /// <param name="element">The element.</param>
    /// <param name="attribute">The attribute name.</param>
    /// <param name="name">The name to report.</param>
    /// <returns>The attribute value.</returns>
    private static string RequireAttribute(XmlElement element, string attribute, string name) =>
        element.HasAttribute(attribute) ? element.GetAttribute(attribute) : throw Malformed(name);

    /// <summary>Counts the child elements of an element, whatever their name.</summary>
    /// <param name="parent">The parent element.</param>
    /// <returns>The number of child elements.</returns>
    private static int CountElements(XmlElement parent)
    {
        var count = 0;
        for (var node = parent.FirstChild; node is not null; node = node.NextSibling)
        {
            if (node is XmlElement)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Counts the child elements with a name in the XML signature namespace.</summary>
    /// <param name="parent">The parent element.</param>
    /// <param name="name">The local name.</param>
    /// <returns>The number of matching child elements.</returns>
    private static int CountNamed(XmlElement parent, string name)
    {
        var count = 0;
        for (var node = parent.FirstChild; node is not null; node = node.NextSibling)
        {
            if (node is XmlElement element && IsSignatureElement(element, name))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Finds the child element with a name, which may occur once at most.</summary>
    /// <param name="parent">The parent element.</param>
    /// <param name="name">The local name.</param>
    /// <param name="reported">The name to report when the element occurs more than once.</param>
    /// <returns>The element, or null.</returns>
    private static XmlElement? FindSingle(XmlElement parent, string name, string reported)
    {
        XmlElement? result = null;
        for (var node = parent.FirstChild; node is not null; node = node.NextSibling)
        {
            if (node is XmlElement element && IsSignatureElement(element, name))
            {
                result = result is null ? element : throw Malformed(reported);
            }
        }

        return result;
    }

    /// <summary>Finds the child element with a name, which must occur exactly once.</summary>
    /// <param name="parent">The parent element.</param>
    /// <param name="name">The local name.</param>
    /// <param name="reported">The name to report when the element is missing or repeated.</param>
    /// <returns>The element.</returns>
    private static XmlElement RequireSingle(XmlElement parent, string name, string reported) =>
        FindSingle(parent, name, reported) ?? throw Malformed(reported);

    /// <summary>Removes the white space that XML signatures allow inside base64 text and decodes it.</summary>
    /// <param name="text">The base64 text.</param>
    /// <returns>The decoded bytes.</returns>
    private static byte[] DecodeBase64(string text)
    {
        var whiteSpace = 0;
        for (var index = 0; index < text.Length; index++)
        {
            if (char.IsWhiteSpace(text[index]))
            {
                whiteSpace++;
            }
        }

        return Convert.FromBase64String(whiteSpace == 0 ? text : string.Create(text.Length - whiteSpace, text, static (span, source) =>
        {
            var written = 0;
            for (var index = 0; index < source.Length; index++)
            {
                if (char.IsWhiteSpace(source[index]))
                {
                    continue;
                }

                span[written] = source[index];
                written++;
            }
        }));
    }

    /// <summary>Checks the key information element and the X509Data elements in it.</summary>
    /// <param name="keyInfo">The KeyInfo element.</param>
    /// <returns>The same element.</returns>
    private static XmlElement ValidateKeyInfo(XmlElement keyInfo)
    {
        RequireAttributes(keyInfo, KeyInfoName, IdAttribute);
        for (var node = keyInfo.FirstChild; node is not null; node = node.NextSibling)
        {
            if (node is XmlElement data && IsSignatureElement(data, X509DataName) && !HasX509Content(data))
            {
                throw Malformed(X509DataName);
            }
        }

        return keyInfo;
    }

    /// <summary>Checks whether an X509Data element has a child that carries certificate data.</summary>
    /// <param name="data">The X509Data element.</param>
    /// <returns>Whether a child is present.</returns>
    private static bool HasX509Content(XmlElement data)
    {
        for (var node = data.FirstChild; node is not null; node = node.NextSibling)
        {
            if (node is XmlElement child && child.NamespaceURI == SignatureManifest.Namespace
                && child.LocalName is "X509IssuerSerial" or "X509SKI" or "X509SubjectName" or X509CertificateName or "X509CRL")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks that a canonicalization or transform element has no content where the algorithm takes none.</summary>
    /// <param name="element">The CanonicalizationMethod or Transform element.</param>
    /// <param name="algorithm">The algorithm URI.</param>
    /// <param name="name">The name to report.</param>
    private static void RequireNoContent(XmlElement element, string algorithm, string name)
    {
        if (element.HasChildNodes && algorithm is SignatureManifest.Canonicalization or SignatureManifest.CanonicalizationWithComments)
        {
            throw Malformed(name);
        }
    }

    /// <summary>Reads a Reference element.</summary>
    /// <param name="reference">The Reference element.</param>
    /// <returns>The reference.</returns>
    private static SignatureReferenceNode ReadReference(XmlElement reference)
    {
        RequireAttributes(reference, ReferenceName, IdAttribute, UriAttribute, nameof(Type));
        var transforms = FindSingle(reference, TransformsName, TransformsName);
        var digestMethod = RequireSingle(reference, DigestMethodName, DigestMethodPath);
        var digestValue = RequireSingle(reference, DigestValueName, DigestValuePath);
        if (CountElements(reference) != RequiredReferenceChildren + (transforms is null ? 0 : 1))
        {
            throw Malformed(ReferenceName);
        }

        RequireAttributes(digestMethod, DigestMethodPath, AlgorithmAttribute);
        var method = RequireAttribute(digestMethod, AlgorithmAttribute, DigestMethodPath);
        var digest = DecodeBase64(digestValue.InnerText);
        RequireAttributes(digestValue, DigestValuePath);
        var uri = reference.HasAttribute(UriAttribute) ? reference.GetAttribute(UriAttribute) : null;
        return new(reference, digestValue, uri, method, transforms is null ? [] : ReadTransforms(transforms), digest);
    }

    /// <summary>Reads the algorithms of a Transforms element.</summary>
    /// <param name="transforms">The Transforms element.</param>
    /// <returns>The algorithm URIs in order.</returns>
    private static string[] ReadTransforms(XmlElement transforms)
    {
        var count = CountNamed(transforms, nameof(Transform));
        if (count > MaxTransformsPerReference || count != CountElements(transforms))
        {
            throw Malformed(TransformsName);
        }

        var algorithms = new string[count];
        var index = 0;
        for (var node = transforms.FirstChild; node is not null; node = node.NextSibling)
        {
            if (node is XmlElement child)
            {
                algorithms[index] = RequireAttribute(child, AlgorithmAttribute, TransformsName);
                RequireNoContent(child, algorithms[index], TransformsName);
                index++;
            }
        }

        return algorithms;
    }

    /// <summary>Collects the Object elements of a signature.</summary>
    /// <param name="root">The Signature element.</param>
    private void ReadObjects(XmlElement root)
    {
        for (var node = root.FirstChild; node is not null; node = node.NextSibling)
        {
            if (node is XmlElement element && IsSignatureElement(element, ObjectName))
            {
                _objects.Add(element);
            }
        }
    }

    /// <summary>Reads SignedInfo, its algorithms and its references.</summary>
    /// <param name="signedInfo">The SignedInfo element.</param>
    /// <param name="signatureMethod">The SignatureMethod element.</param>
    /// <returns>The canonicalization algorithm URI.</returns>
    private string ReadSignedInfo(XmlElement signedInfo, out XmlElement signatureMethod)
    {
        RequireAttributes(signedInfo, SignedInfoName, IdAttribute);
        var canonicalization = RequireSingle(signedInfo, nameof(CanonicalizationMethod), CanonicalizationPath);
        signatureMethod = RequireSingle(signedInfo, nameof(SignatureMethod), SignatureMethodPath);
        var references = CountNamed(signedInfo, ReferenceName);
        if (references > MaxReferencesPerSignedInfo || CountElements(signedInfo) != RequiredSignedInfoChildren + references)
        {
            throw Malformed(SignedInfoName);
        }

        RequireAttributes(canonicalization, CanonicalizationPath, AlgorithmAttribute);
        var algorithm = RequireAttribute(canonicalization, AlgorithmAttribute, CanonicalizationPath);
        RequireNoContent(canonicalization, algorithm, CanonicalizationPath);
        RequireAttributes(signatureMethod, SignatureMethodPath, AlgorithmAttribute);
        _ = RequireAttribute(signatureMethod, AlgorithmAttribute, SignatureMethodPath);
        for (var node = signedInfo.FirstChild; node is not null; node = node.NextSibling)
        {
            if (node is XmlElement element && IsSignatureElement(element, ReferenceName))
            {
                _references.Add(ReadReference(element));
            }
        }

        return algorithm;
    }
}
