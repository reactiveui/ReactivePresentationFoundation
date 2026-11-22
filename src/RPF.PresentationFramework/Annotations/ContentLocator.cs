// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using MS.Internal.Annotations;

namespace System.Windows.Annotations;

/// <summary>Locates a range of content as an ordered list of content locator parts.</summary>
public sealed class ContentLocator : ContentLocatorBase, IXmlSerializable
{
    /// <summary>The parts that locate the content.</summary>
    private readonly AnnotationObservableCollection<ContentLocatorPart> _parts = new();

    /// <summary>Initializes a new instance of the <see cref="ContentLocator"/> class.</summary>
    public ContentLocator() => _parts.CollectionChanged += OnCollectionChanged;

    /// <summary>Gets the parts that locate the content, in order.</summary>
    public Collection<ContentLocatorPart> Parts => _parts;

    /// <summary>Creates a deep copy of the locator, including its parts.</summary>
    /// <returns>The copy, which is a <see cref="ContentLocator"/>.</returns>
    public override object Clone()
    {
        var copy = new ContentLocator();
        foreach (var part in Parts)
        {
            copy.Parts.Add(part is null ? null! : (ContentLocatorPart)part.Clone());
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
            var left = locator.Parts[index];
            if (left is null ? Parts[index] is not null : !left.Matches(Parts[index]))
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

    /// <summary>Appends this locator with each additional part, cloning the locator for all parts after the first.</summary>
    /// <param name="additionalLocatorParts">The parts, which may be null or empty.</param>
    /// <returns>This locator followed by one locator for each further part.</returns>
    internal IList<ContentLocatorBase> DotProduct(IList<ContentLocatorPart>? additionalLocatorParts)
    {
        if (additionalLocatorParts is null || additionalLocatorParts.Count == 0)
        {
            return [this];
        }

        List<ContentLocatorBase> results = [with(additionalLocatorParts.Count)];
        for (var i = 1; i < additionalLocatorParts.Count; i++)
        {
            var clone = (ContentLocator)Clone();
            clone.Parts.Add(additionalLocatorParts[i]);
            results.Add(clone);
        }

        Parts.Add(additionalLocatorParts[0]);
        results.Insert(0, this);
        return results;
    }

    /// <summary>Merges another locator or group onto the end of this locator.</summary>
    /// <param name="other">The locator or group to append, or null.</param>
    /// <returns>This locator, or a group when <paramref name="other"/> is a group.</returns>
    internal override ContentLocatorBase Merge(ContentLocatorBase? other)
    {
        if (other is null)
        {
            return this;
        }

        if (other is not ContentLocatorGroup locatorGroup)
        {
            Append((ContentLocator)other);
            return this;
        }

        ContentLocatorGroup newGroup = new();
        ContentLocator? first = null;
        foreach (var loc in locatorGroup.Locators)
        {
            if (first is null)
            {
                first = loc;
                continue;
            }

            var clone = (ContentLocator)Clone();
            clone.Append(loc);
            newGroup.Locators.Add(clone);
        }

        if (first is null)
        {
            return this;
        }

        Append(first);
        newGroup.Locators.Add(this);
        return newGroup;
    }

    /// <summary>Appends clones of the parts of another locator.</summary>
    /// <param name="other">The other locator.</param>
    internal void Append(ContentLocator other)
    {
        foreach (var part in other.Parts)
        {
            Parts.Add((ContentLocatorPart)part.Clone());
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

    /// <summary>Reports a change of the parts.</summary>
    /// <param name="sender">The parts.</param>
    /// <param name="e">The collection change.</param>
    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => FireLocatorChanged(nameof(Parts));
}
