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

    /// <summary>Reads the locator from XML, which is not supported yet.</summary>
    /// <param name="reader">The reader.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public void ReadXml(XmlReader reader) =>
        throw new NotSupportedException("Reading content locators from XML is not supported yet.");

    /// <summary>Writes the locator to XML, which is not supported yet.</summary>
    /// <param name="writer">The writer.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public void WriteXml(XmlWriter writer) =>
        throw new NotSupportedException("Writing content locators to XML is not supported yet.");
}
