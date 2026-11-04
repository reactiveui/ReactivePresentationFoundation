// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, FixedSchema.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.Xml;
using System.Xml.Resolvers;
using System.Xml.Schema;
using MS.Internal;

namespace System.Windows.Documents;

/// <summary>Creates schema validation settings from the pinned WPF XPS schema resources.</summary>
/// <remarks>
/// This unwired foundation performs no XML compatibility preprocessing, root namespace validation,
/// package checks, resource checks, or object construction. External schema resolution is disabled.
/// </remarks>
internal static class XpsSchemaSettings
{
    /// <summary>The XPS fixed payload namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The XPS document structure namespace.</summary>
    private const string StructureNamespace = "http://schemas.microsoft.com/xps/2005/06/documentstructure";

    /// <summary>The XPS media type prefix.</summary>
    private const string MediaTypePrefix = "application/vnd.ms-package.xps-";

    /// <summary>Creates independent schema settings for a supported XPS part content type.</summary>
    /// <param name="contentType">The part's declared media type.</param>
    /// <returns>Fresh validation settings with independently compiled schema sets.</returns>
    /// <exception cref="FileFormatException">The content type is unsupported.</exception>
    internal static XmlReaderSettings Create(string contentType)
    {
        ContentType type = new(contentType);
        bool fixedPayload = Matches(type, "fixeddocumentsequence+xml") || Matches(type, "fixeddocument+xml") ||
            Matches(type, "fixedpage+xml") || Matches(type, "resourcedictionary+xml");
        bool structure = Matches(type, "documentstructure+xml") || Matches(type, "storyfragments+xml");
        if (!fixedPayload && !structure)
        {
            throw new FileFormatException("The XPS part content type has no supported schema.");
        }

        XmlReaderSettings settings = new()
        {
            ValidationType = ValidationType.Schema,
            ValidationFlags = XmlSchemaValidationFlags.ProcessIdentityConstraints | XmlSchemaValidationFlags.ReportValidationWarnings,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
        };

        // A non-null resolver activates System.Xml's built-in XML namespace schema for xml:lang.
        // No preloaded DTDs or fallback resolver means external resources cannot be resolved.
        settings.Schemas.XmlResolver = new XmlPreloadedResolver(XmlKnownDtds.None);
        if (fixedPayload)
        {
            AddSchema(settings.Schemas, FixedNamespace, "s0schema.xsd");
            AddSchema(settings.Schemas, null, "rdkey.xsd");
        }
        else
        {
            AddSchema(settings.Schemas, StructureNamespace, "DocStructure.xsd");
        }

        settings.Schemas.Compile();
        settings.Schemas.XmlResolver = null;
        return settings;
    }

    /// <summary>Checks the exact parameter-free media type, ignoring ASCII case.</summary>
    /// <param name="actual">The declared content type.</param>
    /// <param name="suffix">The suffix after the standard XPS media type prefix.</param>
    /// <returns>Whether the content type matches.</returns>
    private static bool Matches(ContentType actual, string suffix) => new ContentType($"{MediaTypePrefix}{suffix}").AreTypeAndSubTypeEqual(actual);

    /// <summary>Adds an exact pinned embedded XSD without resolving external resources.</summary>
    /// <param name="schemas">The receiving schema set.</param>
    /// <param name="namespaceUri">The expected target namespace, or null to use the schema declaration.</param>
    /// <param name="resourceName">The embedded XSD filename.</param>
    private static void AddSchema(XmlSchemaSet schemas, string? namespaceUri, string resourceName)
    {
        using Stream stream = typeof(XpsSchemaSettings).Assembly.GetManifestResourceStream($"RPF.Xps.Schemas.{resourceName}") ??
            throw new InvalidOperationException("A pinned XPS schema resource is missing.");
        using XmlReader reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        _ = schemas.Add(namespaceUri, reader);
    }
}
