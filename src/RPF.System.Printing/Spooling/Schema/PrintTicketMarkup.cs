// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xml;

namespace System.Printing.Spooling.Schema;

/// <summary>Reads and edits the markup of a print ticket.</summary>
internal static class PrintTicketMarkup
{
    /// <summary>Loads the markup of a print ticket from the current position of a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The document.</returns>
    /// <exception cref="XmlException">The markup is not well formed.</exception>
    internal static XmlDocument Load(Stream stream)
    {
        var document = new XmlDocument { XmlResolver = null };
        using var reader = XmlReader.Create(stream, new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CloseInput = false });
        document.Load(reader);
        return document;
    }

    /// <summary>Writes a document to a new stream, positioned at its start.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The stream.</returns>
    internal static MemoryStream Save(XmlDocument document)
    {
        var stream = new MemoryStream();
        using (var writer = XmlWriter.Create(stream, new() { Encoding = new Text.UTF8Encoding(false), CloseOutput = false }))
        {
            document.Save(writer);
        }

        stream.Position = 0;
        return stream;
    }

    /// <summary>Gets the standard keyword an element is named with.</summary>
    /// <param name="element">A feature, an option, a property or a parameter.</param>
    /// <returns>The keyword without its prefix; null when the element has no name or a name outside the standard keywords.</returns>
    internal static string? Keyword(XmlElement element)
    {
        var name = element.GetAttribute(PrintSchemaNames.NameAttribute);
        var separator = name.IndexOf(':', StringComparison.Ordinal);
        if (separator <= 0)
        {
            return null;
        }

        return string.Equals(element.GetNamespaceOfPrefix(name[..separator]), PrintSchemaNames.Keywords, StringComparison.Ordinal) ? name[(separator + 1)..] : null;
    }

    /// <summary>Finds a child element of the framework namespace by its element name and its keyword.</summary>
    /// <param name="parent">The parent element.</param>
    /// <param name="elementName">The local name of the element.</param>
    /// <param name="keyword">The keyword the element is named with; null for the first element with that element name.</param>
    /// <returns>The element; null when the parent has none.</returns>
    internal static XmlElement? FindChild(XmlElement parent, string elementName, string? keyword)
    {
        foreach (var node in parent.ChildNodes)
        {
            if (node is XmlElement child
                && string.Equals(child.LocalName, elementName, StringComparison.Ordinal)
                && string.Equals(child.NamespaceURI, PrintSchemaNames.Framework, StringComparison.Ordinal)
                && (keyword is null || string.Equals(Keyword(child), keyword, StringComparison.Ordinal)))
            {
                return child;
            }
        }

        return null;
    }

    /// <summary>Reads the value of a scored property of an option.</summary>
    /// <param name="option">The option.</param>
    /// <param name="keyword">The keyword of the scored property.</param>
    /// <returns>The text of the value; null when the option has no such property or the property has no value.</returns>
    internal static string? ScoredValue(XmlElement option, string keyword) =>
        FindChild(option, PrintSchemaNames.ScoredProperty, keyword) is { } property && FindChild(property, PrintSchemaNames.Value, null) is { } value
            ? value.InnerText.Trim()
            : null;

    /// <summary>Tells whether an option of a print ticket is an option of a device.</summary>
    /// <param name="option">The option of the print ticket.</param>
    /// <param name="deviceOption">The option of the device.</param>
    /// <returns>True when the names match, or, for an option without a name, when the option has all identifying properties with the same values.</returns>
    internal static bool Matches(XmlElement option, PrintDeviceOption deviceOption)
    {
        if (deviceOption.Name is not null)
        {
            return string.Equals(Keyword(option), deviceOption.Name, StringComparison.Ordinal);
        }

        foreach (var property in deviceOption.Properties)
        {
            if (!string.Equals(ScoredValue(option, property.Name), property.Value, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds the option of a device feature a print ticket selects.</summary>
    /// <param name="root">The root element of the print ticket.</param>
    /// <param name="feature">The device feature.</param>
    /// <returns>The option; null when the ticket does not select the feature or selects an option the device does not have.</returns>
    internal static PrintDeviceOption? SelectedOption(XmlElement root, PrintDeviceFeature feature)
    {
        if (FindChild(root, PrintSchemaNames.Feature, feature.Name) is not { } element || FindChild(element, PrintSchemaNames.Option, null) is not { } option)
        {
            return null;
        }

        foreach (var deviceOption in feature.Options)
        {
            if (Matches(option, deviceOption))
            {
                return deviceOption;
            }
        }

        return null;
    }

    /// <summary>Copies a setting of another print ticket into a document and rewrites the prefixed names in its attributes and values with the prefixes of the target root.</summary>
    /// <param name="targetRoot">The root element of the document the copy is for.</param>
    /// <param name="setting">The setting to copy.</param>
    /// <returns>The copy, not yet added to the document.</returns>
    /// <remarks>A print ticket resolves the names of its settings with the namespace declarations of its root element only.</remarks>
    internal static XmlElement Import(XmlElement targetRoot, XmlElement setting)
    {
        var imported = (XmlElement)targetRoot.OwnerDocument.ImportNode(setting, true);
        Rebind(targetRoot, setting, imported);
        return imported;
    }

    /// <summary>Gets a prefix a document binds to a namespace, declaring one on the root element when there is none.</summary>
    /// <param name="root">The root element.</param>
    /// <param name="namespaceName">The namespace.</param>
    /// <param name="preferredPrefix">The prefix to declare when the namespace has none.</param>
    /// <returns>The prefix.</returns>
    internal static string EnsurePrefix(XmlElement root, string namespaceName, string preferredPrefix)
    {
        var prefix = root.GetPrefixOfNamespace(namespaceName);
        if (!string.IsNullOrEmpty(prefix))
        {
            return prefix;
        }

        prefix = preferredPrefix;
        for (var suffix = 1; !string.IsNullOrEmpty(root.GetNamespaceOfPrefix(prefix)); suffix++)
        {
            prefix = string.Create(Globalization.CultureInfo.InvariantCulture, $"{preferredPrefix}{suffix}");
        }

        root.SetAttribute($"{PrintSchemaNames.NamespaceDeclaration}:{prefix}", namespaceName);
        return prefix;
    }

    /// <summary>Creates an element of the framework namespace named with a standard keyword.</summary>
    /// <param name="root">The root element of the document.</param>
    /// <param name="elementName">The local name of the element.</param>
    /// <param name="keyword">The keyword; null for an element without a name.</param>
    /// <returns>The element, not yet added to the document.</returns>
    internal static XmlElement Create(XmlElement root, string elementName, string? keyword)
    {
        var element = root.OwnerDocument.CreateElement(root.Prefix, elementName, PrintSchemaNames.Framework);
        if (keyword is not null)
        {
            element.SetAttribute(PrintSchemaNames.NameAttribute, $"{EnsurePrefix(root, PrintSchemaNames.Keywords, PrintSchemaNames.KeywordPrefix)}:{keyword}");
        }

        return element;
    }

    /// <summary>Creates a value element with its type.</summary>
    /// <param name="root">The root element of the document.</param>
    /// <param name="type">The type, written with the standard prefix, such as xsd:integer.</param>
    /// <param name="text">The text of the value.</param>
    /// <returns>The element, not yet added to the document.</returns>
    internal static XmlElement CreateValue(XmlElement root, string type, string text)
    {
        var value = root.OwnerDocument.CreateElement(root.Prefix, PrintSchemaNames.Value, PrintSchemaNames.Framework);
        var instance = EnsurePrefix(root, PrintSchemaNames.Instance, PrintSchemaNames.InstancePrefix);
        var schema = EnsurePrefix(root, PrintSchemaNames.XmlSchema, PrintSchemaNames.XmlSchemaPrefix);
        var typeName = type[(type.IndexOf(':', StringComparison.Ordinal) + 1)..];
        var attribute = root.OwnerDocument.CreateAttribute(instance, PrintSchemaNames.TypeAttribute, PrintSchemaNames.Instance);
        attribute.Value = $"{schema}:{typeName}";
        _ = value.Attributes.Append(attribute);
        value.InnerText = text;
        return value;
    }

    /// <summary>Creates the option element of a print ticket for an option of a device.</summary>
    /// <param name="root">The root element of the document.</param>
    /// <param name="deviceOption">The option of the device.</param>
    /// <returns>The element, not yet added to the document.</returns>
    internal static XmlElement CreateOption(XmlElement root, PrintDeviceOption deviceOption)
    {
        var option = Create(root, PrintSchemaNames.Option, deviceOption.Name);
        foreach (var property in deviceOption.Properties)
        {
            var scored = Create(root, PrintSchemaNames.ScoredProperty, property.Name);
            _ = scored.AppendChild(CreateValue(root, property.Type, property.Value));
            _ = option.AppendChild(scored);
        }

        return option;
    }

    /// <summary>Rewrites the prefixed names of a copied element and of the elements below it.</summary>
    /// <param name="targetRoot">The root element of the document the copy is in.</param>
    /// <param name="source">The element that was copied, which resolves the prefixes.</param>
    /// <param name="copy">The copy.</param>
    private static void Rebind(XmlElement targetRoot, XmlElement source, XmlElement copy)
    {
        if (source.HasAttribute(PrintSchemaNames.NameAttribute))
        {
            copy.SetAttribute(PrintSchemaNames.NameAttribute, Rebind(targetRoot, source, source.GetAttribute(PrintSchemaNames.NameAttribute)));
        }

        var type = source.GetAttribute(PrintSchemaNames.TypeAttribute, PrintSchemaNames.Instance);
        if (type.Length > 0)
        {
            copy.RemoveAttribute(PrintSchemaNames.TypeAttribute, PrintSchemaNames.Instance);
            var instance = EnsurePrefix(targetRoot, PrintSchemaNames.Instance, PrintSchemaNames.InstancePrefix);
            var attribute = copy.OwnerDocument.CreateAttribute(instance, PrintSchemaNames.TypeAttribute, PrintSchemaNames.Instance);
            attribute.Value = Rebind(targetRoot, source, type);
            _ = copy.Attributes.Append(attribute);
            if (type.EndsWith(":QName", StringComparison.Ordinal))
            {
                copy.InnerText = Rebind(targetRoot, source, source.InnerText.Trim());
            }
        }

        for (var index = 0; index < source.ChildNodes.Count; index++)
        {
            if (source.ChildNodes[index] is XmlElement child && copy.ChildNodes[index] is XmlElement childCopy)
            {
                Rebind(targetRoot, child, childCopy);
            }
        }
    }

    /// <summary>Rewrites a prefixed name with the prefix the target document binds to its namespace.</summary>
    /// <param name="targetRoot">The root element of the target document.</param>
    /// <param name="source">The element whose namespace declarations resolve the name.</param>
    /// <param name="name">The prefixed name.</param>
    /// <returns>The name with the prefix of the target document; the name as it is when it has no prefix or its prefix is not declared.</returns>
    private static string Rebind(XmlElement targetRoot, XmlElement source, string name)
    {
        var separator = name.IndexOf(':', StringComparison.Ordinal);
        if (separator <= 0)
        {
            return name;
        }

        var prefix = name[..separator];
        var namespaceName = source.GetNamespaceOfPrefix(prefix);
        return namespaceName.Length == 0 ? name : $"{EnsurePrefix(targetRoot, namespaceName, prefix)}:{name[(separator + 1)..]}";
    }
}
