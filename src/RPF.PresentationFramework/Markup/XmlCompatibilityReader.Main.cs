// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Xml;

namespace System.Windows.Markup;

/// <summary>Implements WPF streaming XML markup compatibility preprocessing.</summary>
/// <remarks>
/// This unwired filter preserves the complete WPF compatibility grammar and namespace mapping behavior.
/// It does not validate XPS schemas, root namespaces, resource URIs, packages, or object construction.
/// </remarks>
internal sealed partial class XmlCompatibilityReader : XmlWrappingReader
{
    /// <summary>The xmlns declaration state.</summary>
    private const string XmlnsDeclaration = "xmlns";

    /// <summary>The markup compatibility uri state.</summary>
    private const string MarkupCompatibilityURI = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The predefined namespaces state.</summary>
    private static readonly string[] _predefinedNamespaces =
    [
        "http://www.w3.org/2000/xmlns/",
        "http://www.w3.org/XML/1998/namespace",
        "http://www.w3.org/2001/XMLSchema-instance",
        MarkupCompatibilityURI,
    ];

    /// <summary>The namespace callback state.</summary>
    private readonly IsXmlNamespaceSupportedCallback? _namespaceCallback;

    /// <summary>The namespace map state.</summary>
    private readonly Dictionary<string, string?> _namespaceMap = [];

    /// <summary>The element handler state.</summary>
    private readonly Dictionary<string, HandleElementCallback> _elementHandler = [];

    /// <summary>The attribute handler state.</summary>
    private readonly Dictionary<string, HandleAttributeCallback> _attributeHandler = [];

    /// <summary>The in attribute state.</summary>
    private bool _inAttribute;

    /// <summary>The current name state.</summary>
    private string _currentName = string.Empty;

    /// <summary>The known namespaces state.</summary>
    private Dictionary<string, object?>? _knownNamespaces;

    /// <summary>The subsuming namespaces state.</summary>
    private Dictionary<string, object?>? _subsumingNamespaces;

    /// <summary>The depth offset state.</summary>
    private int _depthOffset;

    /// <summary>The ignored attribute count state.</summary>
    private int _ignoredAttributeCount;

    /// <summary>The attribute position state.</summary>
    private int _attributePosition;

    /// <summary>The compatibility uri state.</summary>
    private string? _compatibilityUri;

    /// <summary>The alternate content state.</summary>
    private string? _alternateContent;

    /// <summary>The choice state.</summary>
    private string? _choice;

    /// <summary>The fallback state.</summary>
    private string? _fallback;

    /// <summary>The requires state.</summary>
    private string? _requires;

    /// <summary>The ignorable state.</summary>
    private string? _ignorable;

    /// <summary>The must understand state.</summary>
    private string? _mustUnderstand;

    /// <summary>The process content state.</summary>
    private string? _processContent;

    /// <summary>The preserve elements state.</summary>
    private string? _preserveElements;

    /// <summary>The preserve attributes state.</summary>
    private string? _preserveAttributes;

    /// <summary>The compatibility scope state.</summary>
    private CompatibilityScope? _compatibilityScope;

    /// <summary>The is previous element empty state.</summary>
    private bool _isPreviousElementEmpty;

    /// <summary>The previous element depth state.</summary>
    private int _previousElementDepth;

    /// <summary>Initializes a new instance of the XmlCompatibilityReader class.</summary>
    /// <param name = "baseReader">The base reader.</param>
    public XmlCompatibilityReader(XmlReader baseReader)
        : base(baseReader)
    {
        _compatibilityScope = CreateRootScope();
        foreach (string xmlNamespace in _predefinedNamespaces)
        {
            AddKnownNamespace(xmlNamespace);
            _namespaceMap[xmlNamespace] = xmlNamespace;
            _ = Reader.NameTable.Add(xmlNamespace);
        }

        _elementHandler.Add(AlternateContent, HandleAlternateContent);
        _elementHandler.Add(Choice, HandleChoice);
        _elementHandler.Add(Fallback, HandleFallback);
        _attributeHandler.Add(Ignorable, HandleIgnorable);
        _attributeHandler.Add(MustUnderstand, HandleMustUnderstand);
        _attributeHandler.Add(ProcessContent, HandleProcessContent);
        _attributeHandler.Add(PreserveElements, HandlePreserveElements);
        _attributeHandler.Add(PreserveAttributes, HandlePreserveAttributes);
    }

    /// <summary>Initializes a new instance of the XmlCompatibilityReader class.</summary>
    /// <param name = "baseReader">The base reader.</param>
    /// <param name = "isXmlNamespaceSupported">The is xml namespace supported.</param>
    public XmlCompatibilityReader(XmlReader baseReader, IsXmlNamespaceSupportedCallback? isXmlNamespaceSupported)
        : this(baseReader)
    {
        _namespaceCallback = isXmlNamespaceSupported;
    }

    /// <summary>Initializes a new instance of the XmlCompatibilityReader class.</summary>
    /// <param name = "baseReader">The base reader.</param>
    /// <param name = "isXmlNamespaceSupported">The is xml namespace supported.</param>
    /// <param name = "supportedNamespaces">The supported namespaces.</param>
    public XmlCompatibilityReader(XmlReader baseReader, IsXmlNamespaceSupportedCallback? isXmlNamespaceSupported, IEnumerable<string> supportedNamespaces)
        : this(baseReader, isXmlNamespaceSupported)
    {
        foreach (string xmlNamespace in supportedNamespaces)
        {
            AddKnownNamespace(xmlNamespace);
            _namespaceMap[xmlNamespace] = xmlNamespace;
        }
    }

    /// <summary>Initializes a new instance of the XmlCompatibilityReader class.</summary>
    /// <param name = "baseReader">The base reader.</param>
    /// <param name = "supportedNamespaces">The supported namespaces.</param>
    public XmlCompatibilityReader(XmlReader baseReader, IEnumerable<string> supportedNamespaces)
        : this(baseReader, null, supportedNamespaces)
    {
    }

    /// <inheritdoc/>
    public override string Value
    {
        get
        {
            if (string.Equals(XmlnsDeclaration, Reader.LocalName, StringComparison.Ordinal))
            {
                return LookupNamespace(string.Empty)!;
            }

            return string.Equals(XmlnsDeclaration, Reader.Prefix, StringComparison.Ordinal)
                ? LookupNamespace(Reader.LocalName)!
                : Reader.Value;
        }
    }

    /// <inheritdoc/>
    public override string NamespaceURI => GetMappedNamespace(Reader.NamespaceURI);

    /// <inheritdoc/>
    public override int Depth => Reader.Depth - _depthOffset;

    /// <inheritdoc/>
    public override bool HasAttributes => AttributeCount != 0;

    /// <inheritdoc/>
    public override int AttributeCount => Reader.AttributeCount - _ignoredAttributeCount;

    /// <summary>Gets or sets a value indicating whether to normalize white space and attribute values.</summary>
    internal bool Normalization
    {
        get => Reader is XmlTextReader reader && reader.Normalization;
        set
        {
            if (Reader is not XmlTextReader reader)
            {
                return;
            }

            reader.Normalization = value;
        }
    }

    /// <summary>Gets the encoding of the underlying XAML stream.</summary>
    internal System.Text.Encoding? Encoding =>
        Reader is XmlTextReader textReader ? textReader.Encoding : new System.Text.UTF8Encoding(true, true);

    /// <summary>Gets the scope.</summary>
    private CompatibilityScope Scope => _compatibilityScope!;

    /// <summary>Gets the alternate content.</summary>
    private string AlternateContent => _alternateContent ??= Reader.NameTable.Add("AlternateContent");

    /// <summary>Gets the choice.</summary>
    private string Choice => _choice ??= Reader.NameTable.Add("Choice");

    /// <summary>Gets the fallback.</summary>
    private string Fallback => _fallback ??= Reader.NameTable.Add("Fallback");

    /// <summary>Gets the requires.</summary>
    private string Requires => _requires ??= Reader.NameTable.Add("Requires");

    /// <summary>Gets the ignorable.</summary>
    private string Ignorable => _ignorable ??= Reader.NameTable.Add("Ignorable");

    /// <summary>Gets the must understand.</summary>
    private string MustUnderstand => _mustUnderstand ??= Reader.NameTable.Add("MustUnderstand");

    /// <summary>Gets the process content.</summary>
    private string ProcessContent => _processContent ??= Reader.NameTable.Add("ProcessContent");

    /// <summary>Gets the preserve elements.</summary>
    private string PreserveElements => _preserveElements ??= Reader.NameTable.Add("PreserveElements");

    /// <summary>Gets the preserve attributes.</summary>
    private string PreserveAttributes => _preserveAttributes ??= Reader.NameTable.Add("PreserveAttributes");

    /// <summary>Gets the compatibility uri.</summary>
    private string CompatibilityUri => _compatibilityUri ??= Reader.NameTable.Add(MarkupCompatibilityURI);

    /// <inheritdoc/>
    public override bool Read()
    {
        if (_isPreviousElementEmpty)
        {
            _isPreviousElementEmpty = false;
            ScanForEndCompatibility(_previousElementDepth);
        }

        bool more = Reader.Read();
        while (more)
        {
            XmlNodeType nodeType = Reader.NodeType;
            if (nodeType == XmlNodeType.Element && !ReadStartElement(ref more))
            {
                continue;
            }

            if (nodeType == XmlNodeType.EndElement && !ReadEndElement(ref more))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    /// <summary>Composes an XML compatibility reader with a trusted supported-namespace snapshot.</summary>
    /// <param name="reader">The owned source XML reader.</param>
    /// <param name="supportedNamespaces">The understood namespace identifiers.</param>
    /// <returns>The compatibility-preprocessing reader.</returns>
    internal static XmlReader CreateCompatibleReader(XmlReader reader, IEnumerable<string> supportedNamespaces) => new XmlCompatibilityReader(reader, supportedNamespaces);

    /// <summary>Creates the initial private scope while construction initializes the reader.</summary>
    /// <returns>The root compatibility scope.</returns>
    private CompatibilityScope CreateRootScope() => new(null, -1, this);
}
