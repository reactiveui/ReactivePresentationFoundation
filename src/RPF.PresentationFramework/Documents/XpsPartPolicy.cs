// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, FixedSchema.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.Xml;
using MS.Internal;

namespace System.Windows.Documents;

/// <summary>Supplies WPF's XPS part namespace, URI extraction, and reference policies.</summary>
/// <remarks>This internal policy performs no XML or package loading.</remarks>
internal sealed class XpsPartPolicy
{
    /// <summary>The XPS media type prefix.</summary>
    private const string MediaTypePrefix = "application/vnd.ms-package.xps-";

    /// <summary>The fixed payload namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The document structure namespace.</summary>
    private const string StructureNamespace = "http://schemas.microsoft.com/xps/2005/06/documentstructure";

    /// <summary>The image-conversion markup extension prefix.</summary>
    private const string ConvertedBitmapPrefix = "{ColorConvertedBitmap ";

    /// <summary>The color-context URI prefix.</summary>
    private const string ContextColorPrefix = "ContextColor ";

    /// <summary>Whether Source attributes must reject dictionary chaining.</summary>
    private readonly bool _resourceDictionary;

    /// <summary>The original content type used to create independent schema settings.</summary>
    private readonly string _contentType;

    /// <summary>Initializes a new instance of the <see cref="XpsPartPolicy"/> class.</summary>
    /// <param name="contentType">The declared content type.</param>
    /// <param name="structure">Whether the part uses the document structure schema.</param>
    /// <param name="resourceDictionary">Whether the part is a resource dictionary.</param>
    /// <param name="fixedPage">Whether the part declares a required resource set.</param>
    /// <param name="allowsMultipleReferences">Whether different XML nodes may refer to the same URI.</param>
    private XpsPartPolicy(string contentType, bool structure, bool resourceDictionary, bool fixedPage, bool allowsMultipleReferences)
    {
        _contentType = contentType;
        _resourceDictionary = resourceDictionary;
        RootNamespace = structure ? StructureNamespace : FixedNamespace;
        HasUriAttributes = !structure;
        HasRequiredResources = fixedPage;
        AllowsMultipleReferences = allowsMultipleReferences;
    }

    /// <summary>Gets the exact supported root namespace.</summary>
    internal string RootNamespace { get; }

    /// <summary>Gets a value indicating whether this schema extracts resource URI attributes.</summary>
    internal bool HasUriAttributes { get; }

    /// <summary>Gets a value indicating whether this part declares its own required resource set.</summary>
    internal bool HasRequiredResources { get; }

    /// <summary>Gets a value indicating whether different source nodes may refer to the same URI.</summary>
    internal bool AllowsMultipleReferences { get; }

    /// <summary>Creates the policy for one of WPF's six supported XPS part media types.</summary>
    /// <param name="contentType">The parameter-free content type.</param>
    /// <returns>The trusted part policy.</returns>
    internal static XpsPartPolicy Create(string contentType)
    {
        ContentType type = new(contentType);
        bool sequence = Matches(type, "fixeddocumentsequence+xml");
        bool document = Matches(type, "fixeddocument+xml");
        bool page = Matches(type, "fixedpage+xml");
        bool dictionary = Matches(type, "resourcedictionary+xml");
        bool structure = Matches(type, "documentstructure+xml") || Matches(type, "storyfragments+xml");
        if (!sequence && !document && !page && !dictionary && !structure)
        {
            throw new FileFormatException(XpsValidationMessages.UnsupportedMimeType);
        }

        return new(contentType, structure, dictionary, page, !sequence && !document);
    }

    /// <summary>Creates fresh schema settings for this part policy.</summary>
    /// <returns>The independently compiled schema settings.</returns>
    internal XmlReaderSettings CreateSchemaSettings() => XpsSchemaSettings.Create(_contentType);

    /// <summary>Checks the first element's namespace without constraining its local name.</summary>
    /// <param name="namespaceUri">The namespace read from the XML element.</param>
    /// <returns>Whether the namespace is accepted.</returns>
    internal bool IsValidRootNamespace(string namespaceUri) => namespaceUri.Equals(RootNamespace, StringComparison.Ordinal);

    /// <summary>Extracts resource URI tokens using WPF's exact attribute-name and whitespace rules.</summary>
    /// <param name="name">The attribute name supplied by the consuming XML accessor.</param>
    /// <param name="value">The unmodified attribute value.</param>
    /// <returns>The URI tokens, including empty tokens, or null when this attribute has no resource URIs.</returns>
    internal string[]? ExtractUriFromAttribute(string name, string value)
    {
        if (!HasUriAttributes)
        {
            return null;
        }

        if (name.Equals("Source", StringComparison.Ordinal))
        {
            if (_resourceDictionary)
            {
                throw new FileFormatException(XpsValidationMessages.UnsupportedMimeType);
            }

            return [value];
        }

        if (name.Equals("FontUri", StringComparison.Ordinal))
        {
            return [value];
        }

        if (name.Equals("ImageSource", StringComparison.Ordinal))
        {
            return value.StartsWith(ConvertedBitmapPrefix, StringComparison.Ordinal)
                ? value[ConvertedBitmapPrefix.Length..].Split([' ', '}'])
                : [value];
        }

        return ExtractColorUri(name, value);
    }

    /// <summary>Extracts the profile URI from supported ContextColor attributes.</summary>
    /// <param name="name">The attribute name.</param>
    /// <param name="value">The unmodified attribute value.</param>
    /// <returns>The color-profile URI token, or null.</returns>
    private static string[]? ExtractColorUri(string name, string value)
    {
        if (!name.Equals("Color", StringComparison.Ordinal) && !name.Equals("Fill", StringComparison.Ordinal) && !name.Equals("Stroke", StringComparison.Ordinal))
        {
            return null;
        }

        ReadOnlySpan<char> color = value.AsSpan().Trim();
        if (!color.StartsWith(ContextColorPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        color = color[ContextColorPrefix.Length..].Trim();
        int separator = color.IndexOf(' ');
        return separator >= 0 ? [color[..separator].ToString()] : null;
    }

    /// <summary>Matches a parameter-free XPS content type with ASCII-insensitive media type comparison.</summary>
    /// <param name="actual">The declared content type.</param>
    /// <param name="suffix">The supported XPS media type suffix.</param>
    /// <returns>Whether the media type agrees.</returns>
    private static bool Matches(ContentType actual, string suffix) => new ContentType($"{MediaTypePrefix}{suffix}").AreTypeAndSubTypeEqual(actual);
}
