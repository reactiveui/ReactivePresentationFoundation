// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedDocument.cs.
using System.IO;
using System.IO.Packaging;
using System.Windows.Markup;
using System.Xml;
using MS.Internal;

namespace System.Windows.Documents;

/// <content>Loads and validates the document structure parts of a fixed document, which the relationships of its documents and pages lead to.</content>
internal static partial class XpsFixedPageMaterializer
{
    /// <summary>Validates a DocumentStructure part against its schema without creating objects, as <c>XpsValidatingLoader.Validate</c> does.</summary>
    /// <param name="package">The registered open package.</param>
    /// <param name="packageUri">The package location.</param>
    /// <param name="partUri">The location of the part.</param>
    /// <param name="rootElement">The local name that the root element must have.</param>
    /// <returns>The content type of the part.</returns>
    internal static ContentType ValidateStructure(Package package, Uri packageUri, Uri partUri, string rootElement)
    {
        return ReadStructure(package, packageUri, partUri, rootElement, static (reader, _) => Drain(reader), out _);
    }

    /// <summary>Loads a StoryFragments part through validation and the restrictive XAML reader.</summary>
    /// <param name="package">The registered open package.</param>
    /// <param name="packageUri">The package location.</param>
    /// <param name="partUri">The location of the part.</param>
    /// <param name="contentType">The content type of the part.</param>
    /// <returns>The root object; the caller checks that it is a StoryFragments object.</returns>
    internal static object? LoadStoryFragments(Package package, Uri packageUri, Uri partUri, out ContentType contentType)
    {
        contentType = ReadStructure(package, packageUri, partUri, null, MaterializeXml, out var result);
        return result;
    }

    /// <summary>Reads every node of a validated reader.</summary>
    /// <param name="reader">The validating reader.</param>
    /// <returns>Null: no object is created.</returns>
    private static object? Drain(XmlReader reader)
    {
        while (reader.Read())
        {
            // The schema validation of the reader checks each node.
        }

        return null;
    }

    /// <summary>Opens a structure part, builds the validating reader chain and hands the reader to a consumer.</summary>
    /// <param name="package">The registered open package.</param>
    /// <param name="packageUri">The package location.</param>
    /// <param name="partUri">The location of the part.</param>
    /// <param name="rootElement">The local name that the root element must have, or null for any.</param>
    /// <param name="consume">Reads the validated nodes and returns the object they make, if any.</param>
    /// <param name="result">The object the consumer returned.</param>
    /// <returns>The content type of the part.</returns>
    private static ContentType ReadStructure(
        Package package,
        Uri packageUri,
        Uri partUri,
        string? rootElement,
        Func<XmlReader, Uri, object?> consume,
        out object? result)
    {
        ArgumentNullException.ThrowIfNull(package);
        var absolutePartUri = PackUriHelper.Create(packageUri, partUri);
        if (!ReferenceEquals(PackageStore.GetPackage(packageUri), package))
        {
            throw new ArgumentException("The supplied package must be registered under its package URI in PackageStore.", nameof(package));
        }

        var previousOrigin = XpsLoadingContext.ActivePackageUri;
        XpsLoadingContext.ActivePackageUri = packageUri;
        try
        {
            var part = package.GetPart(partUri);
            using var stream = part.GetStream(FileMode.Open, FileAccess.Read);
            result = ReadStructureStream(part.ContentType, stream, packageUri, partUri, absolutePartUri, rootElement, consume);
            return new(part.ContentType);
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previousOrigin;
        }
    }

    /// <summary>Builds the reader chain of a structure part over its stream and runs the consumer.</summary>
    /// <param name="contentType">The content type of the part.</param>
    /// <param name="stream">The stream of the part.</param>
    /// <param name="packageUri">The package location.</param>
    /// <param name="partUri">The location of the part.</param>
    /// <param name="absolutePartUri">The pack URI of the part.</param>
    /// <param name="rootElement">The local name that the root element must have, or null for any.</param>
    /// <param name="consume">Reads the validated nodes and returns the object they make, if any.</param>
    /// <returns>The object the consumer returned.</returns>
    private static object? ReadStructureStream(
        string contentType,
        Stream stream,
        Uri packageUri,
        Uri partUri,
        Uri absolutePartUri,
        string? rootElement,
        Func<XmlReader, Uri, object?> consume)
    {
        XmlReader? source = null;
        XmlReader? compatibility = null;
        XmlReader? schema = null;
        XmlReader? validated = null;
        try
        {
            var policy = XpsPartPolicy.Create(contentType);
            source = XpsXmlSourceReader.CreateSource(stream);
            compatibility = XmlCompatibilityReader.CreateCompatibleReader(source, [policy.RootNamespace, ResourceKeyNamespace]);
            schema = XmlReader.Create(compatibility, policy.CreateSchemaSettings());
            validated = XpsRootUriReader.Create(schema, policy, packageUri, partUri, XpsUriReferenceValidator.Create(policy, null));
            if (rootElement is not null)
            {
                _ = validated.MoveToContent();
                if (!string.Equals(validated.Name, rootElement, StringComparison.Ordinal))
                {
                    throw new FileFormatException(XpsValidationMessages.UnsupportedMimeType);
                }
            }

            return consume(validated, absolutePartUri);
        }
        finally
        {
            using var sourceToDispose = source;
            using var compatibilityToDispose = compatibility;
            using var schemaToDispose = schema;
            using var validatedToDispose = validated;
        }
    }
}
