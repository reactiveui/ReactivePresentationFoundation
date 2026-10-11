// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Xml;

namespace System.Printing.Spooling.Schema;

/// <summary>Writes what a device can do as the markup of print capabilities, in the layout WPF writes.</summary>
internal static class PrintCapabilitiesMarkup
{
    /// <summary>Writes the print capabilities of a device.</summary>
    /// <param name="device">The device.</param>
    /// <param name="printTicket">The markup of the print ticket whose media size and orientation the imageable area is reported for; null for the defaults.</param>
    /// <returns>The markup, positioned at its start.</returns>
    /// <exception cref="XmlException">The print ticket is not well formed.</exception>
    internal static MemoryStream Write(PrintDeviceDescription device, Stream? printTicket)
    {
        var ticket = printTicket is null ? null : PrintTicketMarkup.Load(printTicket).DocumentElement;
        var stream = new MemoryStream();
        using (var writer = XmlWriter.Create(stream, new() { Encoding = new Text.UTF8Encoding(false), CloseOutput = false }))
        {
            writer.WriteStartDocument();
            writer.WriteStartElement(PrintSchemaNames.FrameworkPrefix, nameof(PrintCapabilities), PrintSchemaNames.Framework);
            writer.WriteAttributeString(PrintSchemaNames.NamespaceDeclaration, PrintSchemaNames.InstancePrefix, null, PrintSchemaNames.Instance);
            writer.WriteAttributeString(PrintSchemaNames.NamespaceDeclaration, PrintSchemaNames.XmlSchemaPrefix, null, PrintSchemaNames.XmlSchema);
            writer.WriteAttributeString("version", "1");
            writer.WriteAttributeString(PrintSchemaNames.NamespaceDeclaration, PrintSchemaNames.KeywordPrefix, null, PrintSchemaNames.Keywords);
            foreach (var feature in device.Features)
            {
                WriteFeature(writer, feature);
            }

            WriteCopies(writer, device.MaxCopies);
            WriteImageableSize(writer, device, ticket);
            writer.WriteEndElement();
            writer.WriteEndDocument();
        }

        stream.Position = 0;
        return stream;
    }

    /// <summary>Writes a feature with its options.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="feature">The feature.</param>
    private static void WriteFeature(XmlWriter writer, PrintDeviceFeature feature)
    {
        StartNamed(writer, PrintSchemaNames.Feature, PrintSchemaNames.KeywordPrefix, feature.Name);
        WriteProperty(writer, PrintSchemaNames.FrameworkPrefix, "SelectionType", PrintSchemaNames.QNameType, "psk:PickOne");
        foreach (var option in feature.Options)
        {
            writer.WriteStartElement(PrintSchemaNames.FrameworkPrefix, PrintSchemaNames.Option, PrintSchemaNames.Framework);
            if (option.Name is not null)
            {
                writer.WriteAttributeString(PrintSchemaNames.NameAttribute, $"{PrintSchemaNames.KeywordPrefix}:{option.Name}");
            }

            writer.WriteAttributeString("constrained", "psk:None");
            foreach (var property in option.Properties)
            {
                StartNamed(writer, PrintSchemaNames.ScoredProperty, PrintSchemaNames.KeywordPrefix, property.Name);
                WriteValue(writer, property.Type, property.Value);
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
        }

        writer.WriteEndElement();
    }

    /// <summary>Writes the definition of the copy count parameter.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="maxCopies">The largest number of copies.</param>
    private static void WriteCopies(XmlWriter writer, int maxCopies)
    {
        StartNamed(writer, PrintSchemaNames.ParameterDef, PrintSchemaNames.KeywordPrefix, PrintSchemaNames.JobCopiesAllDocuments);
        WriteProperty(writer, PrintSchemaNames.FrameworkPrefix, "DataType", PrintSchemaNames.QNameType, PrintSchemaNames.IntegerType);
        WriteProperty(writer, PrintSchemaNames.FrameworkPrefix, "UnitType", "xsd:string", "copies");
        WriteProperty(writer, PrintSchemaNames.FrameworkPrefix, "Multiple", PrintSchemaNames.IntegerType, "1");
        WriteProperty(writer, PrintSchemaNames.FrameworkPrefix, "MaxValue", PrintSchemaNames.IntegerType, maxCopies.ToString(CultureInfo.InvariantCulture));
        WriteProperty(writer, PrintSchemaNames.FrameworkPrefix, "MinValue", PrintSchemaNames.IntegerType, "1");
        WriteProperty(writer, PrintSchemaNames.FrameworkPrefix, "DefaultValue", PrintSchemaNames.IntegerType, "1");
        WriteProperty(writer, PrintSchemaNames.FrameworkPrefix, "Mandatory", PrintSchemaNames.QNameType, "psk:Unconditional");
        writer.WriteEndElement();
    }

    /// <summary>Writes the size of the media and the area the device can print on, for the media size and orientation of a print ticket.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="device">The device.</param>
    /// <param name="ticket">The root element of the print ticket; null for the defaults.</param>
    private static void WriteImageableSize(XmlWriter writer, PrintDeviceDescription device, XmlElement? ticket)
    {
        if (device.Find(PrintSchemaNames.PageMediaSize) is not { } mediaSizes)
        {
            return;
        }

        var media = (ticket is null ? null : PrintTicketMarkup.SelectedOption(ticket, mediaSizes)) ?? mediaSizes.Options[0];
        var width = ReadSize(media, PrintSchemaNames.MediaSizeWidth);
        var height = ReadSize(media, PrintSchemaNames.MediaSizeHeight);
        var margins = device.Margins;
        if (IsLandscape(device, ticket))
        {
            (width, height) = (height, width);
            margins = (margins.Top, margins.Right, margins.Bottom, margins.Left);
        }

        StartNamed(writer, PrintSchemaNames.Property, PrintSchemaNames.KeywordPrefix, "PageImageableSize");
        WriteNumber(writer, "ImageableSizeWidth", width);
        WriteNumber(writer, "ImageableSizeHeight", height);
        StartNamed(writer, PrintSchemaNames.Property, PrintSchemaNames.KeywordPrefix, "ImageableArea");
        WriteNumber(writer, "OriginWidth", margins.Left);
        WriteNumber(writer, "OriginHeight", margins.Top);
        WriteNumber(writer, "ExtentWidth", width - margins.Left - margins.Right);
        WriteNumber(writer, "ExtentHeight", height - margins.Top - margins.Bottom);
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    /// <summary>Tells whether a print ticket selects a landscape orientation the device has.</summary>
    /// <param name="device">The device.</param>
    /// <param name="ticket">The root element of the print ticket; null for the defaults.</param>
    /// <returns>True for landscape and reverse landscape.</returns>
    private static bool IsLandscape(PrintDeviceDescription device, XmlElement? ticket)
    {
        if (device.Find(PrintSchemaNames.PageOrientation) is not { } orientations)
        {
            return false;
        }

        var selected = (ticket is null ? null : PrintTicketMarkup.SelectedOption(ticket, orientations)) ?? orientations.Options[0];
        return selected.Name is nameof(PageOrientation.Landscape) or nameof(PageOrientation.ReverseLandscape);
    }

    /// <summary>Reads a size of a media size option.</summary>
    /// <param name="media">The option.</param>
    /// <param name="name">The name of the scored property with the size.</param>
    /// <returns>The size in microns; zero when the option does not state it.</returns>
    private static int ReadSize(PrintDeviceOption media, string name)
    {
        foreach (var property in media.Properties)
        {
            if (string.Equals(property.Name, name, StringComparison.Ordinal) && int.TryParse(property.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var size))
            {
                return size;
            }
        }

        return 0;
    }

    /// <summary>Starts an element of the framework namespace with a name attribute.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="elementName">The local name of the element.</param>
    /// <param name="prefix">The prefix of the name.</param>
    /// <param name="name">The local part of the name.</param>
    private static void StartNamed(XmlWriter writer, string elementName, string prefix, string name)
    {
        writer.WriteStartElement(PrintSchemaNames.FrameworkPrefix, elementName, PrintSchemaNames.Framework);
        writer.WriteAttributeString(PrintSchemaNames.NameAttribute, $"{prefix}:{name}");
    }

    /// <summary>Writes a property with one value.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="prefix">The prefix of the name of the property.</param>
    /// <param name="name">The local part of the name of the property.</param>
    /// <param name="type">The type of the value.</param>
    /// <param name="text">The text of the value.</param>
    private static void WriteProperty(XmlWriter writer, string prefix, string name, string type, string text)
    {
        StartNamed(writer, PrintSchemaNames.Property, prefix, name);
        WriteValue(writer, type, text);
        writer.WriteEndElement();
    }

    /// <summary>Writes a standard property with a whole number value.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="name">The keyword of the property.</param>
    /// <param name="number">The number.</param>
    private static void WriteNumber(XmlWriter writer, string name, int number) =>
        WriteProperty(writer, PrintSchemaNames.KeywordPrefix, name, PrintSchemaNames.IntegerType, number.ToString(CultureInfo.InvariantCulture));

    /// <summary>Writes a value with its type.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="type">The type of the value.</param>
    /// <param name="text">The text of the value.</param>
    private static void WriteValue(XmlWriter writer, string type, string text)
    {
        writer.WriteStartElement(PrintSchemaNames.FrameworkPrefix, PrintSchemaNames.Value, PrintSchemaNames.Framework);
        writer.WriteAttributeString(PrintSchemaNames.InstancePrefix, PrintSchemaNames.TypeAttribute, PrintSchemaNames.Instance, type);
        writer.WriteString(text);
        writer.WriteEndElement();
    }
}
