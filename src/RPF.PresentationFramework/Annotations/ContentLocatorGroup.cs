// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

namespace System.Windows.Annotations;

/// <summary>Groups several content locators that together locate one anchor.</summary>
public sealed class ContentLocatorGroup : ContentLocatorBase, IXmlSerializable
{
    /// <summary>Gets the content locators in the group.</summary>
    public Collection<ContentLocator> Locators { get; } = new();

    /// <summary>Creates a deep copy of the group, including its locators.</summary>
    /// <returns>The copy, which is a <see cref="ContentLocatorGroup"/>.</returns>
    public override object Clone()
    {
        var copy = new ContentLocatorGroup();
        foreach (var locator in Locators)
        {
            copy.Locators.Add((ContentLocator)locator.Clone());
        }

        return copy;
    }

    /// <summary>Gets the XML schema of the group, which is not defined.</summary>
    /// <returns>Null.</returns>
    public XmlSchema? GetSchema() => null;

    /// <summary>Reads the locators of the group from XML.</summary>
    /// <param name="reader">The reader, positioned on the group element.</param>
    public void ReadXml(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        AnnotationXml.CheckForNonNamespaceAttribute(reader, AnnotationXml.LocatorGroupElement);
        if (!reader.IsEmptyElement)
        {
            _ = reader.Read();
            while (!(reader.LocalName == AnnotationXml.LocatorGroupElement && reader.NodeType == XmlNodeType.EndElement))
            {
                if (reader.LocalName != AnnotationXml.LocatorElement)
                {
                    throw new XmlException($"Invalid content in element '{AnnotationXml.LocatorGroupElement}'.");
                }

                Locators.Add(AnnotationXml.ReadElement<ContentLocator>(reader));
            }
        }

        _ = reader.Read();
    }

    /// <summary>Writes the locators of the group to XML.</summary>
    /// <param name="writer">The writer.</param>
    public void WriteXml(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        AnnotationXml.DeclareNamespaces(writer, false);
        foreach (var locator in Locators)
        {
            AnnotationXml.WriteElement(writer, AnnotationXml.LocatorElement, locator);
        }
    }
}
