// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Xaml.Compiler;

/// <summary>Reads XAML text with an <see cref="XmlReader"/> directly into <see cref="XamlElement"/> content.</summary>
internal sealed class XamlDocument
{
    /// <summary>The attribute that declares the default namespace.</summary>
    private const string NamespaceDeclaration = "xmlns";

    /// <summary>The reader being consumed.</summary>
    private readonly XmlReader _reader;

    /// <summary>The reader's source positions.</summary>
    private readonly IXmlLineInfo _lines;

    /// <summary>The optional function that replaces attribute values as they are read.</summary>
    private readonly Func<XamlElement, XamlName, string, string>? _rewriter;

    /// <summary>The children of every open element, with the innermost element's children last.</summary>
    private readonly List<XamlNode> _pending = [];

    /// <summary>The open elements, outermost first.</summary>
    private readonly List<XamlElement> _open = [];

    /// <summary>The index in <see cref="_pending"/> where each open element's children begin.</summary>
    private readonly List<int> _starts = [];

    /// <summary>The attributes of the start tag being read, reused between elements.</summary>
    private readonly List<XamlAttribute> _attributes = [];

    /// <summary>The namespace declarations of the start tag being read, reused between elements.</summary>
    private readonly List<(string Prefix, string Uri)> _declarations = [];

    /// <summary>Initializes a new instance of the <see cref="XamlDocument"/> class.</summary>
    /// <param name="reader">The reader positioned before the document.</param>
    /// <param name="rewriter">The optional function that replaces attribute values as they are read.</param>
    private XamlDocument(XmlReader reader, Func<XamlElement, XamlName, string, string>? rewriter)
    {
        _reader = reader;
        _lines = (IXmlLineInfo)reader;
        _rewriter = rewriter;
    }

    /// <summary>Reads the root element of an XML string.</summary>
    /// <param name="xml">The XML text.</param>
    /// <param name="rewriter">The optional function that replaces attribute values as they are read.</param>
    /// <returns>The root element.</returns>
    internal static XamlElement Parse(string xml, Func<XamlElement, XamlName, string, string>? rewriter = null)
    {
        using var text = new StringReader(xml);
        using var reader = XmlReader.Create(text, CreateSettings());
        return new XamlDocument(reader, rewriter).ReadRoot();
    }

    /// <summary>Reads the root element of an XML file, honoring its declared encoding.</summary>
    /// <param name="file">The file path.</param>
    /// <param name="rewriter">The optional function that replaces attribute values as they are read.</param>
    /// <returns>The root element.</returns>
    internal static XamlElement Load(string file, Func<XamlElement, XamlName, string, string>? rewriter = null)
    {
        using var reader = XmlReader.Create(file, CreateSettings());
        return new XamlDocument(reader, rewriter).ReadRoot();
    }

    /// <summary>Creates reader settings with no insignificant whitespace and internal DTD subsets only.</summary>
    /// <returns>A settings object owned by a single reader, so pages can be read on several threads.</returns>
    private static XmlReaderSettings CreateSettings() => new()
    {
        IgnoreWhitespace = true,
        IgnoreComments = true,
        IgnoreProcessingInstructions = true,
        DtdProcessing = DtdProcessing.Parse,
        XmlResolver = null,
    };

    /// <summary>Reads the whole document and returns its root element.</summary>
    /// <returns>The root element.</returns>
    private XamlElement ReadRoot()
    {
        XamlElement? root = null;
        while (_reader.Read())
        {
            var element = Consume();
            root ??= element;
        }

        return root ?? throw new InvalidDataException("Document requires a root element.");
    }

    /// <summary>Applies the reader's current node to the elements under construction.</summary>
    /// <returns>The element a start tag opened, or null for any other node.</returns>
    private XamlElement? Consume()
    {
        var type = _reader.NodeType;
        if (type == XmlNodeType.Element)
        {
            return OpenElement();
        }

        if (type == XmlNodeType.EndElement)
        {
            CloseElement();
        }
        else if (type is XmlNodeType.Text or XmlNodeType.SignificantWhitespace or XmlNodeType.CDATA && _open.Count != 0)
        {
            _pending.Add(CreateText());
        }

        return null;
    }

    /// <summary>Creates an element from the reader's current start tag and makes it the innermost open element.</summary>
    /// <returns>The new element.</returns>
    private XamlElement OpenElement()
    {
        var element = new XamlElement(new(_reader.NamespaceURI, _reader.LocalName))
        {
            LineNumber = _lines.LineNumber,
            LinePosition = _lines.LinePosition,
            Parent = _open.Count == 0 ? null : _open[^1],
            PreserveSpace = _reader.XmlSpace == XmlSpace.Preserve,
        };
        if (_reader.HasAttributes)
        {
            ReadStartTag(element);
        }

        if (_open.Count != 0)
        {
            _pending.Add(element);
        }

        _open.Add(element);
        _starts.Add(_pending.Count);
        if (_reader.IsEmptyElement)
        {
            CloseElement();
        }

        return element;
    }

    /// <summary>Finishes the innermost open element by moving its collected children into it.</summary>
    private void CloseElement()
    {
        var last = _open.Count - 1;
        var element = _open[last];
        var start = _starts[last];
        _open.RemoveAt(last);
        _starts.RemoveAt(last);
        var count = _pending.Count - start;
        if (count == 0)
        {
            return;
        }

        element.SetContent(CollectionsMarshal.AsSpan(_pending).Slice(start, count));
        _pending.RemoveRange(start, count);
    }

    /// <summary>Reads the attributes and namespace declarations of the current start tag into the element.</summary>
    /// <param name="element">The element being opened.</param>
    private void ReadStartTag(XamlElement element)
    {
        _attributes.Clear();
        _declarations.Clear();
        _ = _reader.MoveToFirstAttribute();
        do
        {
            ReadAttribute(element);
        }
        while (_reader.MoveToNextAttribute());

        _ = _reader.MoveToElement();
        element.SetStartTag(
            _attributes.Count == 0 ? [] : [.. _attributes],
            _declarations.Count == 0 ? [] : [.. _declarations]);
    }

    /// <summary>Records the reader's current attribute as a namespace declaration or an attribute.</summary>
    /// <param name="element">The element being opened.</param>
    private void ReadAttribute(XamlElement element)
    {
        var prefix = _reader.Prefix;
        if (prefix == NamespaceDeclaration)
        {
            _declarations.Add((_reader.LocalName, _reader.Value));
            return;
        }

        if (prefix.Length == 0 && _reader.LocalName == NamespaceDeclaration)
        {
            _declarations.Add((string.Empty, _reader.Value));
            return;
        }

        var name = new XamlName(_reader.NamespaceURI, _reader.LocalName);
        _attributes.Add(new()
        {
            Name = name,
            Value = _rewriter is null ? _reader.Value : _rewriter(element, name, _reader.Value),
            LineNumber = _lines.LineNumber,
            LinePosition = _lines.LinePosition,
            Parent = element,
        });
    }

    /// <summary>Creates a text item from the reader's current character data.</summary>
    /// <returns>The text item.</returns>
    private XamlText CreateText() => new()
    {
        Value = _reader.Value,
        IsCData = _reader.NodeType == XmlNodeType.CDATA,
        LineNumber = _lines.LineNumber,
        LinePosition = _lines.LinePosition,
    };
}
