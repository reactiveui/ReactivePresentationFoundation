// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Text;
using System.Xml;

namespace System.IO.Packaging;

/// <summary>Writes Canonical XML 1.0 (inclusive, with or without comments) for documents and element subtrees.</summary>
/// <remarks>
/// The writer walks the DOM without recursion, so nesting depth cannot exhaust the stack, and uses no reflection or
/// algorithm registry. An element canonicalized on its own carries the namespace declarations and xml:* attributes
/// it inherits, as the XMLDSIG same-document reference rules require.
/// </remarks>
internal static class SignatureCanonicalizer
{
    /// <summary>The namespace of namespace declaration attributes.</summary>
    internal const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

    /// <summary>The namespace of the reserved xml prefix.</summary>
    internal const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";

    /// <summary>The limit on characters produced by entity expansion in canonicalized documents.</summary>
    private const long MaxCharactersFromEntities = 10_000_000;

    /// <summary>Canonicalizes the XML document in a stream.</summary>
    /// <param name="input">The XML stream, read from its current position.</param>
    /// <param name="withComments">Whether comments are kept.</param>
    /// <returns>The canonical UTF-8 bytes.</returns>
    internal static byte[] Canonicalize(Stream input, bool withComments)
    {
        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Parse,
            XmlResolver = null,
            MaxCharactersFromEntities = MaxCharactersFromEntities,
            CloseInput = false,
        };
        using var reader = XmlReader.Create(input, settings);
        document.Load(reader);
        return Canonicalize(document, withComments);
    }

    /// <summary>Canonicalizes XML held in memory.</summary>
    /// <param name="xml">The XML bytes.</param>
    /// <param name="withComments">Whether comments are kept.</param>
    /// <returns>The canonical UTF-8 bytes.</returns>
    internal static byte[] Canonicalize(byte[] xml, bool withComments)
    {
        using var stream = new MemoryStream(xml, false);
        return Canonicalize(stream, withComments);
    }

    /// <summary>Canonicalizes a document, or an element together with the context it inherits.</summary>
    /// <param name="node">The document or element.</param>
    /// <param name="withComments">Whether comments are kept.</param>
    /// <returns>The canonical UTF-8 bytes.</returns>
    internal static byte[] Canonicalize(XmlNode node, bool withComments)
    {
        var run = new Run(withComments);
        if (node is XmlDocument document)
        {
            run.WriteDocument(document);
        }
        else
        {
            run.WriteTree(node);
        }

        return run.ToArray();
    }

    /// <summary>A namespace declaration to consider for output.</summary>
    /// <param name="Prefix">The bound prefix, empty for the default namespace.</param>
    /// <param name="Uri">The bound namespace name.</param>
    private readonly record struct Declaration(string Prefix, string Uri);

    /// <summary>One canonicalization pass with its output buffer and scratch lists.</summary>
    private sealed class Run
    {
        /// <summary>The prefix reserved for namespace declarations.</summary>
        private const string XmlnsPrefix = "xmlns";

        /// <summary>The prefix reserved for the XML namespace.</summary>
        private const string XmlPrefix = "xml";

        /// <summary>Whether comments are written.</summary>
        private readonly bool _comments;

        /// <summary>The canonical output.</summary>
        private readonly ArrayBufferWriter<byte> _output = new();

        /// <summary>The attributes of the element being started.</summary>
        private readonly List<XmlAttribute> _attributes = [];

        /// <summary>The namespace declarations of the element being started.</summary>
        private readonly List<Declaration> _declarations = [];

        /// <summary>The declarations written so far, one entry per open element.</summary>
        private readonly List<Rendered?> _scopes = [];

        /// <summary>Initializes a new instance of the <see cref="Run"/> class.</summary>
        /// <param name="comments">Whether comments are written.</param>
        internal Run(bool comments) => _comments = comments;

        /// <summary>Writes a document, separating top-level comments and instructions from the root with line feeds.</summary>
        /// <param name="document">The document.</param>
        internal void WriteDocument(XmlDocument document)
        {
            var afterRoot = false;
            for (var child = document.FirstChild; child is not null; child = child.NextSibling)
            {
                if (child.NodeType == XmlNodeType.Element)
                {
                    WriteTree(child);
                    afterRoot = true;
                }
                else if (child.NodeType == XmlNodeType.ProcessingInstruction || (_comments && child.NodeType == XmlNodeType.Comment))
                {
                    WriteTopLevel(child, afterRoot);
                }
            }
        }

        /// <summary>Writes a node and its descendants.</summary>
        /// <param name="apex">The first node of the subtree, which has no output parent.</param>
        internal void WriteTree(XmlNode apex)
        {
            var node = apex;
            while (true)
            {
                var first = Enter(node, ReferenceEquals(node, apex));
                if (first is not null)
                {
                    node = first;
                    continue;
                }

                while (true)
                {
                    Leave(node);
                    if (ReferenceEquals(node, apex))
                    {
                        return;
                    }

                    if (node.NextSibling is { } sibling)
                    {
                        node = sibling;
                        break;
                    }

                    node = node.ParentNode!;
                }
            }
        }

        /// <summary>Gets the canonical bytes.</summary>
        /// <returns>A copy of the output.</returns>
        internal byte[] ToArray() => _output.WrittenSpan.ToArray();

        /// <summary>Compares attributes by namespace URI and then local name.</summary>
        /// <param name="left">The first attribute.</param>
        /// <param name="right">The second attribute.</param>
        /// <returns>The ordinal comparison result.</returns>
        private static int CompareAttributes(XmlAttribute left, XmlAttribute right)
        {
            var result = string.CompareOrdinal(left.NamespaceURI, right.NamespaceURI);
            return result != 0 ? result : string.CompareOrdinal(left.LocalName, right.LocalName);
        }

        /// <summary>Compares namespace declarations by prefix.</summary>
        /// <param name="left">The first declaration.</param>
        /// <param name="right">The second declaration.</param>
        /// <returns>The ordinal comparison result.</returns>
        private static int CompareDeclarations(Declaration left, Declaration right) => string.CompareOrdinal(left.Prefix, right.Prefix);

        /// <summary>Gets the prefix a namespace declaration attribute binds.</summary>
        /// <param name="attribute">The declaration attribute.</param>
        /// <returns>The bound prefix, empty for the default namespace.</returns>
        private static string GetDeclaredPrefix(XmlAttribute attribute) => attribute.Prefix.Length == 0 ? string.Empty : attribute.LocalName;

        /// <summary>Decides whether a declaration changes the namespace context established by the output parent.</summary>
        /// <param name="parent">The declarations already written by the enclosing elements.</param>
        /// <param name="declaration">The candidate declaration.</param>
        /// <returns>Whether the declaration is written.</returns>
        private static bool NeedsOutput(Rendered? parent, Declaration declaration)
        {
            if (declaration.Prefix == XmlPrefix || declaration.Prefix == XmlnsPrefix)
            {
                return false;
            }

            var inherited = string.Empty;
            for (var scope = parent; scope is not null; scope = scope.Parent)
            {
                if (scope.Prefix == declaration.Prefix)
                {
                    inherited = scope.Uri;
                    break;
                }
            }

            return inherited != declaration.Uri;
        }

        /// <summary>Gets the canonical escape for a character.</summary>
        /// <param name="value">The character.</param>
        /// <param name="attribute">Whether the character is in an attribute value.</param>
        /// <returns>The replacement text, or null when the character is written as is.</returns>
        private static string? GetReplacement(char value, bool attribute) => value switch
        {
            '&' => "&amp;",
            '<' => "&lt;",
            '>' when !attribute => "&gt;",
            '"' when attribute => "&quot;",
            '\t' when attribute => "&#x9;",
            '\n' when attribute => "&#xA;",
            '\r' => "&#xD;",
            _ => null,
        };

        /// <summary>Writes a comment or instruction outside the root element.</summary>
        /// <param name="node">The node.</param>
        /// <param name="afterRoot">Whether the node follows the root element.</param>
        private void WriteTopLevel(XmlNode node, bool afterRoot)
        {
            if (afterRoot)
            {
                Write('\n');
            }

            WriteLeaf(node);
            if (!afterRoot)
            {
                Write('\n');
            }
        }

        /// <summary>Writes a node's opening part or its whole content when it has no children.</summary>
        /// <param name="node">The node.</param>
        /// <param name="isApex">Whether the node is the first node of the canonicalized subtree.</param>
        /// <returns>The first child to descend into, or null.</returns>
        private XmlNode? Enter(XmlNode node, bool isApex)
        {
            if (node is XmlElement element)
            {
                StartElement(element, isApex);
                return element.FirstChild;
            }

            if (node.NodeType == XmlNodeType.EntityReference)
            {
                return node.FirstChild;
            }

            WriteLeaf(node);
            return null;
        }

        /// <summary>Writes the closing part of an element.</summary>
        /// <param name="node">The node being left.</param>
        private void Leave(XmlNode node)
        {
            if (node is not XmlElement element)
            {
                return;
            }

            Write("</");
            Write(element.Name);
            Write('>');
            _scopes.RemoveAt(_scopes.Count - 1);
        }

        /// <summary>Writes a node that has no element content.</summary>
        /// <param name="node">The node.</param>
        private void WriteLeaf(XmlNode node)
        {
            var type = node.NodeType;
            if (type is XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace)
            {
                WriteEscaped(node.Value ?? string.Empty, false);
            }
            else if (type == XmlNodeType.Comment && _comments)
            {
                Write("<!--");
                Write(node.Value ?? string.Empty);
                Write("-->");
            }
            else if (type == XmlNodeType.ProcessingInstruction)
            {
                WriteInstruction(node);
            }
        }

        /// <summary>Writes a processing instruction.</summary>
        /// <param name="node">The instruction.</param>
        private void WriteInstruction(XmlNode node)
        {
            Write("<?");
            Write(node.Name);
            if (!string.IsNullOrEmpty(node.Value))
            {
                Write(' ');
                Write(node.Value);
            }

            Write("?>");
        }

        /// <summary>Writes an element's start tag with its sorted namespace declarations and attributes.</summary>
        /// <param name="element">The element.</param>
        /// <param name="isApex">Whether the element is the first node of the canonicalized subtree.</param>
        private void StartElement(XmlElement element, bool isApex)
        {
            _attributes.Clear();
            _declarations.Clear();
            CollectOwn(element);
            if (isApex)
            {
                CollectInherited(element);
            }

            _declarations.Sort(CompareDeclarations);
            _attributes.Sort(CompareAttributes);
            var parent = _scopes.Count == 0 ? null : _scopes[^1];
            var head = parent;
            Write('<');
            Write(element.Name);
            foreach (var declaration in _declarations)
            {
                if (!NeedsOutput(parent, declaration))
                {
                    continue;
                }

                head = new(declaration.Prefix, declaration.Uri, head);
                Write(" xmlns");
                if (declaration.Prefix.Length != 0)
                {
                    Write(':');
                    Write(declaration.Prefix);
                }

                Write("=\"");
                WriteEscaped(declaration.Uri, true);
                Write('"');
            }

            foreach (var attribute in _attributes)
            {
                Write(' ');
                Write(attribute.Name);
                Write("=\"");
                WriteEscaped(attribute.Value, true);
                Write('"');
            }

            Write('>');
            _scopes.Add(head);
        }

        /// <summary>Collects the declarations and attributes written on an element.</summary>
        /// <param name="element">The element.</param>
        private void CollectOwn(XmlElement element)
        {
            foreach (XmlAttribute attribute in element.Attributes)
            {
                if (attribute.NamespaceURI == XmlnsNamespace)
                {
                    _declarations.Add(new(GetDeclaredPrefix(attribute), attribute.Value));
                }
                else
                {
                    _attributes.Add(attribute);
                }
            }

            AddImplicit(element);
        }

        /// <summary>Adds the namespace declarations and xml:* attributes an apex element inherits from its ancestors.</summary>
        /// <param name="apex">The apex element.</param>
        private void CollectInherited(XmlElement apex)
        {
            for (var ancestor = apex.ParentNode as XmlElement; ancestor is not null; ancestor = ancestor.ParentNode as XmlElement)
            {
                foreach (XmlAttribute attribute in ancestor.Attributes)
                {
                    if (attribute.NamespaceURI == XmlnsNamespace)
                    {
                        var prefix = GetDeclaredPrefix(attribute);
                        if (!HasDeclaration(prefix))
                        {
                            _declarations.Add(new(prefix, attribute.Value));
                        }
                    }
                    else if (attribute.NamespaceURI == XmlNamespace && !HasAttribute(attribute))
                    {
                        _attributes.Add(attribute);
                    }
                }

                AddImplicit(ancestor);
            }
        }

        /// <summary>Adds the declarations that serializing an element and its attributes would need but the DOM does not hold.</summary>
        /// <param name="element">The element.</param>
        private void AddImplicit(XmlElement element)
        {
            TryDeclare(element.Prefix, element.NamespaceURI);
            foreach (XmlAttribute attribute in element.Attributes)
            {
                if (attribute.NamespaceURI != XmlnsNamespace && attribute.Prefix.Length != 0)
                {
                    TryDeclare(attribute.Prefix, attribute.NamespaceURI);
                }
            }
        }

        /// <summary>Adds a declaration unless the prefix is reserved or already declared.</summary>
        /// <param name="prefix">The prefix.</param>
        /// <param name="uri">The namespace name.</param>
        private void TryDeclare(string prefix, string uri)
        {
            if (prefix is XmlPrefix or XmlnsPrefix || HasDeclaration(prefix))
            {
                return;
            }

            _declarations.Add(new(prefix, uri));
        }

        /// <summary>Checks whether the element being started already declares a prefix.</summary>
        /// <param name="prefix">The prefix.</param>
        /// <returns>Whether a declaration exists.</returns>
        private bool HasDeclaration(string prefix)
        {
            foreach (var declaration in _declarations)
            {
                if (declaration.Prefix == prefix)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Checks whether the element being started already has an attribute with the same name.</summary>
        /// <param name="candidate">The inherited attribute.</param>
        /// <returns>Whether the attribute exists.</returns>
        private bool HasAttribute(XmlAttribute candidate)
        {
            foreach (var attribute in _attributes)
            {
                if (attribute.NamespaceURI == candidate.NamespaceURI && attribute.LocalName == candidate.LocalName)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Writes text without escaping.</summary>
        /// <param name="text">The text.</param>
        private void Write(ReadOnlySpan<char> text)
        {
            if (text.IsEmpty)
            {
                return;
            }

            var span = _output.GetSpan(Encoding.UTF8.GetMaxByteCount(text.Length));
            _output.Advance(Encoding.UTF8.GetBytes(text, span));
        }

        /// <summary>Writes one ASCII character.</summary>
        /// <param name="value">The character.</param>
        private void Write(char value)
        {
            _output.GetSpan(1)[0] = (byte)value;
            _output.Advance(1);
        }

        /// <summary>Writes text with the escapes Canonical XML defines for text or attribute values.</summary>
        /// <param name="value">The text.</param>
        /// <param name="attribute">Whether the text is an attribute value.</param>
        private void WriteEscaped(string value, bool attribute)
        {
            var start = 0;
            for (var index = 0; index < value.Length; index++)
            {
                var replacement = GetReplacement(value[index], attribute);
                if (replacement is null)
                {
                    continue;
                }

                Write(value.AsSpan(start, index - start));
                Write(replacement);
                start = index + 1;
            }

            Write(value.AsSpan(start));
        }
    }

    /// <summary>A namespace declaration already written, linked to the declarations written by the enclosing elements.</summary>
    /// <param name="Prefix">The bound prefix.</param>
    /// <param name="Uri">The bound namespace name.</param>
    /// <param name="Parent">The declaration written before this one.</param>
    private sealed record Rendered(string Prefix, string Uri, Rendered? Parent);
}
