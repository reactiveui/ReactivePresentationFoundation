// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xml;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Reads XAML nodes from XML using a XAML schema context.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Manual public accessors preserve the canonical metadata without compiler-generated accessor attributes.")]
public class XamlXmlReader : XamlReader, IXamlLineInfo
{
    /// <summary>The schema supplied at construction.</summary>
    private readonly XamlSchemaContext _schemaContext;

    /// <summary>The streaming parser, which retains its settings snapshot.</summary>
    private readonly XamlXmlParser _parser;

    /// <summary>The lazy public node sequence.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Usage",
        "CA2213:Disposable fields should be disposed",
        Justification = "The iterator owns no resources. Canonical inherited disposal preserves position and leaves XML input open; no Dispose override is declared.")]
    private readonly IEnumerator<XamlBufferNode> _nodes;

    /// <summary>The current public node and source location.</summary>
    private XamlBufferNode _current;

    /// <summary>Whether the public stream has ended.</summary>
    private bool _isEof;

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="stream">The XML byte stream.</param>
    public XamlXmlReader(Stream stream)
        : this(stream, new XamlSchemaContext(), null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="stream">The XML byte stream.</param>
    /// <param name="schemaContext">The schema used to resolve types and members.</param>
    public XamlXmlReader(Stream stream, XamlSchemaContext schemaContext)
        : this(stream, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="stream">The XML byte stream.</param>
    /// <param name="settings">The reader settings, or null for defaults.</param>
    public XamlXmlReader(Stream stream, XamlXmlReaderSettings settings)
        : this(stream, new XamlSchemaContext(), settings)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="stream">The XML byte stream.</param>
    /// <param name="schemaContext">The schema used to resolve types and members.</param>
    /// <param name="settings">The reader settings, or null for defaults.</param>
    public XamlXmlReader(Stream stream, XamlSchemaContext schemaContext, XamlXmlReaderSettings settings)
        : this(CreateReader(stream, schemaContext, settings), schemaContext, settings)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="textReader">The XML character reader.</param>
    public XamlXmlReader(TextReader textReader)
        : this(textReader, new XamlSchemaContext(), null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="textReader">The XML character reader.</param>
    /// <param name="schemaContext">The schema used to resolve types and members.</param>
    public XamlXmlReader(TextReader textReader, XamlSchemaContext schemaContext)
        : this(textReader, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="textReader">The XML character reader.</param>
    /// <param name="settings">The reader settings, or null for defaults.</param>
    public XamlXmlReader(TextReader textReader, XamlXmlReaderSettings settings)
        : this(textReader, new XamlSchemaContext(), settings)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="textReader">The XML character reader.</param>
    /// <param name="schemaContext">The schema used to resolve types and members.</param>
    /// <param name="settings">The reader settings, or null for defaults.</param>
    public XamlXmlReader(TextReader textReader, XamlSchemaContext schemaContext, XamlXmlReaderSettings settings)
        : this(CreateReader(textReader, schemaContext, settings), schemaContext, settings)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="fileName">The XML file name or URI.</param>
    public XamlXmlReader(string fileName)
        : this(fileName, new XamlSchemaContext(), null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="fileName">The XML file name or URI.</param>
    /// <param name="schemaContext">The schema used to resolve types and members.</param>
    public XamlXmlReader(string fileName, XamlSchemaContext schemaContext)
        : this(fileName, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="fileName">The XML file name or URI.</param>
    /// <param name="settings">The reader settings, or null for defaults.</param>
    public XamlXmlReader(string fileName, XamlXmlReaderSettings settings)
        : this(fileName, new XamlSchemaContext(), settings)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="fileName">The XML file name or URI.</param>
    /// <param name="schemaContext">The schema used to resolve types and members.</param>
    /// <param name="settings">The reader settings, or null for defaults.</param>
    public XamlXmlReader(string fileName, XamlSchemaContext schemaContext, XamlXmlReaderSettings settings)
        : this(CreateReader(fileName, schemaContext, settings), schemaContext, settings)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="xmlReader">The XML reader.</param>
    public XamlXmlReader(XmlReader xmlReader)
        : this(xmlReader, new XamlSchemaContext(), null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="xmlReader">The XML reader.</param>
    /// <param name="schemaContext">The schema used to resolve types and members.</param>
    public XamlXmlReader(XmlReader xmlReader, XamlSchemaContext schemaContext)
        : this(xmlReader, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="xmlReader">The XML reader.</param>
    /// <param name="settings">The reader settings, or null for defaults.</param>
    public XamlXmlReader(XmlReader xmlReader, XamlXmlReaderSettings settings)
        : this(xmlReader, new XamlSchemaContext(), settings)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlReader"/> class.</summary>
    /// <param name="xmlReader">The XML reader.</param>
    /// <param name="schemaContext">The schema used to resolve types and members.</param>
    /// <param name="settings">The reader settings, or null for defaults.</param>
    public XamlXmlReader(XmlReader xmlReader, XamlSchemaContext schemaContext, XamlXmlReaderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(xmlReader);
        ArgumentNullException.ThrowIfNull(schemaContext);
        _schemaContext = schemaContext;
        _parser = new(xmlReader, schemaContext, new XamlXmlReaderSettings(settings));
        _nodes = _parser.Parse().GetEnumerator();
    }

    /// <inheritdoc/>
    public override XamlNodeType NodeType { get => _current.NodeType; }

    /// <inheritdoc/>
    public override bool IsEof { get => _isEof; }

    /// <inheritdoc/>
    public override NamespaceDeclaration Namespace { get => NodeType == XamlNodeType.NamespaceDeclaration ? (NamespaceDeclaration)_current.Data : null; }

    /// <inheritdoc/>
    public override XamlType Type { get => NodeType == XamlNodeType.StartObject ? (XamlType)_current.Data : null; }

    /// <inheritdoc/>
    public override object Value { get => NodeType == XamlNodeType.Value ? _current.Data : null; }

    /// <inheritdoc/>
    public override XamlMember Member { get => NodeType == XamlNodeType.StartMember ? (XamlMember)_current.Data : null; }

    /// <inheritdoc/>
    public override XamlSchemaContext SchemaContext { get => _schemaContext; }

    /// <inheritdoc/>
    public bool HasLineInfo { get => _parser.HasLineInfo; }

    /// <inheritdoc/>
    public int LineNumber { get => _current.LineNumber; }

    /// <inheritdoc/>
    public int LinePosition { get => _current.LinePosition; }

    /// <inheritdoc/>
    public override bool Read()
    {
        if (IsDisposed)
        {
            throw new ObjectDisposedException("System.Xaml.XamlXmlReader");
        }

        if (_isEof)
        {
            return false;
        }

        if (_nodes.MoveNext())
        {
            var next = _nodes.Current;
            if (next.Data is XamlParseException error)
            {
                throw error;
            }

            if (next.IsEof)
            {
                return EndOfStream();
            }

            _current = next;
            return true;
        }

        return EndOfStream();
    }

    /// <summary>Creates a non-owning XML reader over a byte stream.</summary>
    /// <param name="stream">The XML byte stream.</param>
    /// <param name="schemaContext">The schema context to validate before opening the input.</param>
    /// <param name="settings">The settings that supply the initial base URI.</param>
    /// <returns>The configured XML reader.</returns>
    private static XmlReader CreateReader(Stream stream, XamlSchemaContext schemaContext, XamlXmlReaderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(schemaContext);
        return XmlReader.Create(stream, XmlSettings(), settings?.BaseUri?.ToString() ?? string.Empty);
    }

    /// <summary>Creates a non-owning XML reader over characters.</summary>
    /// <param name="textReader">The XML character reader.</param>
    /// <param name="schemaContext">The schema context to validate before opening the input.</param>
    /// <param name="settings">The settings that supply the initial base URI.</param>
    /// <returns>The configured XML reader.</returns>
    private static XmlReader CreateReader(TextReader textReader, XamlSchemaContext schemaContext, XamlXmlReaderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(textReader);
        ArgumentNullException.ThrowIfNull(schemaContext);
        return XmlReader.Create(textReader, XmlSettings(), settings?.BaseUri?.ToString() ?? string.Empty);
    }

    /// <summary>Opens the supplied XML file or URI.</summary>
    /// <param name="fileName">The XML file name or URI.</param>
    /// <param name="schemaContext">The schema context to validate before opening the input.</param>
    /// <param name="settings">The retained reader settings.</param>
    /// <returns>The configured XML reader.</returns>
    private static XmlReader CreateReader(string fileName, XamlSchemaContext schemaContext, XamlXmlReaderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(schemaContext);
        _ = settings;
        return XmlReader.Create(fileName, XmlSettings());
    }

    /// <summary>Creates XML settings without external entity resolution or input ownership.</summary>
    /// <returns>XML settings with prohibited DTD processing and no input ownership.</returns>
    private static XmlReaderSettings XmlSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        CloseInput = false,
        IgnoreComments = true,
        IgnoreProcessingInstructions = true,
    };

    /// <summary>Exposes the completed stream while retaining the scanner's final source location.</summary>
    /// <returns>False because the stream has ended.</returns>
    private bool EndOfStream()
    {
        _current = new(lineNumber: _parser.EndLineNumber, linePosition: _parser.EndLinePosition);
        _isEof = true;
        return false;
    }
}
