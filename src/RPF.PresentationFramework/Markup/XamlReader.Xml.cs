// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
using System.Text;
using System.Xaml;
using System.Xml;

namespace System.Windows.Markup;

/// <summary>Provides WPF-specific entry points for loading XAML node readers.</summary>
public partial class XamlReader
{
    /// <summary>Reads XAML text and returns the root object.</summary>
    /// <param name="xamlText">The XAML text.</param>
    /// <returns>The root object created from the XAML text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="xamlText"/> is <see langword="null"/>.</exception>
    public static object Parse(string xamlText) => Parse(xamlText, false);

    /// <summary>Reads XAML text, optionally with the restrictive type allow list, and returns the root object.</summary>
    /// <param name="xamlText">The XAML text.</param>
    /// <param name="useRestrictiveXamlReader">Whether to block types outside the safe allow list.</param>
    /// <returns>The root object created from the XAML text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="xamlText"/> is <see langword="null"/>.</exception>
    public static object Parse(string xamlText, bool useRestrictiveXamlReader)
    {
        StringReader textReader = new(xamlText);
        XmlReader reader = XmlReader.Create(textReader);
        return Load(reader, useRestrictiveXamlReader);
    }

    /// <summary>Reads XAML text using parser context information and returns the root object.</summary>
    /// <param name="xamlText">The XAML text.</param>
    /// <param name="parserContext">The parser context, or null to use defaults.</param>
    /// <returns>The root object created from the XAML text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="xamlText"/> is <see langword="null"/>.</exception>
    public static object Parse(string xamlText, ParserContext parserContext) => Parse(xamlText, parserContext, false);

    /// <summary>Reads XAML text using parser context information, optionally restricted, and returns the root object.</summary>
    /// <param name="xamlText">The XAML text.</param>
    /// <param name="parserContext">The parser context, or null to use defaults.</param>
    /// <param name="useRestrictiveXamlReader">Whether to block types outside the safe allow list.</param>
    /// <returns>The root object created from the XAML text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="xamlText"/> is <see langword="null"/>.</exception>
    public static object Parse(string xamlText, ParserContext parserContext, bool useRestrictiveXamlReader)
    {
        MemoryStream stream = new(Encoding.Default.GetBytes(xamlText));
        return Load(stream, parserContext, useRestrictiveXamlReader);
    }

    /// <summary>Reads XAML from a stream and returns the root object.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <returns>The root object created from the stream.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is <see langword="null"/>.</exception>
    public static object Load(Stream stream) => Load(stream, null, false);

    /// <summary>Reads XAML from a stream, optionally restricted, and returns the root object.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <param name="useRestrictiveXamlReader">Whether to block types outside the safe allow list.</param>
    /// <returns>The root object created from the stream.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is <see langword="null"/>.</exception>
    public static object Load(Stream stream, bool useRestrictiveXamlReader) => Load(stream, null, useRestrictiveXamlReader);

    /// <summary>Reads XAML from a stream using parser context information and returns the root object.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <param name="parserContext">The parser context, or null to use defaults.</param>
    /// <returns>The root object created from the stream.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is <see langword="null"/>.</exception>
    public static object Load(Stream stream, ParserContext parserContext) => Load(stream, parserContext, false);

    /// <summary>Reads XAML from a stream using parser context information, optionally restricted, and returns the root object.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <param name="parserContext">The parser context, or null to use defaults.</param>
    /// <param name="useRestrictiveXamlReader">Whether to block types outside the safe allow list.</param>
    /// <returns>The root object created from the stream.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is <see langword="null"/>.</exception>
    public static object Load(Stream stream, ParserContext parserContext, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(stream);
        parserContext ??= new();
        XmlReader reader = XmlReader.Create(stream, null, parserContext);
        object root = LoadXmlReader(reader, parserContext, useRestrictiveXamlReader);
        stream.Close();
        return root;
    }

    /// <summary>Reads XAML from an XML reader and returns the root object.</summary>
    /// <param name="reader">The XML reader containing XAML.</param>
    /// <returns>The root object created from the XML reader.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <see langword="null"/>.</exception>
    public static object Load(XmlReader reader) => Load(reader, false);

    /// <summary>Reads XAML from an XML reader, optionally restricted, and returns the root object.</summary>
    /// <param name="reader">The XML reader containing XAML.</param>
    /// <param name="useRestrictiveXamlReader">Whether to block types outside the safe allow list.</param>
    /// <returns>The root object created from the XML reader.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <see langword="null"/>.</exception>
    public static object Load(XmlReader reader, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return LoadXmlReader(reader, new(), useRestrictiveXamlReader);
    }

    /// <summary>Creates the WPF XAML reader for XML input and loads its root object.</summary>
    /// <param name="reader">The XML reader containing XAML.</param>
    /// <param name="parserContext">The parser context.</param>
    /// <param name="restrictive">Whether to filter types through the restrictive allow list.</param>
    /// <returns>The root object created from the XML reader.</returns>
    private static object LoadXmlReader(XmlReader reader, ParserContext parserContext, bool restrictive)
    {
        try
        {
            if (parserContext.BaseUri is null || string.IsNullOrEmpty(parserContext.BaseUri.ToString()))
            {
                parserContext.BaseUri = string.IsNullOrEmpty(reader.BaseURI)
                    ? Navigation.BaseUriHelper.PackAppBaseUri
                    : new(reader.BaseURI);
            }

            XamlXmlReaderSettings settings = new()
            {
                IgnoreUidsOnPropertyElements = true,
                BaseUri = parserContext.BaseUri,
                ProvideLineInfo = true
            };
            XamlSchemaContext schemaContext = parserContext.XamlTypeMapper?.SchemaContext ?? GetWpfSchemaContext();
            XamlXmlReader xamlReader = new(reader, schemaContext, settings);
            System.Xaml.XamlReader nodes = restrictive ? RestrictiveXamlNodeReader.Create(xamlReader) : xamlReader;
            object root = Load(nodes, parserContext);
            reader.Close();
            return root;
        }
        catch (Exception exception)
        {
            if (PresentationXamlErrors.IsCritical(exception) || !PresentationXamlErrors.ShouldRewrap(exception, parserContext.BaseUri))
            {
                throw;
            }

            throw PresentationXamlErrors.Wrap(exception, null, parserContext.BaseUri);
        }
    }
}
