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

    /// <summary>Reads the group from XML, which is not supported yet.</summary>
    /// <param name="reader">The reader.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public void ReadXml(XmlReader reader) =>
        throw new NotSupportedException("Reading content locator groups from XML is not supported yet.");

    /// <summary>Writes the group to XML, which is not supported yet.</summary>
    /// <param name="writer">The writer.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public void WriteXml(XmlWriter writer) =>
        throw new NotSupportedException("Writing content locator groups to XML is not supported yet.");
}
