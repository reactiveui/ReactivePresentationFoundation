// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Xml;

namespace System.Windows.Media.Imaging;

/// <summary>Reads an XMP packet (RDF/XML) into metadata blocks without throwing on malformed data.</summary>
internal static class XmpMetadataReader
{
    /// <summary>The RDF namespace.</summary>
    private const string RdfNamespace = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";

    /// <summary>The XML namespace.</summary>
    private const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";

    /// <summary>The namespace of namespace declarations.</summary>
    private const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

    /// <summary>The name of the language attribute and the default alternative.</summary>
    private const string DefaultLanguage = "x-default";

    /// <summary>The WIC short name of an XMP structure.</summary>
    private const string StructFormat = "xmpstruct";

    /// <summary>The maximum nesting depth of XMP properties.</summary>
    private const int MaxDepth = 12;

    /// <summary>The maximum number of properties read from one packet.</summary>
    private const int MaxProperties = 20_000;

    /// <summary>The maximum size of an XMP packet.</summary>
    private const int MaxPacketBytes = 8 * 1024 * 1024;

    /// <summary>The identifier type of array items.</summary>
    private const string ArrayIndexType = "ulong";

    /// <summary>The well-known namespaces and the prefixes WIC uses for them.</summary>
    private static readonly (string Uri, string Prefix)[] KnownNamespaces =
    [
        ("http://purl.org/dc/elements/1.1/", "dc"),
        ("http://ns.adobe.com/xap/1.0/", "xmp"),
        ("http://ns.adobe.com/xap/1.0/rights/", "xmpRights"),
        ("http://ns.adobe.com/xap/1.0/mm/", "xmpMM"),
        ("http://ns.adobe.com/xap/1.0/bj/", "xmpBJ"),
        ("http://ns.adobe.com/photoshop/1.0/", "photoshop"),
        ("http://ns.adobe.com/tiff/1.0/", "tiff"),
        ("http://ns.adobe.com/exif/1.0/", "exif"),
        ("http://ns.adobe.com/exif/1.0/aux/", "aux"),
        ("http://ns.adobe.com/camera-raw-settings/1.0/", "crs"),
        ("http://iptc.org/std/Iptc4xmpCore/1.0/xmlns/", "Iptc4xmpCore"),
        ("http://ns.microsoft.com/photo/1.0/", "MicrosoftPhoto"),
    ];

    /// <summary>Parses an XMP packet.</summary>
    /// <param name="packet">The packet bytes, without any container signature.</param>
    /// <returns>The <c>xmp</c> block, or null when the packet cannot be read.</returns>
    internal static MetadataNode? Read(ReadOnlySpan<byte> packet)
    {
        if (packet.IsEmpty || packet.Length > MaxPacketBytes)
        {
            return null;
        }

        var end = packet.IndexOf((byte)0);
        var text = end < 0 ? packet : packet[..end];
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true,
            CloseInput = true,
        };
        try
        {
            using var stream = new MemoryStream(text.ToArray(), false);
            using var reader = XmlReader.Create(stream, settings);
            var root = new MetadataNode { Format = "xmp" };
            var budget = MaxProperties;
            return ReadDocument(reader, root, ref budget) ? root : null;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    /// <summary>Finds the namespace URI of a well-known XMP prefix.</summary>
    /// <param name="prefix">The prefix.</param>
    /// <param name="uri">The namespace URI.</param>
    /// <returns>Whether the prefix is known.</returns>
    internal static bool TryGetNamespace(string prefix, out string uri)
    {
        foreach (var (known, candidate) in KnownNamespaces)
        {
            if (string.Equals(candidate, prefix, StringComparison.Ordinal))
            {
                uri = known;
                return true;
            }
        }

        uri = string.Empty;
        return false;
    }

    /// <summary>Reads the RDF descriptions of a document into the root block.</summary>
    /// <param name="reader">The XML reader.</param>
    /// <param name="root">The block receiving the properties.</param>
    /// <param name="budget">The remaining number of properties.</param>
    /// <returns>Whether any RDF description was found.</returns>
    private static bool ReadDocument(XmlReader reader, MetadataNode root, ref int budget)
    {
        var found = false;
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element || !IsRdf(reader, "Description"))
            {
                continue;
            }

            found = true;
            ReadProperties(reader, root, 0, ref budget);
        }

        return found;
    }

    /// <summary>Reads the attributes and child elements of a description or structure as properties.</summary>
    /// <param name="reader">The XML reader positioned on the element.</param>
    /// <param name="target">The block receiving the properties.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="budget">The remaining number of properties.</param>
    private static void ReadProperties(XmlReader reader, MetadataNode target, int depth, ref int budget)
    {
        var empty = reader.IsEmptyElement;
        ReadAttributes(reader, target, ref budget);
        if (empty)
        {
            return;
        }

        var level = reader.Depth;
        while (reader.Read() && reader.Depth > level)
        {
            if (reader.NodeType == XmlNodeType.Element && depth < MaxDepth && budget > 0)
            {
                ReadProperty(reader, target, depth, ref budget);
            }
        }
    }

    /// <summary>Reads simple properties written as attributes.</summary>
    /// <param name="reader">The XML reader positioned on the element.</param>
    /// <param name="target">The block receiving the properties.</param>
    /// <param name="budget">The remaining number of properties.</param>
    private static void ReadAttributes(XmlReader reader, MetadataNode target, ref int budget)
    {
        if (!reader.MoveToFirstAttribute())
        {
            return;
        }

        do
        {
            if (IsPropertyAttribute(reader) && budget > 0)
            {
                budget--;
                target.AddItem(PropertyName(reader), reader.Value);
            }
        }
        while (reader.MoveToNextAttribute());
        _ = reader.MoveToElement();
    }

    /// <summary>Reads one property element.</summary>
    /// <param name="reader">The XML reader positioned on the property element.</param>
    /// <param name="target">The block receiving the property.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="budget">The remaining number of properties.</param>
    private static void ReadProperty(XmlReader reader, MetadataNode target, int depth, ref int budget)
    {
        var name = PropertyName(reader);
        var empty = reader.IsEmptyElement;
        var level = reader.Depth;
        var resource = reader.GetAttribute("parseType", RdfNamespace) == "Resource";
        budget--;
        if (empty)
        {
            AddStructFromAttributes(reader, target, name, depth, ref budget);
            return;
        }

        var value = ReadPropertyValue(reader, resource, depth, ref budget);
        while (reader.Depth > level)
        {
            _ = reader.Read();
        }

        AddValue(target, name, value);
    }

    /// <summary>Reads the property of an empty element whose attributes describe a structure or a simple value.</summary>
    /// <param name="reader">The XML reader positioned on the element.</param>
    /// <param name="target">The block receiving the property.</param>
    /// <param name="name">The property name.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="budget">The remaining number of properties.</param>
    private static void AddStructFromAttributes(XmlReader reader, MetadataNode target, string name, int depth, ref int budget)
    {
        var block = new MetadataNode { Format = StructFormat };
        ReadProperties(reader, block, depth + 1, ref budget);
        if (block.Values.Count == 0)
        {
            return;
        }

        target.AddBlock(name, block);
    }

    /// <summary>Reads the value of a property element: text, an array, or a structure.</summary>
    /// <param name="reader">The XML reader positioned on the start tag.</param>
    /// <param name="resource">Whether the element has <c>rdf:parseType="Resource"</c>.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="budget">The remaining number of properties.</param>
    /// <returns>A string, a block, or null when the property is empty.</returns>
    private static object? ReadPropertyValue(XmlReader reader, bool resource, int depth, ref int budget)
    {
        var level = reader.Depth;
        if (resource)
        {
            var block = new MetadataNode { Format = StructFormat };
            ReadChildren(reader, block, level, depth + 1, ref budget);
            return block;
        }

        string? text = null;
        MetadataNode? structure = null;
        while (reader.Read() && reader.Depth > level)
        {
            if (reader.NodeType is XmlNodeType.Text or XmlNodeType.CDATA)
            {
                text = (text ?? string.Empty) + reader.Value;
            }
            else if (reader.NodeType == XmlNodeType.Element && structure is null)
            {
                structure = ReadContainer(reader, depth, ref budget);
            }
        }

        return (object?)structure ?? text;
    }

    /// <summary>Reads the child properties of a structure into a block.</summary>
    /// <param name="reader">The XML reader positioned on the start tag.</param>
    /// <param name="block">The block receiving the properties.</param>
    /// <param name="level">The depth of the start tag.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="budget">The remaining number of properties.</param>
    private static void ReadChildren(XmlReader reader, MetadataNode block, int level, int depth, ref int budget)
    {
        while (reader.Read() && reader.Depth > level)
        {
            if (reader.NodeType == XmlNodeType.Element && depth < MaxDepth && budget > 0)
            {
                ReadProperty(reader, block, depth, ref budget);
            }
        }
    }

    /// <summary>Reads an <c>rdf:Alt</c>, <c>rdf:Bag</c>, <c>rdf:Seq</c> or nested <c>rdf:Description</c>.</summary>
    /// <param name="reader">The XML reader positioned on the container element.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="budget">The remaining number of properties.</param>
    /// <returns>The block, or null when the element is not a container.</returns>
    private static MetadataNode? ReadContainer(XmlReader reader, int depth, ref int budget)
    {
        if (!string.Equals(reader.NamespaceURI, RdfNamespace, StringComparison.Ordinal))
        {
            return null;
        }

        var kind = reader.LocalName;
        if (kind == "Description")
        {
            var block = new MetadataNode { Format = StructFormat };
            ReadProperties(reader, block, depth + 1, ref budget);
            return block;
        }

        var format = ArrayFormat(kind);
        if (format is null)
        {
            return null;
        }

        var array = new MetadataNode { Format = format };
        ReadItems(reader, array, kind == "Alt", depth + 1, ref budget);
        return array;
    }

    /// <summary>Adds a property value as an item or a nested block.</summary>
    /// <param name="target">The block receiving the value.</param>
    /// <param name="name">The property name or item key.</param>
    /// <param name="value">A string, a block, or null.</param>
    private static void AddValue(MetadataNode target, string name, object? value)
    {
        if (value is MetadataNode block)
        {
            target.AddBlock(name, block);
        }
        else if (value is not null)
        {
            target.AddItem(name, value);
        }
    }

    /// <summary>Gets the WIC short name of an RDF array kind.</summary>
    /// <param name="kind">The RDF element local name.</param>
    /// <returns>The short name, or null when the element is not an array.</returns>
    private static string? ArrayFormat(string kind) => kind switch
    {
        "Alt" => "xmpalt",
        "Bag" => "xmpbag",
        "Seq" => "xmpseq",
        _ => null,
    };

    /// <summary>Reads the <c>rdf:li</c> items of an array.</summary>
    /// <param name="reader">The XML reader positioned on the array element.</param>
    /// <param name="array">The block receiving the items.</param>
    /// <param name="alternatives">Whether the items are language alternatives.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="budget">The remaining number of properties.</param>
    private static void ReadItems(XmlReader reader, MetadataNode array, bool alternatives, int depth, ref int budget)
    {
        var level = reader.Depth;
        if (reader.IsEmptyElement)
        {
            return;
        }

        var index = 0;
        while (reader.Read() && reader.Depth > level)
        {
            if (reader.NodeType != XmlNodeType.Element || !IsRdf(reader, "li") || budget <= 0)
            {
                continue;
            }

            budget--;
            var key = alternatives ? reader.GetAttribute("lang", XmlNamespace) ?? DefaultLanguage : MetadataNode.ItemKey(ArrayIndexType, index);
            index++;
            AddValue(array, key, reader.IsEmptyElement ? string.Empty : ReadItemValue(reader, depth, ref budget));
        }
    }

    /// <summary>Reads the value of an array item: text or a structure.</summary>
    /// <param name="reader">The XML reader positioned on the item start tag.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="budget">The remaining number of properties.</param>
    /// <returns>A string, a block, or null.</returns>
    private static object? ReadItemValue(XmlReader reader, int depth, ref int budget)
    {
        var level = reader.Depth;
        var resource = reader.GetAttribute("parseType", RdfNamespace) == "Resource";
        var value = ReadPropertyValue(reader, resource, depth, ref budget);
        while (reader.Depth > level)
        {
            _ = reader.Read();
        }

        return value;
    }

    /// <summary>Determines whether an attribute describes a property rather than syntax.</summary>
    /// <param name="reader">The XML reader positioned on the attribute.</param>
    /// <returns>Whether the attribute is a property.</returns>
    private static bool IsPropertyAttribute(XmlReader reader) =>
        reader.NamespaceURI.Length > 0 &&
        reader.NamespaceURI != RdfNamespace &&
        reader.NamespaceURI != XmlNamespace &&
        reader.NamespaceURI != XmlnsNamespace;

    /// <summary>Determines whether the current element is an RDF element with the given local name.</summary>
    /// <param name="reader">The XML reader.</param>
    /// <param name="local">The local name.</param>
    /// <returns>Whether the element matches.</returns>
    private static bool IsRdf(XmlReader reader, string local) =>
        string.Equals(reader.NamespaceURI, RdfNamespace, StringComparison.Ordinal) && string.Equals(reader.LocalName, local, StringComparison.Ordinal);

    /// <summary>Builds the WIC property name <c>prefix:local</c> of the current node.</summary>
    /// <param name="reader">The XML reader.</param>
    /// <returns>The property name.</returns>
    private static string PropertyName(XmlReader reader)
    {
        var uri = reader.NamespaceURI;
        foreach (var (known, prefix) in KnownNamespaces)
        {
            if (string.Equals(known, uri, StringComparison.Ordinal))
            {
                return string.Create(CultureInfo.InvariantCulture, $"{prefix}:{reader.LocalName}");
            }
        }

        return reader.Name;
    }
}
