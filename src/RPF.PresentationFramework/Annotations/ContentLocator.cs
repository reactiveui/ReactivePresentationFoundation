// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

namespace System.Windows.Annotations;

/// <summary>Locates a range of content as an ordered list of content locator parts.</summary>
public sealed class ContentLocator : ContentLocatorBase, IXmlSerializable
{
    /// <summary>Gets the parts that locate the content, in order.</summary>
    public Collection<ContentLocatorPart> Parts { get; } = new();

    /// <summary>Creates a deep copy of the locator, including its parts.</summary>
    /// <returns>The copy, which is a <see cref="ContentLocator"/>.</returns>
    public override object Clone()
    {
        var copy = new ContentLocator();
        foreach (var part in Parts)
        {
            copy.Parts.Add((ContentLocatorPart)part.Clone());
        }

        return copy;
    }

    /// <summary>Gets the XML schema of the locator, which is not defined.</summary>
    /// <returns>Null.</returns>
    public XmlSchema? GetSchema() => null;

    /// <summary>Determines whether the locator starts with the parts of another locator.</summary>
    /// <param name="locator">The locator whose parts must match the start of this one.</param>
    /// <returns>True when the first parts of this locator equal every part of <paramref name="locator"/>.</returns>
    public bool StartsWith(ContentLocator locator)
    {
        ArgumentNullException.ThrowIfNull(locator);
        if (locator.Parts.Count > Parts.Count)
        {
            return false;
        }

        for (var index = 0; index < locator.Parts.Count; index++)
        {
            if (!Parts[index].Equals(locator.Parts[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads the parts of the locator from XML.</summary>
    /// <param name="reader">The reader, positioned on the locator element.</param>
    public void ReadXml(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        AnnotationXml.CheckForNonNamespaceAttribute(reader, AnnotationXml.LocatorElement);
        if (!reader.IsEmptyElement)
        {
            _ = reader.Read();
            while (!(reader.LocalName == AnnotationXml.LocatorElement && reader.NodeType == XmlNodeType.EndElement))
            {
                if (reader.NodeType != XmlNodeType.Element)
                {
                    throw new XmlException($"Invalid content in element '{AnnotationXml.LocatorElement}'.");
                }

                Parts.Add(ReadPart(reader));
                _ = reader.Read();
            }
        }

        _ = reader.Read();
    }

    /// <summary>Writes the parts of the locator to XML, one element per part.</summary>
    /// <param name="writer">The writer.</param>
    public void WriteXml(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        AnnotationXml.DeclareNamespaces(writer, true);
        foreach (var part in Parts)
        {
            var prefix = writer.LookupPrefix(part.PartType.Namespace);
            if (string.IsNullOrEmpty(prefix))
            {
                prefix = "tmp";
            }

            writer.WriteStartElement(prefix, part.PartType.Name, part.PartType.Namespace);
            foreach (var pair in part.NameValuePairs)
            {
                writer.WriteStartElement(AnnotationXml.ItemElement, AnnotationXml.CoreNamespace);
                writer.WriteAttributeString(AnnotationXml.NameAttribute, pair.Key);
                writer.WriteAttributeString(AnnotationXml.ValueAttribute, pair.Value);
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
        }
    }

    /// <summary>Reads one part element and its items, leaving the reader on the end of the part.</summary>
    /// <param name="reader">The reader, positioned on the part element.</param>
    /// <returns>The part.</returns>
    private static ContentLocatorPart ReadPart(XmlReader reader)
    {
        var part = new ContentLocatorPart(new(reader.LocalName, reader.NamespaceURI));
        if (reader.IsEmptyElement)
        {
            return part;
        }

        AnnotationXml.CheckForNonNamespaceAttribute(reader, part.PartType.Name);
        _ = reader.Read();
        while (!(reader.NodeType == XmlNodeType.EndElement && reader.LocalName == part.PartType.Name))
        {
            if (reader.LocalName != AnnotationXml.ItemElement || reader.NamespaceURI != AnnotationXml.CoreNamespace)
            {
                throw new XmlException($"Invalid content in element '{part.PartType.Name}'.");
            }

            ReadItem(reader, part);
        }

        return part;
    }

    /// <summary>Reads one item element into a part.</summary>
    /// <param name="reader">The reader, positioned on the item element.</param>
    /// <param name="part">The part that receives the name-value pair.</param>
    private static void ReadItem(XmlReader reader, ContentLocatorPart part)
    {
        string? name = null;
        string? value = null;
        while (reader.MoveToNextAttribute())
        {
            if (reader.LocalName == AnnotationXml.NameAttribute)
            {
                name = reader.Value;
            }
            else if (reader.LocalName == AnnotationXml.ValueAttribute)
            {
                value = reader.Value;
            }
            else if (!AnnotationXml.IsNamespaceDeclaration(reader))
            {
                throw new XmlException($"Unexpected attribute '{reader.LocalName}' on element '{AnnotationXml.ItemElement}'.");
            }
        }

        if (name is null || value is null)
        {
            throw new XmlException($"A required attribute is missing on element '{AnnotationXml.ItemElement}'.");
        }

        _ = reader.MoveToContent();
        part.NameValuePairs.Add(name, value);
        var isEmpty = reader.IsEmptyElement;
        _ = reader.Read();
        if (isEmpty)
        {
            return;
        }

        if (reader.NodeType != XmlNodeType.EndElement || reader.LocalName != AnnotationXml.ItemElement)
        {
            throw new XmlException($"Invalid content in element '{AnnotationXml.ItemElement}'.");
        }

        _ = reader.Read();
    }
}
