// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from .NET Foundation MIT-licensed public WPF source.
// See validation/COHORTS.md (cohort XamlServicesParity); license: third-party/dotnet-wpf/LICENSE.TXT and LICENSE.TXT.
using System.Globalization;
using System.IO;
using System.Xml;

namespace System.Xaml;

#nullable disable annotations

// Reader ownership and success-only writer closing are observable contracts.
// In particular, do not add using/finally around the supplied XAML reader or
// writer, the internal object writer, or the eagerly constructed object reader.
/// <summary>Loads, saves, and copies XAML using the public reader and writer contracts.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Reliability",
    "CA2000",
    Justification = "Reader ownership and success-only writer closing preserve the canonical bridge's observable disposal boundaries.")]
public static class XamlServices
{
    /// <summary>Creates an object graph from XAML text.</summary>
    /// <param name="xaml">The XAML text.</param>
    /// <returns>The resulting root object, which may be null.</returns>
    public static object Parse(string xaml)
    {
        ArgumentNullException.ThrowIfNull(xaml);
        var textReader = new StringReader(xaml);
        using var xmlReader = XmlReader.Create(textReader);
        var xamlReader = new XamlXmlReader(xmlReader);
        return Load(xamlReader);
    }

    /// <summary>Creates an object graph from a XAML file or URI.</summary>
    /// <param name="fileName">The XAML file name or URI.</param>
    /// <returns>The resulting root object, which may be null.</returns>
    public static object Load(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        using var xmlReader = XmlReader.Create(fileName);
        var xamlReader = new XamlXmlReader(xmlReader);
        return Load(xamlReader);
    }

    /// <summary>Creates an object graph from a XAML byte stream.</summary>
    /// <param name="stream">The input stream, which remains open.</param>
    /// <returns>The resulting root object, which may be null.</returns>
    public static object Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var xmlReader = XmlReader.Create(stream);
        var xamlReader = new XamlXmlReader(xmlReader);
        return Load(xamlReader);
    }

    /// <summary>Creates an object graph from a XAML character reader.</summary>
    /// <param name="textReader">The input reader, which remains open.</param>
    /// <returns>The resulting root object, which may be null.</returns>
    public static object Load(TextReader textReader)
    {
        ArgumentNullException.ThrowIfNull(textReader);
        using var xmlReader = XmlReader.Create(textReader);
        var xamlReader = new XamlXmlReader(xmlReader);
        return Load(xamlReader);
    }

    /// <summary>Creates an object graph from an XML reader.</summary>
    /// <param name="xmlReader">The input reader, which remains open.</param>
    /// <returns>The resulting root object, which may be null.</returns>
    public static object Load(XmlReader xmlReader)
    {
        ArgumentNullException.ThrowIfNull(xmlReader);
        using var xamlReader = new XamlXmlReader(xmlReader);
        return Load(xamlReader);
    }

    /// <summary>Creates an object graph from a XAML node reader.</summary>
    /// <param name="xamlReader">The input reader, which remains open.</param>
    /// <returns>The resulting root object, which may be null.</returns>
    public static object Load(XamlReader xamlReader)
    {
        ArgumentNullException.ThrowIfNull(xamlReader);
        var objectWriter = new XamlObjectWriter(xamlReader.SchemaContext);
        Transform(xamlReader, objectWriter);
        return objectWriter.Result;
    }

    /// <summary>Copies subsequent XAML nodes and closes the writer on success.</summary>
    /// <param name="xamlReader">The input reader, which remains open.</param>
    /// <param name="xamlWriter">The writer receiving the nodes.</param>
    public static void Transform(XamlReader xamlReader, XamlWriter xamlWriter) =>
        Transform(xamlReader, xamlWriter, true);

    /// <summary>Copies subsequent XAML nodes with optional writer closing on success.</summary>
    /// <param name="xamlReader">The input reader, which remains open.</param>
    /// <param name="xamlWriter">The writer receiving the nodes.</param>
    /// <param name="closeWriter">Whether to close the writer after the input ends successfully.</param>
    public static void Transform(XamlReader xamlReader, XamlWriter xamlWriter, bool closeWriter)
    {
        ArgumentNullException.ThrowIfNull(xamlReader);
        ArgumentNullException.ThrowIfNull(xamlWriter);
        var lineInfo = xamlReader as IXamlLineInfo;
        var lineConsumer = xamlWriter as IXamlLineInfoConsumer;
        var passLineInfo = lineInfo?.HasLineInfo == true &&
            lineConsumer?.ShouldProvideLineInfo == true;

        while (xamlReader.Read())
        {
            if (passLineInfo && lineInfo!.LineNumber != 0)
            {
                lineConsumer!.SetLineInfo(lineInfo.LineNumber, lineInfo.LinePosition);
            }

            xamlWriter.WriteNode(xamlReader);
        }

        if (!closeWriter)
        {
            return;
        }

        xamlWriter.Close();
    }

    /// <summary>Serializes an object graph as formatted XAML text.</summary>
    /// <param name="instance">The object graph, or null.</param>
    /// <returns>The serialized XAML.</returns>
    public static string Save(object instance)
    {
        var textWriter = new StringWriter(CultureInfo.CurrentCulture);
        using (var xmlWriter = XmlWriter.Create(textWriter, CreateWriterSettings()))
        {
            Save(xmlWriter, instance);
        }

        return textWriter.ToString();
    }

    /// <summary>Serializes an object graph as formatted XAML to a file.</summary>
    /// <param name="fileName">The output file name.</param>
    /// <param name="instance">The object graph, or null.</param>
    public static void Save(string fileName, object instance)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        if (fileName.Length == 0)
        {
            throw new ArgumentException("The string is null or empty.", nameof(fileName));
        }

        using var xmlWriter = XmlWriter.Create(fileName, CreateWriterSettings());
        Save(xmlWriter, instance);
        xmlWriter.Flush();
    }

    /// <summary>Serializes an object graph as formatted UTF-8 XAML to a stream.</summary>
    /// <param name="stream">The output stream, which remains open.</param>
    /// <param name="instance">The object graph, or null.</param>
    public static void Save(Stream stream, object instance)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var xmlWriter = XmlWriter.Create(stream, CreateWriterSettings());
        Save(xmlWriter, instance);
        xmlWriter.Flush();
    }

    /// <summary>Serializes an object graph as formatted XAML to a character writer.</summary>
    /// <param name="writer">The output writer, which remains open.</param>
    /// <param name="instance">The object graph, or null.</param>
    public static void Save(TextWriter writer, object instance)
    {
        ArgumentNullException.ThrowIfNull(writer);
        using var xmlWriter = XmlWriter.Create(writer, CreateWriterSettings());
        Save(xmlWriter, instance);
        xmlWriter.Flush();
    }

    /// <summary>Serializes an object graph to an XML writer and closes that writer.</summary>
    /// <param name="writer">The output XML writer.</param>
    /// <param name="instance">The object graph, or null.</param>
    public static void Save(XmlWriter writer, object instance)
    {
        ArgumentNullException.ThrowIfNull(writer);
        using var xamlWriter = new XamlXmlWriter(writer, new XamlSchemaContext());
        Save(xamlWriter, instance);
    }

    /// <summary>Serializes an object graph as nodes and closes the writer on success.</summary>
    /// <param name="writer">The output XAML writer.</param>
    /// <param name="instance">The object graph, or null.</param>
    public static void Save(XamlWriter writer, object instance)
    {
        ArgumentNullException.ThrowIfNull(writer);
        var objectReader = new XamlObjectReader(instance, writer.SchemaContext);
        Transform(objectReader, writer);
    }

    /// <summary>Creates independent settings for formatted output without a declaration.</summary>
    /// <returns>The settings for one XML writer.</returns>
    private static XmlWriterSettings CreateWriterSettings() => new()
    {
        Indent = true,
        OmitXmlDeclaration = true,
    };
}
