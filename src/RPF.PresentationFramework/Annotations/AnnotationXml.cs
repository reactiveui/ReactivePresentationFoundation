// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xml;
using System.Xml.Serialization;

namespace System.Windows.Annotations;

/// <summary>Holds the names of the annotation XML schema and the helpers shared by the annotation XML serializers.</summary>
internal static class AnnotationXml
{
    /// <summary>The namespace of the core annotation schema.</summary>
    internal const string CoreNamespace = "http://schemas.microsoft.com/windows/annotations/2003/11/core";

    /// <summary>The namespace of the base annotation schema.</summary>
    internal const string BaseNamespace = "http://schemas.microsoft.com/windows/annotations/2003/11/base";

    /// <summary>The prefix of the xmlns attribute.</summary>
    internal const string XmlnsPrefix = "xmlns";

    /// <summary>The prefix of the xml attributes.</summary>
    internal const string XmlPrefix = "xml";

    /// <summary>The prefix used for the core namespace.</summary>
    internal const string CorePrefix = "anc";

    /// <summary>The prefix used for the base namespace.</summary>
    internal const string BasePrefix = "anb";

    /// <summary>The name of the annotation element.</summary>
    internal const string AnnotationElement = "Annotation";

    /// <summary>The name of the resource element.</summary>
    internal const string ResourceElement = "Resource";

    /// <summary>The name of the content locator element.</summary>
    internal const string LocatorElement = "ContentLocator";

    /// <summary>The name of the content locator group element.</summary>
    internal const string LocatorGroupElement = "ContentLocatorGroup";

    /// <summary>The name of the authors element.</summary>
    internal const string AuthorsElement = "Authors";

    /// <summary>The name of the anchors element.</summary>
    internal const string AnchorsElement = "Anchors";

    /// <summary>The name of the cargos element.</summary>
    internal const string CargosElement = "Cargos";

    /// <summary>The name of a locator part item element.</summary>
    internal const string ItemElement = "Item";

    /// <summary>The name of a string author element.</summary>
    internal const string StringAuthorElement = "StringAuthor";

    /// <summary>The name of the id attribute.</summary>
    internal const string IdAttribute = "Id";

    /// <summary>The name of the creation time attribute.</summary>
    internal const string CreationTimeAttribute = "CreationTime";

    /// <summary>The name of the last modification time attribute.</summary>
    internal const string LastModificationTimeAttribute = "LastModificationTime";

    /// <summary>The name of the type attribute.</summary>
    internal const string TypeAttribute = "Type";

    /// <summary>The name of the name attribute.</summary>
    internal const string NameAttribute = "Name";

    /// <summary>The name of the value attribute.</summary>
    internal const string ValueAttribute = "Value";

    /// <summary>Determines whether the reader is on a namespace declaration attribute.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>True when the current node is an xmlns or xml attribute.</returns>
    internal static bool IsNamespaceDeclaration(XmlReader reader)
    {
        if (reader.NodeType != XmlNodeType.Attribute)
        {
            return false;
        }

        return reader.Prefix.Length == 0
            ? reader.LocalName == XmlnsPrefix
            : reader.Prefix == XmlnsPrefix || reader.Prefix == XmlPrefix;
    }

    /// <summary>Throws when the current element has an attribute that is not a namespace declaration.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="elementName">The element name used in the message.</param>
    internal static void CheckForNonNamespaceAttribute(XmlReader reader, string elementName)
    {
        while (reader.MoveToNextAttribute())
        {
            if (!IsNamespaceDeclaration(reader))
            {
                throw new XmlException($"Unexpected attribute '{reader.LocalName}' on element '{elementName}'.");
            }
        }

        _ = reader.MoveToContent();
    }

    /// <summary>Writes the core and base namespace declarations when the writer does not know them.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="includeBase">True to also declare the base namespace.</param>
    internal static void DeclareNamespaces(XmlWriter writer, bool includeBase)
    {
        if (string.IsNullOrEmpty(writer.LookupPrefix(CoreNamespace)))
        {
            writer.WriteAttributeString(XmlnsPrefix, CorePrefix, null, CoreNamespace);
        }

        if (!includeBase || !string.IsNullOrEmpty(writer.LookupPrefix(BaseNamespace)))
        {
            return;
        }

        writer.WriteAttributeString(XmlnsPrefix, BasePrefix, null, BaseNamespace);
    }

    /// <summary>Writes an object as a core-namespace element.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="elementName">The element name.</param>
    /// <param name="value">The object to write.</param>
    internal static void WriteElement(XmlWriter writer, string elementName, IXmlSerializable value)
    {
        writer.WriteStartElement(elementName, CoreNamespace);
        value.WriteXml(writer);
        writer.WriteEndElement();
    }

    /// <summary>Reads the next object from the reader.</summary>
    /// <typeparam name="T">The type to create and read.</typeparam>
    /// <param name="reader">The reader, positioned on the element.</param>
    /// <returns>The new object.</returns>
    internal static T ReadElement<T>(XmlReader reader)
        where T : IXmlSerializable, new()
    {
        if (reader.ReadState == ReadState.Initial)
        {
            _ = reader.Read();
        }

        var value = new T();
        value.ReadXml(reader);
        return value;
    }

    /// <summary>Reads the children of a collection element until its end tag.</summary>
    /// <param name="reader">The reader, positioned on the collection start element.</param>
    /// <param name="collectionName">The collection element name.</param>
    /// <param name="readChild">Reads one child, leaving the reader after it.</param>
    internal static void ReadCollection(XmlReader reader, string collectionName, Action<XmlReader> readChild)
    {
        CheckForNonNamespaceAttribute(reader, collectionName);
        if (!reader.IsEmptyElement)
        {
            _ = reader.Read();
            while (!(reader.LocalName == collectionName && reader.NodeType == XmlNodeType.EndElement))
            {
                readChild(reader);
            }
        }

        _ = reader.Read();
    }
}
