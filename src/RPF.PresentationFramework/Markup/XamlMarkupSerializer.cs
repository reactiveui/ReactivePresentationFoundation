// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup.Primitives;
using System.Xml;

#nullable disable annotations
namespace System.Windows.Markup;

/// <summary>Writes a <see cref="MarkupObject"/> tree as XAML.</summary>
internal sealed class XamlMarkupSerializer
{
    /// <summary>The XAML language namespace.</summary>
    private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The local name of the key directive.</summary>
    private const string KeyAttribute = "Key";

    /// <summary>The deepest object nesting that is written.</summary>
    private const int MaxDepth = 256;

    /// <summary>The destination writer.</summary>
    private readonly XmlWriter _writer;

    /// <summary>The current object nesting.</summary>
    private int _depth;

    /// <summary>Initializes a new instance of the <see cref="XamlMarkupSerializer"/> class.</summary>
    /// <param name="writer">The destination writer.</param>
    internal XamlMarkupSerializer(XmlWriter writer) => _writer = writer;

    /// <summary>Writes a root object.</summary>
    /// <param name="root">The object to write.</param>
    internal void Write(MarkupObject root) => WriteElement(root, true);

    /// <summary>Gets the XML namespace of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The namespace URI.</returns>
    private static string GetNamespace(Type type)
    {
        var assembly = type.Assembly.GetName().Name ?? string.Empty;
        var isFramework = type.Namespace is { } ns && ns.StartsWith("System.Windows", StringComparison.Ordinal)
            && (assembly.StartsWith("Presentation", StringComparison.Ordinal) || assembly.StartsWith("WindowsBase", StringComparison.Ordinal) || assembly.StartsWith("RPF.", StringComparison.Ordinal));
        return isFramework ? "http://schemas.microsoft.com/winfx/2006/xaml/presentation" : $"clr-namespace:{type.Namespace};assembly={assembly}";
    }

    /// <summary>Gets the element name of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The local name.</returns>
    private static string GetLocalName(Type type)
    {
        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        return tick < 0 ? name : name[..tick];
    }

    /// <summary>Escapes text that would otherwise be read as a markup extension.</summary>
    /// <param name="text">The attribute text.</param>
    /// <returns>The text to write.</returns>
    private static string EscapeAttribute(string text) =>
        text.StartsWith('{') && !text.StartsWith("{x:", StringComparison.Ordinal) ? $"{{}}{text}" : text;

    /// <summary>Gets the text form of a dictionary key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The key text.</returns>
    private static string GetKeyText(object key) => key is Type type ? $"{{x:Type {type.Name}}}" : Convert.ToString(key, Globalization.CultureInfo.InvariantCulture);

    /// <summary>Writes one object and its properties.</summary>
    /// <param name="markupObject">The object to write.</param>
    /// <param name="isRoot">Whether the object is the document root.</param>
    private void WriteElement(MarkupObject markupObject, bool isRoot)
    {
        _depth++;
        if (_depth > MaxDepth)
        {
            throw new InvalidOperationException("The object graph is nested too deeply to serialize.");
        }

        var type = markupObject.ObjectType;
        var properties = new List<MarkupProperty>(markupObject.Properties);
        _writer.WriteStartElement(string.Empty, GetLocalName(type), GetNamespace(type));
        if (isRoot)
        {
            _writer.WriteAttributeString("xmlns", "x", null, XamlNamespace);
        }

        if (markupObject is ElementMarkupObject { Key: { } key })
        {
            _writer.WriteAttributeString("x", KeyAttribute, XamlNamespace, GetKeyText(key));
        }

        WriteAttributes(properties);
        WritePropertyElements(properties, type);
        WriteContent(properties);
        _writer.WriteEndElement();
        _depth--;
    }

    /// <summary>Writes the properties that have a text form as attributes.</summary>
    /// <param name="properties">The properties of the object.</param>
    private void WriteAttributes(List<MarkupProperty> properties)
    {
        foreach (var property in properties)
        {
            if (!property.IsValueAsString)
            {
                continue;
            }

            var text = EscapeAttribute(property.StringValue);
            if (!property.IsAttached)
            {
                _writer.WriteAttributeString(property.Name, text);
                continue;
            }

            var owner = property.DependencyProperty.OwnerType;
            var ns = GetNamespace(owner);
            var isClr = ns.StartsWith("clr-namespace:", StringComparison.Ordinal);
            _writer.WriteAttributeString(isClr ? "ns" : null, $"{GetLocalName(owner)}.{property.Name}", isClr ? ns : null, text);
        }
    }

    /// <summary>Writes the composite non-content properties as property elements.</summary>
    /// <param name="properties">The properties of the object.</param>
    /// <param name="type">The type of the object.</param>
    private void WritePropertyElements(List<MarkupProperty> properties, Type type)
    {
        foreach (var property in properties)
        {
            if (property.IsValueAsString || property.IsContent)
            {
                continue;
            }

            var items = new List<MarkupObject>(property.Items);
            if (items.Count == 0)
            {
                continue;
            }

            var owner = property.IsAttached ? property.DependencyProperty.OwnerType : type;
            _writer.WriteStartElement(string.Empty, $"{GetLocalName(owner)}.{property.Name}", GetNamespace(owner));
            foreach (var item in items)
            {
                WriteElement(item, false);
            }

            _writer.WriteEndElement();
        }
    }

    /// <summary>Writes the composite content properties as child elements.</summary>
    /// <param name="properties">The properties of the object.</param>
    private void WriteContent(List<MarkupProperty> properties)
    {
        foreach (var property in properties)
        {
            if (property.IsValueAsString || !property.IsContent)
            {
                continue;
            }

            foreach (var item in property.Items)
            {
                WriteElement(item, false);
            }
        }
    }
}
