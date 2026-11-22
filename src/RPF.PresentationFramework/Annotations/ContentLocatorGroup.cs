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

/// <summary>Groups several content locators that together locate one anchor.</summary>
public sealed class ContentLocatorGroup : ContentLocatorBase, IXmlSerializable
{
    /// <summary>The content locators in the group.</summary>
    private readonly AnnotationObservableCollection<ContentLocator> _locators = new();

    /// <summary>Initializes a new instance of the <see cref="ContentLocatorGroup"/> class.</summary>
    public ContentLocatorGroup() => _locators.CollectionChanged += OnCollectionChanged;

    /// <summary>Gets the content locators in the group.</summary>
    public Collection<ContentLocator> Locators => _locators;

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

    /// <summary>Merges another locator or group onto the end of every locator of this group.</summary>
    /// <param name="other">The locator or group to append, or null.</param>
    /// <returns>This group.</returns>
    internal override ContentLocatorBase Merge(ContentLocatorBase? other)
    {
        if (other is null)
        {
            return this;
        }

        if (other is not ContentLocatorGroup locatorGroup)
        {
            var otherLocator = (ContentLocator)other;
            foreach (var loc in Locators)
            {
                loc.Append(otherLocator);
            }

            return this;
        }

        List<ContentLocator> tempList = [with(locatorGroup.Locators.Count * Math.Max(Locators.Count - 1, 1))];
        ContentLocator? firstRight = null;
        foreach (var left in Locators)
        {
            foreach (var right in locatorGroup.Locators)
            {
                if (firstRight is null)
                {
                    firstRight = right;
                    continue;
                }

                var clone = (ContentLocator)left.Clone();
                clone.Append(right);
                tempList.Add(clone);
            }

            if (firstRight is not null)
            {
                left.Append(firstRight);
            }

            firstRight = null;
        }

        foreach (var list in tempList)
        {
            Locators.Add(list);
        }

        return this;
    }

    /// <summary>Reports a change of the locators.</summary>
    /// <param name="sender">The locators.</param>
    /// <param name="e">The collection change.</param>
    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => FireLocatorChanged(nameof(Locators));
}
