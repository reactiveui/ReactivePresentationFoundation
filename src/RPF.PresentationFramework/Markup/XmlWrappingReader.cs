// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Diagnostics;
using System.Xml;
using System.Xml.Schema;

namespace System.Windows.Markup;

/// <summary>Forwards XML reader operations to a replaceable underlying reader.</summary>
internal class XmlWrappingReader : XmlReader, IXmlLineInfo, IXmlNamespaceResolver
{
    /// <summary>The wrapped reader.</summary>
    private XmlReader _reader;

    /// <summary>The wrapped reader's optional line information.</summary>
    private IXmlLineInfo? _readerAsIXmlLineInfo;

    /// <summary>The wrapped reader's optional namespace resolver.</summary>
    private IXmlNamespaceResolver? _readerAsResolver;

    /// <summary>Initializes a new instance of the <see cref="XmlWrappingReader"/> class.</summary>
    /// <param name="baseReader">The reader to wrap.</param>
    internal XmlWrappingReader(XmlReader baseReader)
    {
        Debug.Assert(baseReader is not null, "The wrapped reader must not be null.");
        _reader = baseReader;
        _readerAsIXmlLineInfo = baseReader as IXmlLineInfo;
        _readerAsResolver = baseReader as IXmlNamespaceResolver;
    }

    /// <inheritdoc/>
    public override XmlReaderSettings? Settings => _reader.Settings;

    /// <inheritdoc/>
    public override XmlNodeType NodeType => _reader.NodeType;

    /// <inheritdoc/>
    public override string Name => _reader.Name;

    /// <inheritdoc/>
    public override string LocalName => _reader.LocalName;

    /// <inheritdoc/>
    public override string NamespaceURI => _reader.NamespaceURI;

    /// <inheritdoc/>
    public override string Prefix => _reader.Prefix;

    /// <inheritdoc/>
    public override bool HasValue => _reader.HasValue;

    /// <inheritdoc/>
    public override string Value => _reader.Value;

    /// <inheritdoc/>
    public override int Depth => _reader.Depth;

    /// <inheritdoc/>
    public override string BaseURI => _reader.BaseURI;

    /// <inheritdoc/>
    public override bool IsEmptyElement => _reader.IsEmptyElement;

    /// <inheritdoc/>
    public override bool IsDefault => _reader.IsDefault;

    /// <inheritdoc/>
    public override char QuoteChar => _reader.QuoteChar;

    /// <inheritdoc/>
    public override XmlSpace XmlSpace => _reader.XmlSpace;

    /// <inheritdoc/>
    public override string XmlLang => _reader.XmlLang;

    /// <inheritdoc/>
    public override IXmlSchemaInfo? SchemaInfo => _reader.SchemaInfo;

    /// <inheritdoc/>
    public override Type ValueType => _reader.ValueType;

    /// <inheritdoc/>
    public override int AttributeCount => _reader.AttributeCount;

    /// <inheritdoc/>
    public override bool CanResolveEntity => _reader.CanResolveEntity;

    /// <inheritdoc/>
    public override bool EOF => _reader.EOF;

    /// <inheritdoc/>
    public override ReadState ReadState => _reader.ReadState;

    /// <inheritdoc/>
    public override bool HasAttributes => _reader.HasAttributes;

    /// <inheritdoc/>
    public override XmlNameTable NameTable => _reader.NameTable;

    /// <inheritdoc/>
    public virtual int LineNumber => _readerAsIXmlLineInfo?.LineNumber ?? 0;

    /// <inheritdoc/>
    public virtual int LinePosition => _readerAsIXmlLineInfo?.LinePosition ?? 0;

    /// <summary>Gets or sets the wrapped reader and its optional interfaces.</summary>
    protected XmlReader Reader
    {
        get => _reader;
        set
        {
            _reader = value;
            _readerAsIXmlLineInfo = value as IXmlLineInfo;
            _readerAsResolver = value as IXmlNamespaceResolver;
        }
    }

    /// <inheritdoc/>
    public override string this[int i] => _reader[i];

    /// <inheritdoc/>
    public override string? this[string name] => _reader[name];

    /// <inheritdoc/>
    public override string? this[string name, string? namespaceURI] => _reader[name, namespaceURI];

    /// <inheritdoc/>
    public override string? GetAttribute(string name) => _reader.GetAttribute(name);

    /// <inheritdoc/>
    public override string? GetAttribute(string name, string? namespaceURI) => _reader.GetAttribute(name, namespaceURI);

    /// <inheritdoc/>
    public override string GetAttribute(int i) => _reader.GetAttribute(i);

    /// <inheritdoc/>
    public override bool MoveToAttribute(string name) => _reader.MoveToAttribute(name);

    /// <inheritdoc/>
    public override bool MoveToAttribute(string name, string? ns) => _reader.MoveToAttribute(name, ns);

    /// <inheritdoc/>
    public override void MoveToAttribute(int i) => _reader.MoveToAttribute(i);

    /// <inheritdoc/>
    public override bool MoveToFirstAttribute() => _reader.MoveToFirstAttribute();

    /// <inheritdoc/>
    public override bool MoveToNextAttribute() => _reader.MoveToNextAttribute();

    /// <inheritdoc/>
    public override bool MoveToElement() => _reader.MoveToElement();

    /// <inheritdoc/>
    public override bool Read() => _reader.Read();

    /// <inheritdoc/>
    public override void Close() => _reader.Close();

    /// <inheritdoc/>
    public override void Skip() => _reader.Skip();

    /// <inheritdoc/>
    public override string? LookupNamespace(string prefix) => _reader.LookupNamespace(prefix);

    /// <inheritdoc/>
    public override void ResolveEntity() => _reader.ResolveEntity();

    /// <inheritdoc/>
    public override bool ReadAttributeValue() => _reader.ReadAttributeValue();

    /// <inheritdoc/>
    public virtual bool HasLineInfo() => _readerAsIXmlLineInfo?.HasLineInfo() ?? false;

    /// <inheritdoc/>
    string? IXmlNamespaceResolver.LookupPrefix(string namespaceName) => _readerAsResolver?.LookupPrefix(namespaceName);

    /// <inheritdoc/>
    IDictionary<string, string> IXmlNamespaceResolver.GetNamespacesInScope(XmlNamespaceScope scope) => _readerAsResolver?.GetNamespacesInScope(scope)!;

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                ((IDisposable)_reader).Dispose();
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }
}
