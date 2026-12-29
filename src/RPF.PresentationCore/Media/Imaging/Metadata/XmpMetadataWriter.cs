// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Xml;

namespace System.Windows.Media.Imaging;

/// <summary>Writes an <c>xmp</c> metadata block as an XMP packet with padding.</summary>
internal static class XmpMetadataWriter
{
    /// <summary>The RDF namespace.</summary>
    private const string RdfNamespace = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";

    /// <summary>The RDF prefix.</summary>
    private const string RdfPrefix = "rdf";

    /// <summary>The XML namespace.</summary>
    private const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";

    /// <summary>The number of padding bytes appended so that the packet can later be edited in place.</summary>
    private const int DefaultPadding = 2048;

    /// <summary>The packet header, with the byte order mark the XMP specification requires.</summary>
    private const string PacketHeader = "<?xpacket begin=\"\uFEFF\" id=\"W5M0MpCehiHzreSzNTczkc9d\"?>\n";

    /// <summary>The packet trailer of a writable packet.</summary>
    private const string PacketTrailer = "<?xpacket end=\"w\"?>";

    /// <summary>The structure format name.</summary>
    private const string StructFormat = "xmpstruct";

    /// <summary>The name of the language alternative array format.</summary>
    private const string AltFormat = "xmpalt";

    /// <summary>Writes a packet with the padding that the block asks for, or the default padding.</summary>
    /// <param name="xmp">The <c>xmp</c> block.</param>
    /// <returns>The UTF-8 packet, including the packet wrapper.</returns>
    internal static byte[] Write(MetadataNode xmp) => Write(xmp, xmp.Values.ContainsKey(MetadataPadding.PaddingPropertyName) ? MetadataPadding.Of(xmp) : DefaultPadding);

    /// <summary>Writes a packet.</summary>
    /// <param name="xmp">The <c>xmp</c> block.</param>
    /// <param name="padding">The number of padding bytes between the metadata and the trailer.</param>
    /// <returns>The UTF-8 packet, including the packet wrapper.</returns>
    internal static byte[] Write(MetadataNode xmp, int padding)
    {
        var encoding = new UTF8Encoding(false);
        using var stream = new MemoryStream();
        stream.Write(encoding.GetBytes(PacketHeader));
        var settings = new XmlWriterSettings { OmitXmlDeclaration = true, Encoding = encoding, Indent = true, ConformanceLevel = ConformanceLevel.Fragment };
        using (var writer = XmlWriter.Create(stream, settings))
        {
            writer.WriteStartElement("x", "xmpmeta", "adobe:ns:meta/");
            writer.WriteStartElement(RdfPrefix, "RDF", RdfNamespace);
            writer.WriteStartElement(RdfPrefix, "Description", RdfNamespace);
            writer.WriteAttributeString(RdfPrefix, "about", RdfNamespace, string.Empty);
            WriteProperties(writer, xmp);
            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        stream.Write(encoding.GetBytes(new string(' ', Math.Max(padding, 0))));
        stream.Write(encoding.GetBytes(PacketTrailer));
        return stream.ToArray();
    }

    /// <summary>Writes the properties of a description or structure.</summary>
    /// <param name="writer">The XML writer.</param>
    /// <param name="block">The block.</param>
    private static void WriteProperties(XmlWriter writer, MetadataNode block)
    {
        foreach (var (name, value) in block.Values)
        {
            var colon = name.IndexOf(':');
            if (colon <= 0 || !XmpMetadataReader.TryGetNamespace(name[..colon], out var uri))
            {
                continue;
            }

            WriteProperty(writer, name[..colon], name[(colon + 1)..], uri, value);
        }
    }

    /// <summary>Writes one property element.</summary>
    /// <param name="writer">The XML writer.</param>
    /// <param name="prefix">The namespace prefix.</param>
    /// <param name="local">The local name.</param>
    /// <param name="uri">The namespace URI.</param>
    /// <param name="value">A string or a block.</param>
    private static void WriteProperty(XmlWriter writer, string prefix, string local, string uri, object value)
    {
        writer.WriteStartElement(prefix, local, uri);
        if (value is MetadataNode node)
        {
            WriteBlockValue(writer, node);
        }
        else if (value is string text)
        {
            writer.WriteString(text);
        }

        writer.WriteEndElement();
    }

    /// <summary>Writes the content of a property whose value is a block.</summary>
    /// <param name="writer">The XML writer.</param>
    /// <param name="node">The block.</param>
    private static void WriteBlockValue(XmlWriter writer, MetadataNode node)
    {
        if (node.Format == StructFormat)
        {
            writer.WriteAttributeString(RdfPrefix, "parseType", RdfNamespace, "Resource");
            WriteProperties(writer, node);
            return;
        }

        var kind = node.Format switch
        {
            AltFormat => "Alt",
            "xmpbag" => "Bag",
            _ => "Seq",
        };
        writer.WriteStartElement(RdfPrefix, kind, RdfNamespace);
        foreach (var (key, item) in node.Values)
        {
            writer.WriteStartElement(RdfPrefix, "li", RdfNamespace);
            if (node.Format == AltFormat)
            {
                writer.WriteAttributeString("xml", "lang", XmlNamespace, key);
            }

            WriteItem(writer, item);
            writer.WriteEndElement();
        }

        writer.WriteEndElement();
    }

    /// <summary>Writes the value of an array item.</summary>
    /// <param name="writer">The XML writer.</param>
    /// <param name="item">A string or a structure.</param>
    private static void WriteItem(XmlWriter writer, object item)
    {
        if (item is MetadataNode structure)
        {
            writer.WriteAttributeString(RdfPrefix, "parseType", RdfNamespace, "Resource");
            WriteProperties(writer, structure);
        }
        else if (item is string text)
        {
            writer.WriteString(text);
        }
    }
}
