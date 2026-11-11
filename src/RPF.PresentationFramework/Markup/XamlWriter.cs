// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup.Primitives;

#nullable disable annotations
namespace System.Windows.Markup;

/// <summary>Writes the XAML representation of an object graph.</summary>
/// <remarks>
/// The writer serializes the local dependency-property values and the serializable CLR properties of each object.
/// Expressions are written as their current values, whatever the <see cref="XamlWriterMode"/> is.
/// </remarks>
public static class XamlWriter
{
    /// <summary>Serializes an object to a XAML string.</summary>
    /// <param name="obj">The object to serialize.</param>
    /// <returns>The XAML text.</returns>
    public static string Save(object obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        using var writer = new StringWriter();
        Save(obj, writer);
        return writer.ToString();
    }

    /// <summary>Serializes an object to a stream as UTF-8 XAML.</summary>
    /// <param name="obj">The object to serialize.</param>
    /// <param name="stream">The destination stream.</param>
    public static void Save(object obj, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(stream);
        using var writer = System.Xml.XmlWriter.Create(stream, CreateSettings(true));
        Save(obj, writer);
    }

    /// <summary>Serializes an object to a text writer.</summary>
    /// <param name="obj">The object to serialize.</param>
    /// <param name="writer">The destination writer.</param>
    public static void Save(object obj, TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(writer);
        using var xmlWriter = System.Xml.XmlWriter.Create(writer, CreateSettings(false));
        Save(obj, xmlWriter);
    }

    /// <summary>Serializes an object to an XML writer.</summary>
    /// <param name="obj">The object to serialize.</param>
    /// <param name="xmlWriter">The destination writer.</param>
    public static void Save(object obj, System.Xml.XmlWriter xmlWriter)
    {
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(xmlWriter);
        Save(obj, new XamlDesignerSerializationManager(xmlWriter));
    }

    /// <summary>Serializes an object using a serialization manager.</summary>
    /// <param name="obj">The object to serialize.</param>
    /// <param name="manager">The manager that supplies the destination writer.</param>
    public static void Save(object obj, XamlDesignerSerializationManager manager)
    {
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(manager);
        var writer = manager.XmlWriter ?? throw new ArgumentException("The serialization manager has no XML writer.", nameof(manager));
        new XamlMarkupSerializer(writer).Write(MarkupWriter.GetMarkupObjectFor(obj, manager));
        writer.Flush();
    }

    /// <summary>Creates the settings used for text and stream output.</summary>
    /// <param name="utf8">Whether the output is a UTF-8 stream.</param>
    /// <returns>The writer settings.</returns>
    private static System.Xml.XmlWriterSettings CreateSettings(bool utf8) => new()
    {
        Indent = true,
        OmitXmlDeclaration = true,
        Encoding = utf8 ? new System.Text.UTF8Encoding(false) : System.Text.Encoding.Unicode,
        CloseOutput = false,
    };
}
