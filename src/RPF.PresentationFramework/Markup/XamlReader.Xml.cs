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
    public static object Parse(string xamlText)
    {
        StringReader textReader = new(xamlText);
        XmlReader reader = XmlReader.Create(textReader);
        return Load(reader);
    }

    /// <summary>Reads XAML text using parser context information and returns the root object.</summary>
    /// <param name="xamlText">The XAML text.</param>
    /// <param name="parserContext">The parser context, or null to use defaults.</param>
    /// <returns>The root object created from the XAML text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="xamlText"/> is <see langword="null"/>.</exception>
    public static object Parse(string xamlText, ParserContext parserContext)
    {
        MemoryStream stream = new(Encoding.Default.GetBytes(xamlText));
        return Load(stream, parserContext);
    }

    /// <summary>Reads XAML from a stream and returns the root object.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <returns>The root object created from the stream.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is <see langword="null"/>.</exception>
    public static object Load(Stream stream)
    {
        return Load(stream, null);
    }

    /// <summary>Reads XAML from a stream using parser context information and returns the root object.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <param name="parserContext">The parser context, or null to use defaults.</param>
    /// <returns>The root object created from the stream.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is <see langword="null"/>.</exception>
    public static object Load(Stream stream, ParserContext parserContext)
    {
        ArgumentNullException.ThrowIfNull(stream);
        parserContext ??= new();
        XmlReader reader = XmlReader.Create(stream, null, parserContext);
        object root = LoadXmlReader(reader, parserContext);
        stream.Close();
        return root;
    }

    /// <summary>Reads XAML from an XML reader and returns the root object.</summary>
    /// <param name="reader">The XML reader containing XAML.</param>
    /// <returns>The root object created from the XML reader.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <see langword="null"/>.</exception>
    public static object Load(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return LoadXmlReader(reader, new());
    }

    /// <summary>Creates the WPF XAML reader for XML input and loads its root object.</summary>
    /// <param name="reader">The XML reader containing XAML.</param>
    /// <param name="parserContext">The parser context.</param>
    /// <returns>The root object created from the XML reader.</returns>
    private static object LoadXmlReader(XmlReader reader, ParserContext parserContext)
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
            object root = Load(xamlReader, parserContext);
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
