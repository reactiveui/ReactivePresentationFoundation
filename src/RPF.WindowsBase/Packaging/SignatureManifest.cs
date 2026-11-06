// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Xml;
using MS.Internal;

namespace System.IO.Packaging;

/// <summary>Reads and writes the OPC subset of XML signature manifest references.</summary>
internal static class SignatureManifest
{
    /// <summary>The XMLDSIG namespace.</summary>
    internal const string Namespace = "http://www.w3.org/2000/09/xmldsig#";

    /// <summary>The OPC digital signature namespace.</summary>
    internal const string OpcNamespace = "http://schemas.openxmlformats.org/package/2006/digital-signature";

    /// <summary>The relationship transform algorithm URI.</summary>
    internal const string RelationshipTransform = "http://schemas.openxmlformats.org/package/2006/RelationshipTransform";

    /// <summary>The inclusive XML canonicalization algorithm URI.</summary>
    internal const string Canonicalization = "http://www.w3.org/TR/2001/REC-xml-c14n-20010315";

    /// <summary>The inclusive canonicalization algorithm URI retaining comments.</summary>
    internal const string CanonicalizationWithComments = $"{Canonicalization}#WithComments";

    /// <summary>The authenticated content type query prefix.</summary>
    private const string ContentTypePrefix = "?ContentType=";

    /// <summary>The XML signature algorithm attribute.</summary>
    private const string AlgorithmAttribute = "Algorithm";

    /// <summary>Checks whether OPC supports this canonicalization algorithm.</summary>
    /// <param name="algorithm">The algorithm.</param>
    /// <returns>The validated result.</returns>
    internal static bool IsSupportedCanonicalization(string algorithm) => algorithm is Canonicalization or CanonicalizationWithComments;

    /// <summary>Binds a validated package part name to its content type.</summary>
    /// <param name="partUri">The partUri.</param>
    /// <param name="contentType">The contentType.</param>
    /// <returns>The validated result.</returns>
    internal static string CreateReferenceUri(Uri partUri, string contentType)
    {
        _ = new ContentType(contentType);

        // Validate a plain Uri: the packaging helper can return a derived Uri whose
        // lazily initialized normalization cache is incomplete for relationship parts.
        _ = PackUriHelper.GetNormalizedPartUri(new(partUri.OriginalString, partUri.IsAbsoluteUri ? UriKind.Absolute : UriKind.Relative));
        return partUri.OriginalString + ContentTypePrefix + contentType;
    }

    /// <summary>Reads the authenticated references in an OPC manifest.</summary>
    /// <param name="manifest">The manifest.</param>
    /// <returns>The validated result.</returns>
    internal static IReadOnlyList<Entry> Parse(XmlElement manifest)
    {
        RequireName(manifest, "Manifest", Namespace);
        var entries = new List<Entry>();
        foreach (var reference in Elements(manifest))
        {
            entries.Add(ParseReference(reference));
        }

        return entries.Count == 0 ? throw new XmlException("An OPC manifest must contain a reference.") : entries;
    }

    /// <summary>Writes and validates an OPC manifest.</summary>
    /// <param name="document">The document.</param>
    /// <param name="entries">The entries.</param>
    /// <returns>The validated result.</returns>
    internal static XmlElement Serialize(XmlDocument document, IEnumerable<Entry> entries)
    {
        var manifest = document.CreateElement("Manifest", Namespace);
        foreach (var entry in entries)
        {
            var reference = document.CreateElement("Reference", Namespace);
            reference.SetAttribute("URI", CreateReferenceUri(entry.PartUri, entry.ContentType));
            if (entry.Transforms.Count > 0)
            {
                var transforms = document.CreateElement("Transforms", Namespace);
                foreach (var algorithm in entry.Transforms)
                {
                    _ = transforms.AppendChild(SerializeTransform(document, entry, algorithm));
                }

                _ = reference.AppendChild(transforms);
            }

            var method = document.CreateElement("DigestMethod", Namespace);
            method.SetAttribute(AlgorithmAttribute, entry.DigestAlgorithm);
            _ = reference.AppendChild(method);
            var value = document.CreateElement("DigestValue", Namespace);
            value.InnerText = Convert.ToBase64String(entry.DigestValue);
            _ = reference.AppendChild(value);
            _ = manifest.AppendChild(reference);
        }

        if (manifest.HasChildNodes)
        {
            _ = Parse(manifest);
        }

        return manifest;
    }

    /// <summary>Reads one part reference and its ordered transforms.</summary>
    /// <param name="reference">The reference.</param>
    /// <returns>The validated result.</returns>
    private static Entry ParseReference(XmlElement reference)
    {
        RequireName(reference, "Reference", Namespace);
        RequireAttributes(reference, "URI");
        var referenceUri = reference.GetAttribute("URI");
        var separator = GetContentTypeSeparator(referenceUri);
        var partUri = ParsePartUri(referenceUri, separator);
        var contentType = referenceUri[(separator + ContentTypePrefix.Length)..];

        string? digestAlgorithm = null;
        byte[]? digestValue = null;
        List<string>? transforms = null;
        var selectors = new List<PackageRelationshipSelector>();
        foreach (var child in Elements(reference))
        {
            RequireName(child, child.LocalName, Namespace);
            if (child.LocalName == "DigestMethod" && digestAlgorithm is null)
            {
                RequireAttributes(child, AlgorithmAttribute);
                digestAlgorithm = child.GetAttribute(AlgorithmAttribute);
                RequireNoContent(child);
            }
            else if (child.LocalName == "DigestValue" && digestValue is null)
            {
                digestValue = ParseDigestValue(child);
            }
            else if (child.LocalName == "Transforms" && transforms is null)
            {
                transforms = ParseTransforms(child, partUri, selectors);
            }
            else
            {
                throw new XmlException("Unexpected or duplicate manifest reference element.");
            }
        }

        return CreateEntry(partUri, contentType, digestAlgorithm, digestValue, transforms, selectors);
    }

    /// <summary>Checks the required digest fields and constructs a manifest entry.</summary>
    /// <param name="partUri">The referenced part URI.</param>
    /// <param name="contentType">The authenticated content type.</param>
    /// <param name="algorithm">The parsed digest algorithm.</param>
    /// <param name="digest">The parsed digest bytes.</param>
    /// <param name="transforms">The ordered transform URIs.</param>
    /// <param name="selectors">The selected relationships.</param>
    /// <returns>The validated manifest entry.</returns>
    private static Entry CreateEntry(Uri partUri, string contentType, string? algorithm, byte[]? digest, List<string>? transforms, List<PackageRelationshipSelector> selectors) =>
        new(
            partUri,
            contentType,
            algorithm ?? throw new XmlException("Missing digest algorithm."),
            digest ?? throw new XmlException("Missing digest value."),
            transforms ?? [],
            selectors);

    /// <summary>Validates the content type query prefix.</summary>
    /// <param name="referenceUri">The manifest reference URI.</param>
    /// <returns>The index of the query delimiter.</returns>
    private static int GetContentTypeSeparator(string referenceUri)
    {
        var separator = referenceUri.IndexOf('?');
        if (separator > 0 && referenceUri.AsSpan(separator).StartsWith(ContentTypePrefix, StringComparison.Ordinal))
        {
            return separator;
        }

        throw new XmlException("Malformed package part reference URI.");
    }

    /// <summary>Validates the referenced part name and content type.</summary>
    /// <param name="referenceUri">The referenceUri.</param>
    /// <param name="separator">The separator.</param>
    /// <returns>The validated result.</returns>
    private static Uri ParsePartUri(string referenceUri, int separator)
    {
        try
        {
            _ = new ContentType(referenceUri[(separator + ContentTypePrefix.Length)..]);
            var uri = new Uri(referenceUri[..separator], UriKind.Relative);
            _ = PackUriHelper.GetNormalizedPartUri(uri);
            return uri;
        }
        catch (ArgumentException exception)
        {
            throw new XmlException("Malformed package part reference URI.", exception);
        }
    }

    /// <summary>Reads a base64 digest value.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The validated result.</returns>
    private static byte[] ParseDigestValue(XmlElement element)
    {
        RequireAttributes(element);
        if (string.IsNullOrWhiteSpace(element.InnerText))
        {
            throw new XmlException("Missing digest value.");
        }

        foreach (XmlNode child in element.ChildNodes)
        {
            if (child is XmlElement)
            {
                throw new XmlException("DigestValue must contain text only.");
            }
        }

        try
        {
            return Convert.FromBase64String(element.InnerText);
        }
        catch (FormatException exception)
        {
            throw new XmlException("Malformed digest value.", exception);
        }
    }

    /// <summary>Writes a canonicalization or relationship transform.</summary>
    /// <param name="document">The document.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="algorithm">The algorithm.</param>
    /// <returns>The validated result.</returns>
    private static XmlElement SerializeTransform(XmlDocument document, Entry entry, string algorithm)
    {
        var transform = document.CreateElement("Transform", Namespace);
        transform.SetAttribute(AlgorithmAttribute, algorithm);
        if (algorithm != RelationshipTransform)
        {
            return transform;
        }

        foreach (var selector in entry.RelationshipSelectors)
        {
            var byId = selector.SelectorType == PackageRelationshipSelectorType.Id;
            var selection = document.CreateElement("opc", byId ? "RelationshipReference" : "RelationshipsGroupReference", OpcNamespace);
            selection.SetAttribute(byId ? "SourceId" : "SourceType", selector.SelectionCriteria);
            _ = transform.AppendChild(selection);
        }

        return transform;
    }

    /// <summary>Reads supported transforms and enforces relationship canonicalization.</summary>
    /// <param name="container">The container.</param>
    /// <param name="partUri">The partUri.</param>
    /// <param name="selectors">The selectors.</param>
    /// <returns>The validated result.</returns>
    private static List<string> ParseTransforms(XmlElement container, Uri partUri, List<PackageRelationshipSelector> selectors)
    {
        RequireAttributes(container);
        var transforms = new List<string>();
        var relationshipIndex = -1;
        foreach (var transform in Elements(container))
        {
            RequireName(transform, "Transform", Namespace);
            RequireAttributes(transform, AlgorithmAttribute);
            var algorithm = transform.GetAttribute(AlgorithmAttribute);
            if (algorithm == RelationshipTransform)
            {
                if (relationshipIndex >= 0)
                {
                    throw new XmlException("Duplicate relationship transform.");
                }

                relationshipIndex = transforms.Count;
                ParseSelectors(transform, partUri, selectors);
            }
            else
            {
                if (!IsSupportedCanonicalization(algorithm))
                {
                    throw new InvalidOperationException("Unsupported OPC canonicalization transform.");
                }

                RequireNoContent(transform);
                RequireEmptyElement(transform);
            }

            transforms.Add(algorithm);
        }

        if (transforms.Count == 0 || relationshipIndex == transforms.Count - 1)
        {
            throw new XmlException("A relationship transform must be followed by canonicalization.");
        }

        return transforms;
    }

    /// <summary>Reads relationship ID and relationship type selectors.</summary>
    /// <param name="transform">The transform.</param>
    /// <param name="partUri">The partUri.</param>
    /// <param name="selectors">The selectors.</param>
    private static void ParseSelectors(XmlElement transform, Uri partUri, List<PackageRelationshipSelector> selectors)
    {
        var source = PackUriHelper.GetSourcePartUriFromRelationshipPartUri(partUri);
        foreach (var selection in Elements(transform))
        {
            RequireName(selection, selection.LocalName, OpcNamespace);
            var kind = selection.LocalName switch
            {
                "RelationshipReference" => PackageRelationshipSelectorType.Id,
                "RelationshipsGroupReference" => PackageRelationshipSelectorType.Type,
                _ => throw new XmlException("Unsupported relationship selector."),
            };
            var attribute = kind == PackageRelationshipSelectorType.Id ? "SourceId" : "SourceType";
            RequireAttributes(selection, attribute);
            RequireNoContent(selection);
            RequireEmptyElement(selection);
            selectors.Add(new(source, kind, selection.GetAttribute(attribute)));
        }
    }

    /// <summary>Enumerates child elements while rejecting unexpected text.</summary>
    /// <param name="parent">The parent.</param>
    /// <returns>The validated result.</returns>
    private static IEnumerable<XmlElement> Elements(XmlElement parent)
    {
        foreach (XmlNode child in parent.ChildNodes)
        {
            if (child is XmlElement element)
            {
                yield return element;
            }
            else if (child.NodeType is not (XmlNodeType.Comment or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace) && !string.IsNullOrWhiteSpace(child.Value))
            {
                throw new XmlException("Unexpected manifest text.");
            }
        }
    }

    /// <summary>Checks an element name and namespace.</summary>
    /// <param name="element">The element.</param>
    /// <param name="localName">The localName.</param>
    /// <param name="xmlNamespace">The xmlNamespace.</param>
    private static void RequireName(XmlElement element, string localName, string xmlNamespace)
    {
        if (element.LocalName == localName && element.NamespaceURI == xmlNamespace)
        {
            return;
        }

        throw new XmlException("Unexpected manifest element.");
    }

    /// <summary>Checks the exact non-namespace attributes.</summary>
    /// <param name="element">The element.</param>
    /// <param name="required">The required.</param>
    private static void RequireAttributes(XmlElement element, string? required = null)
    {
        var count = 0;
        foreach (XmlAttribute attribute in element.Attributes)
        {
            if (attribute.NamespaceURI != "http://www.w3.org/2000/xmlns/")
            {
                count++;
            }
        }

        if (count == (required is null ? 0 : 1) && (required is null || element.GetAttribute(required).Length != 0))
        {
            return;
        }

        throw new XmlException("Unexpected or missing manifest attribute.");
    }

    /// <summary>Rejects content in an empty manifest element.</summary>
    /// <param name="element">The element.</param>
    private static void RequireNoContent(XmlElement element)
    {
        if (!element.HasChildNodes)
        {
            return;
        }

        throw new XmlException("This manifest element must be empty.");
    }

    /// <summary>Requires the empty-element XML form used by OPC transforms.</summary>
    /// <param name="element">The transform or relationship selector.</param>
    private static void RequireEmptyElement(XmlElement element)
    {
        if (element.IsEmpty)
        {
            return;
        }

        throw new XmlException("This manifest element must use the empty-element form.");
    }

    /// <summary>The bytes and metadata authenticated by one manifest reference.</summary>
    /// <param name="PartUri">The referenced package part.</param>
    /// <param name="ContentType">The authenticated content type.</param>
    /// <param name="DigestAlgorithm">The digest algorithm URI.</param>
    /// <param name="DigestValue">The expected digest bytes.</param>
    /// <param name="Transforms">The ordered transform algorithm URIs.</param>
    /// <param name="RelationshipSelectors">The selected relationships.</param>
    internal sealed record Entry(
        Uri PartUri,
        string ContentType,
        string DigestAlgorithm,
        byte[] DigestValue,
        IReadOnlyList<string> Transforms,
        IReadOnlyList<PackageRelationshipSelector> RelationshipSelectors)
    {
        /// <summary>Gets whether the reference applies the OPC relationship transform.</summary>
        internal bool IsRelationshipEntry
        {
            get
            {
                foreach (var transform in Transforms)
                {
                    if (transform == RelationshipTransform)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
