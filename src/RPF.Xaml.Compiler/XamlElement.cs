// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>A parsed XAML element holding its attributes and ordered content.</summary>
/// <param name="name">The qualified element name.</param>
internal sealed class XamlElement(XamlName name) : XamlNode
{
    /// <summary>The namespace bound to the reserved xml prefix.</summary>
    private const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";

    /// <summary>The attributes in source order, excluding namespace declarations.</summary>
    private XamlAttribute[] _attributes = [];

    /// <summary>The namespace declarations written on this element.</summary>
    private (string Prefix, string Uri)[] _declarations = [];

    /// <summary>The child elements in source order.</summary>
    private XamlElement[] _elements = [];

    /// <summary>The child elements and text in source order, or null when every child is an element.</summary>
    private XamlNode[]? _mixed;

    /// <summary>Gets the qualified element name.</summary>
    internal XamlName Name { get; } = name;

    /// <summary>Gets whether XML whitespace preservation is active for this element.</summary>
    internal bool PreserveSpace { get; init; }

    /// <summary>Gets whether any child element exists.</summary>
    internal bool HasElements => _elements.Length != 0;

    /// <summary>Gets the concatenated text of this element and all descendants.</summary>
    internal string Value
    {
        get
        {
            if (_mixed is [XamlText single])
            {
                return single.Value;
            }

            if (_mixed is null && _elements.Length == 0)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            AppendValue(builder);
            return builder.ToString();
        }
    }

    /// <summary>Gets the attributes in source order.</summary>
    /// <returns>The attributes, excluding namespace declarations.</returns>
    internal ReadOnlySpan<XamlAttribute> Attributes() => _attributes;

    /// <summary>Gets the child elements in source order.</summary>
    /// <returns>The child elements.</returns>
    internal ReadOnlySpan<XamlElement> Elements() => _elements;

    /// <summary>Gets the child elements and text in source order.</summary>
    /// <returns>The child content.</returns>
    internal ReadOnlySpan<XamlNode> Nodes() => _mixed ?? ReadOnlySpan<XamlNode>.CastUp(_elements);

    /// <summary>Finds an attribute by its qualified name.</summary>
    /// <param name="attributeName">The attribute name.</param>
    /// <returns>The attribute, or null when absent.</returns>
    internal XamlAttribute? Attribute(XamlName attributeName)
    {
        foreach (var attribute in _attributes)
        {
            if (attribute.Name == attributeName)
            {
                return attribute;
            }
        }

        return null;
    }

    /// <summary>Resolves a namespace prefix visible at this element.</summary>
    /// <param name="prefix">The prefix to resolve.</param>
    /// <returns>The bound namespace, or null when the prefix is not declared.</returns>
    internal XamlNamespace? GetNamespaceOfPrefix(string prefix)
    {
        if (prefix == "xml")
        {
            return new XamlNamespace(XmlNamespace);
        }

        for (var element = this; element is not null; element = element.Parent)
        {
            foreach (var (declared, uri) in element._declarations)
            {
                if (declared == prefix)
                {
                    return new XamlNamespace(uri);
                }
            }
        }

        return null;
    }

    /// <summary>Resolves the default namespace visible at this element.</summary>
    /// <returns>The default namespace, or no namespace when none is declared.</returns>
    internal XamlNamespace GetDefaultNamespace() => GetNamespaceOfPrefix(string.Empty) ?? XamlNamespace.None;

    /// <summary>Enumerates this element and every descendant element in document order.</summary>
    /// <returns>The elements in document order.</returns>
    internal IEnumerable<XamlElement> DescendantsAndSelf()
    {
        yield return this;
        foreach (var child in _elements)
        {
            foreach (var descendant in child.DescendantsAndSelf())
            {
                yield return descendant;
            }
        }
    }

    /// <summary>Copies this element and its content as a detached tree that sees only its own namespace declarations.</summary>
    /// <param name="skippedAttribute">An attribute omitted from the copy, if any.</param>
    /// <returns>The detached copy.</returns>
    internal XamlElement Clone(XamlName? skippedAttribute = null)
    {
        var copy = new XamlElement(Name) { LineNumber = LineNumber, LinePosition = LinePosition, PreserveSpace = PreserveSpace };
        var attributes = new List<XamlAttribute>(_attributes.Length);
        foreach (var attribute in _attributes)
        {
            if (attribute.Name != skippedAttribute)
            {
                attributes.Add(new() { Name = attribute.Name, Value = attribute.Value, LineNumber = attribute.LineNumber, LinePosition = attribute.LinePosition, Parent = copy });
            }
        }

        copy.SetStartTag([.. attributes], _declarations);
        var source = Nodes();
        var nodes = new XamlNode[source.Length];
        for (var index = 0; index < nodes.Length; index++)
        {
            nodes[index] = source[index] is XamlElement child ? child.Clone() : CloneText((XamlText)source[index]);
        }

        copy.SetContent(nodes);
        return copy;
    }

    /// <summary>Records the attributes and namespace declarations read from the start tag.</summary>
    /// <param name="attributes">The attributes in source order.</param>
    /// <param name="declarations">The namespace declarations in source order.</param>
    internal void SetStartTag(XamlAttribute[] attributes, (string Prefix, string Uri)[] declarations)
    {
        _attributes = attributes;
        _declarations = declarations;
    }

    /// <summary>Copies the element's children into exact-size storage and links them to this parent.</summary>
    /// <param name="source">The child elements and text in source order.</param>
    internal void SetContent(ReadOnlySpan<XamlNode> source)
    {
        var elementCount = 0;
        foreach (var node in source)
        {
            node.Parent = this;
            if (node is XamlElement)
            {
                elementCount++;
            }
        }

        if (elementCount != source.Length)
        {
            _mixed = source.ToArray();
        }

        _elements = elementCount == 0 ? [] : SelectElements(source, elementCount);
    }

    /// <summary>Copies a text item without its parent link.</summary>
    /// <param name="text">The text to copy.</param>
    /// <returns>The detached copy.</returns>
    private static XamlText CloneText(XamlText text) =>
        new() { Value = text.Value, IsCData = text.IsCData, LineNumber = text.LineNumber, LinePosition = text.LinePosition };

    /// <summary>Selects the element nodes from child content.</summary>
    /// <param name="nodes">The child nodes.</param>
    /// <param name="count">The number of element nodes.</param>
    /// <returns>The elements in source order.</returns>
    private static XamlElement[] SelectElements(ReadOnlySpan<XamlNode> nodes, int count)
    {
        var elements = new XamlElement[count];
        var next = 0;
        foreach (var node in nodes)
        {
            if (node is not XamlElement element)
            {
                continue;
            }

            elements[next] = element;
            next++;
        }

        return elements;
    }

    /// <summary>Appends the text of this subtree in document order.</summary>
    /// <param name="builder">The destination.</param>
    private void AppendValue(StringBuilder builder)
    {
        foreach (var node in Nodes())
        {
            if (node is XamlText text)
            {
                _ = builder.Append(text.Value);
            }
            else if (node is XamlElement element)
            {
                element.AppendValue(builder);
            }
        }
    }
}
