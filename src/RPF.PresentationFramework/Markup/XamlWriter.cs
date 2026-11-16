// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/XamlWriter.cs.
using System.Globalization;
using System.Text;
using System.Windows.Markup.Primitives;
using System.Xml;

#nullable disable
namespace System.Windows.Markup;

/// <summary>Serializes the run-time state of an object graph to XAML.</summary>
public static class XamlWriter
{
    /// <summary>Serializes an object to a XAML string.</summary>
    /// <param name="obj">The object to serialize.</param>
    /// <returns>The XAML text.</returns>
    public static string Save(object obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        var sb = new StringBuilder();
        using var writer = new StringWriter(sb, CultureInfo.InvariantCulture);
        Save(obj, writer);
        return sb.ToString();
    }

    /// <summary>Serializes an object to a text writer.</summary>
    /// <param name="obj">The object to serialize.</param>
    /// <param name="writer">The destination writer.</param>
    public static void Save(object obj, TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(writer);
        MarkupWriter.SaveAsXml(new XmlTextWriter(writer), obj);
    }

    /// <summary>Serializes an object to a stream as UTF-8 XAML.</summary>
    /// <param name="obj">The object to serialize.</param>
    /// <param name="stream">The destination stream.</param>
    public static void Save(object obj, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(stream);
        MarkupWriter.SaveAsXml(new XmlTextWriter(stream, null), obj);
    }

    /// <summary>Serializes an object to an XML writer.</summary>
    /// <param name="obj">The object to serialize.</param>
    /// <param name="xmlWriter">The destination writer.</param>
    public static void Save(object obj, XmlWriter xmlWriter)
    {
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(xmlWriter);
        try
        {
            MarkupWriter.SaveAsXml(xmlWriter, obj);
        }
        finally
        {
            xmlWriter.Flush();
        }
    }

    /// <summary>Serializes an object using a serialization manager.</summary>
    /// <param name="obj">The object to serialize.</param>
    /// <param name="manager">The manager that supplies the destination writer and the writing mode.</param>
    public static void Save(object obj, XamlDesignerSerializationManager manager)
    {
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(manager);
        MarkupWriter.SaveAsXml(manager.XmlWriter, obj, manager);
    }
}
