// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Markup compatibility rules adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Runtime.InteropServices;
using System.Text;
using System.Xaml.Schema;
using System.Xml;

namespace System.Xaml;

#nullable disable annotations

    /// <summary>Translates a bounded XML token lookahead into schema-backed XAML nodes.</summary>
internal sealed partial class XamlXmlParser
{
    /// <summary>The XML namespace URI.</summary>
    private const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";

    /// <summary>The XML namespace declaration URI.</summary>
    private const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

    /// <summary>The reserved namespace declaration prefix.</summary>
    private const string XmlnsPrefix = "xmlns";

    /// <summary>The XML Schema instance namespace URI.</summary>
    private const string XmlSchemaInstanceNamespace = "http://www.w3.org/2001/XMLSchema-instance";

    /// <summary>The markup compatibility namespace URI.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The source XML reader; its lifetime belongs to the caller.</summary>
    private readonly XmlReader _xml;

    /// <summary>The schema descriptor authority.</summary>
    private readonly XamlSchemaContext _schema;

    /// <summary>The construction-time settings snapshot.</summary>
    private readonly XamlXmlReaderSettings _settings;

    /// <summary>Namespace and compatibility scopes indexed by XML element depth.</summary>
    private readonly Dictionary<int, XmlScope> _scopes = [];

    /// <summary>Compatibility wrapper depths that do not appear in the XAML stream.</summary>
    private readonly Dictionary<int, bool> _alternateContent = [];

    /// <summary>Physical closing tags for transparent ProcessContent wrappers.</summary>
    private readonly HashSet<int> _processContentEnds = [];

    /// <summary>The first start tag, retained while the scanner reads one token ahead.</summary>
    private readonly XmlToken _root;

    /// <summary>The lookahead token.</summary>
    private XmlToken _token;

    /// <summary>The latest physical source location.</summary>
    private XmlLocation _location;

    /// <summary>Initializes a new instance of the <see cref="XamlXmlParser"/> class.</summary>
    /// <param name="xml">The source XML reader.</param>
    /// <param name="schema">The schema descriptor authority.</param>
    /// <param name="settings">The retained settings snapshot.</param>
    internal XamlXmlParser(XmlReader xml, XamlSchemaContext schema, XamlXmlReaderSettings settings)
    {
        _xml = xml;
        _schema = schema;
        _settings = settings;
        HasLineInfo = settings.ProvideLineInfo;
        Advance();
        _root = _token;
        if (_root.Kind != XmlNodeType.Element)
        {
            throw Unexpected("NONE", "Element ::= . EmptyElement | ( StartElement ElementBody ).");
        }

        // Validate attributes before exposing the initial public None node. Child
        // property-element grammar remains deferred until the consumer reads it.
        _root.ResolvedType = ResolveObjectType(_root);
        foreach (var attribute in _root.Attributes)
        {
            if (ShouldBufferMarkup(attribute, _root.Scope))
            {
                attribute.ExpandedValue = BufferMarkup(attribute, _root.Scope);
            }
        }

        Advance();
    }

    /// <summary>Gets a value indicating whether source coordinates are available.</summary>
    internal bool HasLineInfo { get; }

    /// <summary>Gets the physical end-of-stream line when line information is enabled.</summary>
    internal int EndLineNumber => HasLineInfo ? _location.Line : 0;

    /// <summary>Gets the physical end-of-stream position when line information is enabled.</summary>
    internal int EndLinePosition => HasLineInfo ? _location.Position : 0;

    /// <summary>Emits the document's public node stream.</summary>
    /// <returns>The lazy schema-backed nodes.</returns>
    internal IEnumerable<XamlBufferNode> Parse()
    {
        foreach (var node in ParseObject(_root, true))
        {
            yield return node;
        }
    }

    /// <summary>Tests whether the declaring type is in an object's schema base chain.</summary>
    /// <param name="owner">The schema type that owns the member.</param>
    /// <param name="declaring">The member's declaring type.</param>
    /// <returns>True if the requested condition holds.</returns>
    private static bool IsBaseType(XamlType owner, XamlType declaring)
    {
        for (var current = owner.BaseType; current is not null; current = current.BaseType)
        {
            if (current.Equals(declaring))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Tests whether an attribute supplies generic arguments.</summary>
    /// <param name="attribute">The captured source attribute.</param>
    /// <returns>True if the requested condition holds.</returns>
    private static bool IsTypeArguments(XmlAttributeToken attribute) => attribute.Namespace == XamlLanguage.Xaml2006Namespace && attribute.Name == "TypeArguments";

    /// <summary>Tests whether the current element denotes a member.</summary>
    /// <param name="token">The captured XML token.</param>
    /// <returns>True if the requested condition holds.</returns>
    private static bool IsPropertyElement(XmlToken token) => token.Kind == XmlNodeType.Element && token.Name.Contains('.', StringComparison.Ordinal);

    /// <summary>Tests whether a token contributes textual content.</summary>
    /// <param name="token">The captured XML token.</param>
    /// <returns>True if the requested condition holds.</returns>
    private static bool IsText(XmlToken token) => IsTextKind(token.Kind);

    /// <summary>Tests whether an XML node kind contributes textual content.</summary>
    /// <param name="kind">The XML node kind.</param>
    /// <returns>True if the node kind contributes text.</returns>
    private static bool IsTextKind(XmlNodeType kind) =>
        kind is XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace;

    /// <summary>Tests whether a token contains only XML whitespace.</summary>
    /// <param name="token">The captured XML token.</param>
    /// <returns>True if the requested condition holds.</returns>
    private static bool IsWhitespace(XmlToken token)
    {
        if (!IsText(token))
        {
            return false;
        }

        foreach (var character in token.Value)
        {
            if (!IsXmlWhitespace(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Tests whether a character is whitespace in the XML grammar.</summary>
    /// <param name="character">The source character.</param>
    /// <returns>True if the requested condition holds.</returns>
    private static bool IsXmlWhitespace(char character) => character is ' ' or '\t' or '\r' or '\n';

    /// <summary>Tests whether a schema type accepts collection items.</summary>
    /// <param name="type">The schema type being read.</param>
    /// <returns>True if the requested condition holds.</returns>
    private static bool IsCollection(XamlType type) => type.IsCollection || type.IsDictionary;

    /// <summary>Resolves the declaring namespace of an unprefixed attached attribute.</summary>
    /// <param name="attribute">The captured source attribute.</param>
    /// <param name="scope">The attribute's lexical namespace scope.</param>
    /// <returns>The attribute namespace, or the default namespace for an unprefixed attached member.</returns>
    private static string AttributeNamespace(XmlAttributeToken attribute, XmlScope scope) =>
        attribute.Namespace.Length == 0 && attribute.Name.Contains('.', StringComparison.Ordinal)
            ? scope.GetNamespace(string.Empty)
            : attribute.Namespace;

    /// <summary>Collapses XML whitespace between words and trims its boundaries.</summary>
    /// <param name="text">The source text being parsed.</param>
    /// <returns>The parsed or resolved result.</returns>
    private static string NormalizeWhitespace(string text)
    {
        var result = new StringBuilder(text.Length);
        var pendingSpace = false;
        foreach (var character in text)
        {
            if (character is ' ' or '\t' or '\r' or '\n')
            {
                pendingSpace = result.Length != 0;
            }
            else
            {
                if (pendingSpace)
                {
                    _ = result.Append(' ');
                    pendingSpace = false;
                }

                _ = result.Append(character);
            }
        }

        return result.ToString();
    }

    /// <summary>Creates a parser grammar error without changing its public exception category.</summary>
    /// <param name="nodeName">The unexpected grammar node name.</param>
    /// <param name="rule">The active grammar rule.</param>
    /// <returns>The parsed or resolved result.</returns>
    private static MS.Internal.Xaml.Parser.XamlUnexpectedParseException Unexpected(string nodeName, string rule) =>
        new($"Unexpected '{nodeName}' in parse rule '{rule}'.");

    /// <summary>Parses generic arguments while preserving the reader's exception category.</summary>
    /// <param name="text">The qualified generic argument names.</param>
    /// <param name="scope">The lexical namespace scope.</param>
    /// <returns>The parsed generic argument names.</returns>
    private static IList<XamlTypeName> ParseTypeArguments(string text, XmlScope scope)
    {
        try
        {
            return XamlTypeName.ParseList(text, scope);
        }
        catch (FormatException error)
        {
            throw new XamlParseException(error.Message);
        }
    }

    /// <summary>Creates a compatibility error at its physical XML location.</summary>
    /// <param name="message">The compatibility diagnostic.</param>
    /// <param name="location">The physical XML location.</param>
    /// <returns>The typed XML parsing exception.</returns>
    private static XmlException CompatibilityError(string message, XmlLocation location) =>
        new(message, null, location.Line, location.Position);

    /// <summary>Resolves a required compatibility prefix or reports an undefined binding.</summary>
    /// <param name="scope">The lexical namespace scope.</param>
    /// <param name="prefix">The required prefix.</param>
    /// <param name="location">The physical XML diagnostic location.</param>
    /// <returns>The prefix's namespace URI.</returns>
    private static string RequiredNamespace(XmlScope scope, string prefix, XmlLocation location) =>
        scope.GetNamespace(prefix) ?? throw CompatibilityError($"'{prefix}' prefix is not defined.", location);

    /// <summary>Splits a compatibility prefix list using its literal-space grammar.</summary>
    /// <param name="value">The compatibility attribute value.</param>
    /// <returns>The space-delimited prefixes, including empty entries.</returns>
    private static string[] SplitPrefixes(string value) => value.Trim().Split(' ');

    /// <summary>Emits an object whose start tag has already been scanned.</summary>
    /// <param name="start">The captured opening XML token.</param>
    /// <param name="isRoot">Whether the object is the document root.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> ParseObject(XmlToken start, bool isRoot)
    {
        var type = start.ResolvedType ??= ResolveObjectType(start);
        foreach (var node in ObjectOpening(start, type, isRoot))
        {
            yield return node;
        }

        foreach (var node in AttributeMembers(start, type, isRoot))
        {
            yield return node;
        }

        if (start.IsEmpty)
        {
            yield return Node(XamlNodeType.EndObject, null, _token.Location);
            yield break;
        }

        foreach (var node in ParseObjectBody(type, start))
        {
            yield return node;
        }

        var end = _token;
        Advance();
        yield return Node(XamlNodeType.EndObject, null, end.Location);
    }

    /// <summary>Emits an object's validated opening, namespace bindings and settings preamble.</summary>
    /// <param name="start">The captured opening XML token.</param>
    /// <param name="type">The resolved schema type.</param>
    /// <param name="isRoot">Whether the object is the document root.</param>
    /// <returns>The opening nodes and recoverable child diagnostics.</returns>
    private IEnumerable<XamlBufferNode> ObjectOpening(XmlToken start, XamlType type, bool isRoot)
    {
        if (!isRoot)
        {
            foreach (var error in PrepareChildAttributes(start))
            {
                yield return new XamlBufferNode(data: error);
            }
        }

        foreach (var node in NamespaceNodes(start))
        {
            yield return node;
        }

        if (IsPropertyElement(start))
        {
            var kind = start.IsEmpty ? "EMPTYPROPERTYELEMENT" : "PROPERTYELEMENT";
            throw Unexpected(kind, "Element ::= . EmptyElement | ( StartElement ElementBody ).");
        }

        yield return Node(XamlNodeType.StartObject, type, start.Location);
        if (isRoot)
        {
            foreach (var node in RootPreamble(start))
            {
                yield return node;
            }
        }
    }

    /// <summary>Emits explicit property elements and implicit object content.</summary>
    /// <param name="type">The schema type being read.</param>
    /// <param name="start">The captured opening XML token.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> ParseObjectBody(XamlType type, XmlToken start)
    {
        while (HasContent())
        {
            SkipWhitespace(start.Scope.PreserveSpace);
            if (!HasContent())
            {
                yield break;
            }

            var nodes = IsPropertyElement(_token) && !_token.Attributes.Exists(static attribute => attribute.IsNamespace)
                ? ParseProperty(type, start.Depth == _root.Depth)
                : ParseImplicitContent(type, start.Scope.PreserveSpace);
            foreach (var node in nodes)
            {
                yield return node;
            }
        }
    }

    /// <summary>Emits an explicit property element without treating it as an object.</summary>
    /// <param name="owner">The schema type that owns the member.</param>
    /// <param name="isRoot">Whether the object is the document root.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> ParseProperty(XamlType owner, bool isRoot)
    {
        var start = _token;
        var member = ResolveMember(owner, start.Namespace, start.Name, isRoot);
        yield return Node(XamlNodeType.StartMember, member, start.Location);
        ValidatePropertyAttributes(start);
        Advance();
        if (start.IsEmpty)
        {
            yield return Node(XamlNodeType.EndMember, null, _token.Location);
            yield break;
        }

        SkipWhitespace(start.Scope.PreserveSpace);
        foreach (var node in PropertyContent(start, member, owner, isRoot))
        {
            yield return node;
        }

        var end = _token.Location;
        Advance();
        yield return Node(XamlNodeType.EndMember, null, end);
    }

    /// <summary>Emits one nested object or one contiguous text run.</summary>
    /// <param name="preserveSpace">Whether XML whitespace is preserved.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> ParseContent(bool preserveSpace)
    {
        if (_token.Kind == XmlNodeType.Element)
        {
            var start = _token;
            Advance();
            foreach (var node in ParseObject(start, false))
            {
                yield return node;
            }
        }
        else
        {
            var location = _token.Location;
            var text = new StringBuilder();
            do
            {
                _ = text.Append(_token.Value);
                Advance();
            }
            while (IsText(_token));

            var value = preserveSpace ? text.ToString() : NormalizeWhitespace(text.ToString());
            if (value.Length != 0)
            {
                yield return Node(XamlNodeType.Value, value, location);
            }
        }
    }

    /// <summary>Emits the three nodes of a scalar preamble member.</summary>
    /// <param name="member">The schema member to emit.</param>
    /// <param name="value">The decoded scalar value.</param>
    /// <param name="location">The physical XML source location.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> ScalarMember(XamlMember member, string value, XmlLocation location)
    {
        yield return Node(XamlNodeType.StartMember, member, location);
        yield return Node(XamlNodeType.Value, value, location);
        yield return Node(XamlNodeType.EndMember, null, location);
    }

    /// <summary>Resolves an object's generic type arguments through the schema authority.</summary>
    /// <param name="token">The captured XML token.</param>
    /// <returns>The parsed or resolved result.</returns>
    private XamlType ResolveObjectType(XmlToken token)
    {
        XamlType[] arguments = [];
        var generic = token.Attributes.Find(IsTypeArguments);
        if (generic is not null)
        {
            var names = ParseTypeArguments(generic.Value, token.Scope);
            arguments = new XamlType[names.Count];
            for (var i = 0; i < arguments.Length; i++)
            {
                arguments[i] = ResolveTypeName(names[i]);
            }
        }

        return ResolveType(ExpandLocalNamespace(token.Namespace), token.Name, arguments, false);
    }

    /// <summary>Resolves a parsed qualified generic name without discarding unknown arguments.</summary>
    /// <param name="name">The local or qualified schema name.</param>
    /// <returns>The parsed or resolved result.</returns>
    private XamlType ResolveTypeName(XamlTypeName name)
    {
        var arguments = new XamlType[name.TypeArguments.Count];
        for (var i = 0; i < arguments.Length; i++)
        {
            arguments[i] = ResolveTypeName(name.TypeArguments[i]);
        }

        return ResolveType(ExpandLocalNamespace(name.Namespace), name.Name, arguments, false);
    }

    /// <summary>Resolves a type, retaining a schema-backed unknown descriptor when necessary.</summary>
    /// <param name="ns">The namespace URI.</param>
    /// <param name="name">The local or qualified schema name.</param>
    /// <param name="arguments">The type or markup arguments.</param>
    /// <param name="extension">Whether extension-name suffix lookup is enabled.</param>
    /// <returns>The parsed or resolved result.</returns>
    private XamlType ResolveType(string ns, string name, XamlType[] arguments, bool extension)
    {
        var type = extension ? _schema.GetXamlType(ns, $"{name}Extension", arguments) : null;
        if (type?.IsVisibleTo(_settings.LocalAssembly) == false)
        {
            type = null;
        }

        type ??= _schema.GetXamlType(ns, name, arguments);
        if (type?.IsVisibleTo(_settings.LocalAssembly) == false)
        {
            type = null;
        }

        return type ?? new XamlType(ns, name, arguments.Length == 0 ? null : arguments, _schema);
    }

    /// <summary>Resolves directives, attached members, normal members and unknown members.</summary>
    /// <param name="owner">The schema type that owns the member.</param>
    /// <param name="ns">The namespace URI.</param>
    /// <param name="name">The local or qualified schema name.</param>
    /// <param name="isRoot">Whether the object is the document root.</param>
    /// <returns>The parsed or resolved result.</returns>
    private XamlMember ResolveMember(XamlType owner, string ns, string name, bool isRoot)
    {
        var directive = _schema.GetXamlDirective(ns, name);
        if (directive is not null)
        {
            return directive;
        }

        var dot = name.IndexOf('.', StringComparison.Ordinal);
        if (dot >= 0)
        {
            return ResolveDottedMember(owner, ns, name, dot, isRoot);
        }

        return NamespaceMatchesType(owner, ns)
            ? VisibleMember(owner, name, isRoot) ?? new XamlMember(name, owner, false)
            : new XamlDirective(ns, name);
    }

    /// <summary>Resolves a member with root-only protected access when configured.</summary>
    /// <param name="owner">The schema type that owns the member.</param>
    /// <param name="name">The local or qualified schema name.</param>
    /// <param name="isRoot">Whether the object is the document root.</param>
    /// <returns>The parsed or resolved result.</returns>
    private XamlMember VisibleMember(XamlType owner, string name, bool isRoot)
    {
        var member = owner.GetMember(name);
        Type accessingType = isRoot && _settings.AllowProtectedMembersOnRoot ? owner.UnderlyingType : null;
        return member is not null && (member.IsWriteVisibleTo(_settings.LocalAssembly, accessingType) ||
            ((member.IsReadOnly || member.Type?.IsUsableAsReadOnly == true) && member.IsReadVisibleTo(_settings.LocalAssembly, accessingType)))
            ? member
            : null;
    }

    /// <summary>Qualifies a local CLR namespace using the supplied local assembly.</summary>
    /// <param name="ns">The namespace URI.</param>
    /// <returns>The parsed or resolved result.</returns>
    private string ExpandLocalNamespace(string ns) =>
        _settings.LocalAssembly is not null &&
        ns.StartsWith("clr-namespace:", StringComparison.Ordinal) &&
        !ns.Contains(";assembly=", StringComparison.Ordinal)
            ? $"{ns};assembly={_settings.LocalAssembly.FullName}"
            : ns;

    /// <summary>Creates a public node with optional source coordinates.</summary>
    /// <param name="kind">The node kind.</param>
    /// <param name="data">The node payload.</param>
    /// <param name="location">The physical XML source location.</param>
    /// <returns>The parsed or resolved result.</returns>
    private XamlBufferNode Node(XamlNodeType kind, object data, XmlLocation location) =>
        new(kind, data, lineNumber: HasLineInfo ? location.Line : 0, linePosition: HasLineInfo ? location.Position : 0);

    /// <summary>Tests whether compatibility processing suppresses an attribute.</summary>
    /// <param name="attribute">The captured source attribute.</param>
    /// <param name="scope">The lexical namespace and compatibility scope.</param>
    /// <returns>True if the requested condition holds.</returns>
    private bool IgnoreAttribute(XmlAttributeToken attribute, XmlScope scope) =>
        !_settings.SkipXmlCompatibilityProcessing && (attribute.Namespace == CompatibilityNamespace || scope.IsIgnorable(attribute.Namespace));

    /// <summary>Advances to the next XAML-relevant XML token.</summary>
    private void Advance()
    {
        while (_xml.Read())
        {
            _location = Location();
            if (TryScanToken())
            {
                return;
            }
        }

        _location = Location();
        _token = new XmlToken { Location = _location };
    }

    /// <summary>Captures one relevant token or suppresses a physical XML wrapper.</summary>
    /// <returns>True if the requested condition holds.</returns>
    private bool TryScanToken()
    {
        var kind = _xml.NodeType;
        if (kind == XmlNodeType.Element)
        {
            var next = CaptureStart();
            if (SkipCompatibilityElement(next))
            {
                return false;
            }

            _token = next;
            return true;
        }

        if (SkipPhysicalToken(kind))
        {
            return false;
        }

        _token = new XmlToken
        {
            Kind = kind,
            Name = _xml.LocalName,
            Namespace = _xml.NamespaceURI,
            Value = _xml.Value,
            Location = _location,
            Depth = _xml.Depth,
        };
        return true;
    }

    /// <summary>Tests whether a non-start token is formatting or compatibility syntax.</summary>
    /// <param name="kind">The node kind.</param>
    /// <returns>True if the requested condition holds.</returns>
    private bool SkipPhysicalToken(XmlNodeType kind)
    {
        if (kind == XmlNodeType.EndElement && !_settings.SkipXmlCompatibilityProcessing && SkipCompatibilityEnd())
        {
            return true;
        }

        if (kind == XmlNodeType.Whitespace && _scopes.GetValueOrDefault(_xml.Depth - 1)?.PreserveSpace != true)
        {
            return true;
        }

        return !IsTextKind(kind) && kind != XmlNodeType.EndElement;
    }

    /// <summary>Suppresses the physical closing tag of a compatibility wrapper.</summary>
    /// <returns>True when the closing tag does not appear in the XAML stream.</returns>
    private bool SkipCompatibilityEnd()
    {
        if (_processContentEnds.Remove(_xml.Depth))
        {
            return true;
        }

        if (_xml.NamespaceURI != CompatibilityNamespace)
        {
            return false;
        }

        _ = _alternateContent.Remove(_xml.Depth);
        return true;
    }

    /// <summary>Processes compatibility-only start elements and suppresses their wrappers.</summary>
    /// <param name="next">The captured opening XML token.</param>
    /// <returns>True if the requested condition holds.</returns>
    private bool SkipCompatibilityElement(XmlToken next)
    {
        if (_settings.SkipXmlCompatibilityProcessing)
        {
            return false;
        }

        if (next.Scope.IsIgnorable(next.Namespace))
        {
            if (next.Scope.ShouldProcessContent(next.Namespace, next.Name))
            {
                if (!next.IsEmpty)
                {
                    _ = _processContentEnds.Add(next.Depth);
                }

                return true;
            }

            SkipElement();
            return true;
        }

        if (next.Namespace != CompatibilityNamespace)
        {
            return false;
        }

        if (next.Name == "AlternateContent")
        {
            _alternateContent[next.Depth] = false;
        }
        else if (next.Name is "Choice" or "Fallback")
        {
            ProcessCompatibilityChoice(next);
        }
        else
        {
            throw CompatibilityError($"Unrecognized Compatibility element '{next.Name}'.", next.Location);
        }

        return true;
    }

    /// <summary>Selects the first supported choice or fallback within alternate content.</summary>
    /// <param name="next">The captured opening XML token.</param>
    private void ProcessCompatibilityChoice(XmlToken next)
    {
        var parentDepth = next.Depth - 1;
        var selected = _alternateContent.GetValueOrDefault(parentDepth);
        var supported = next.Name == "Fallback" || ChoiceSupported(next);
        if (selected || !supported)
        {
            SkipElement();
            return;
        }

        _alternateContent[parentDepth] = true;
    }

    /// <summary>Captures a start tag, its source attributes and lexical scope.</summary>
    /// <returns>The parsed or resolved result.</returns>
    private XmlToken CaptureStart()
    {
        var parent = _scopes.GetValueOrDefault(_xml.Depth - 1);
        var scope = new XmlScope(parent) { PreserveSpace = parent?.PreserveSpace ?? _settings.XmlSpacePreserve };
        var token = new XmlToken
        {
            Kind = XmlNodeType.Element,
            Name = _xml.LocalName,
            Namespace = _xml.NamespaceURI,
            Location = _location,
            IsEmpty = _xml.IsEmptyElement,
            Depth = _xml.Depth,
            BaseUri = _xml.BaseURI,
            Scope = scope,
        };
        if (_xml is IXmlNamespaceResolver resolver)
        {
            foreach (var item in resolver.GetNamespacesInScope(XmlNamespaceScope.All))
            {
                scope.SetNamespace(item.Key, item.Value);
            }
        }

        ReadAttributes(token);
        ReadMustUnderstand(token);
        ReadIgnorableNamespaces(token);
        ReadProcessContent(token);
        _scopes[token.Depth] = scope;
        return token;
    }

    /// <summary>Captures attributes in source order and updates their lexical bindings.</summary>
    /// <param name="token">The captured XML token.</param>
    private void ReadAttributes(XmlToken token)
    {
        if (!_xml.MoveToFirstAttribute())
        {
            return;
        }

        do
        {
            var attribute = CaptureAttribute();
            token.Attributes.Add(attribute);
            if (attribute.IsNamespace)
            {
                token.Scope.SetNamespace(attribute.Prefix == XmlnsPrefix ? attribute.Name : string.Empty, attribute.Value);
            }
            else if (attribute.Namespace == XmlNamespace && attribute.Name == "space")
            {
                token.Scope.PreserveSpace = attribute.Value == "preserve";
            }
        }
        while (_xml.MoveToNextAttribute());

        _ = _xml.MoveToElement();
    }

    /// <summary>Captures the current physical XML attribute.</summary>
    /// <returns>The parsed or resolved result.</returns>
    private XmlAttributeToken CaptureAttribute() => new()
    {
        Name = _xml.LocalName,
        Namespace = _xml.NamespaceURI,
        Prefix = _xml.Prefix,
        Value = _xml.Value,
        Location = Location(),
        IsNamespace = _xml.NamespaceURI == XmlnsNamespace,
    };

    /// <summary>Resolves ignorable prefix names in the captured lexical scope.</summary>
    /// <param name="token">The captured XML token.</param>
    private void ReadIgnorableNamespaces(XmlToken token)
    {
        if (_settings.SkipXmlCompatibilityProcessing)
        {
            return;
        }

        var ignorable = token.Attributes.Find(static attribute => attribute.Namespace == CompatibilityNamespace && attribute.Name == "Ignorable");
        if (ignorable is null)
        {
            return;
        }

        foreach (var prefix in SplitPrefixes(ignorable.Value))
        {
            if (prefix.Length == 0)
            {
                continue;
            }

            var ns = RequiredNamespace(token.Scope, prefix, ignorable.Location);
            token.Scope.AddLocalIgnorable(ns);
            if (!NamespaceSupported(ns))
            {
                token.Scope.AddIgnorable(ns);
            }
        }
    }

    /// <summary>Validates that every namespace named by MustUnderstand is recognized.</summary>
    /// <param name="token">The captured XML token.</param>
    private void ReadMustUnderstand(XmlToken token)
    {
        if (_settings.SkipXmlCompatibilityProcessing)
        {
            return;
        }

        var attribute = token.Attributes.Find(static item => item.Namespace == CompatibilityNamespace && item.Name == "MustUnderstand");
        if (attribute is null)
        {
            return;
        }

        foreach (var prefix in SplitPrefixes(attribute.Value))
        {
            if (prefix.Length == 0)
            {
                continue;
            }

            var ns = RequiredNamespace(token.Scope, prefix, attribute.Location);
            if (!NamespaceSupported(ns))
            {
                throw CompatibilityError($"MustUnderstand namespace '{ns}' is not supported.", attribute.Location);
            }
        }
    }

    /// <summary>Parses scoped ProcessContent element names and validates their ignorable namespaces.</summary>
    /// <param name="token">The captured XML token.</param>
    private void ReadProcessContent(XmlToken token)
    {
        if (_settings.SkipXmlCompatibilityProcessing)
        {
            return;
        }

        var attribute = token.Attributes.Find(static item => item.Namespace == CompatibilityNamespace && item.Name == "ProcessContent");
        if (attribute is null)
        {
            return;
        }

        foreach (var pair in attribute.Value.Trim().Split(' '))
        {
            if (pair.Length == 0)
            {
                continue;
            }

            var colon = pair.IndexOf(':');
            if (colon <= 0 || colon >= pair.Length - 1 || colon != pair.LastIndexOf(':'))
            {
                throw CompatibilityError("ProcessContent contains an invalid namespace and element pair.", attribute.Location);
            }

            var prefix = pair[..colon];
            var name = pair[(colon + 1)..];
            var ns = RequiredNamespace(token.Scope, prefix, attribute.Location);

            if (name != "*")
            {
                try
                {
                    _ = XmlConvert.VerifyName(name);
                }
                catch (XmlException)
                {
                    throw CompatibilityError($"'{pair}' is not a valid XML name.", attribute.Location);
                }
            }

            token.Scope.AddProcessContent(ns, name, attribute.Location);
        }

        token.Scope.VerifyProcessContent(attribute.Location);
    }

    /// <summary>Tests whether a compatibility choice's namespace requirements are met.</summary>
    /// <param name="token">The captured XML token.</param>
    /// <returns>True if the requested condition holds.</returns>
    private bool ChoiceSupported(XmlToken token)
    {
        var requires = token.Attributes.Find(static attribute => attribute.Name == "Requires" && attribute.Namespace.Length == 0)
            ?? throw CompatibilityError("Choice must contain a Requires attribute.", token.Location);

        foreach (var prefix in requires.Value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (!NamespaceSupported(RequiredNamespace(token.Scope, prefix, token.Location)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Tests whether the schema recognizes a namespace used by compatibility rules.</summary>
    /// <param name="ns">The namespace URI.</param>
    /// <returns>True if the requested condition holds.</returns>
    private bool NamespaceSupported(string ns)
    {
        if (ns is XmlNamespace or XmlnsNamespace or XmlSchemaInstanceNamespace or CompatibilityNamespace)
        {
            return true;
        }

        return (_settings.LocalAssembly is not null &&
            XamlSchemaContext.TryParseClrNamespace(ns, out _, out string assemblyName) && string.IsNullOrEmpty(assemblyName)) ||
            _schema.TryGetCompatibleXamlNamespace(ns, out _);
    }

    /// <summary>Consumes an ignored element without closing or replacing the input reader.</summary>
    private void SkipElement()
    {
        if (_xml.IsEmptyElement)
        {
            return;
        }

        var depth = _xml.Depth;
        while (_xml.Read())
        {
            if (_xml.NodeType == XmlNodeType.EndElement && _xml.Depth == depth)
            {
                return;
            }
        }
    }

    /// <summary>Gets the current XML line coordinates independently of the public setting.</summary>
    /// <returns>The parsed or resolved result.</returns>
    private XmlLocation Location() => _xml is IXmlLineInfo info && info.HasLineInfo() ? new(info.LineNumber, info.LinePosition) : default;

    /// <summary>Resolves a qualified property name against its declaring type.</summary>
    /// <param name="owner">The schema type that owns the member.</param>
    /// <param name="ns">The namespace URI.</param>
    /// <param name="name">The local or qualified schema name.</param>
    /// <param name="dot">The position separating declaring type and member name.</param>
    /// <param name="isRoot">Whether the object is the document root.</param>
    /// <returns>The parsed or resolved result.</returns>
    private XamlMember ResolveDottedMember(XamlType owner, string ns, string name, int dot, bool isRoot)
    {
        var declaring = ResolveType(ExpandLocalNamespace(ns), name[..dot], [], false);
        name = name[(dot + 1)..];
        return declaring.Equals(owner) || IsBaseType(owner, declaring)
            ? VisibleMember(owner, name, isRoot) ?? new XamlMember(name, owner, false)
            : declaring.GetAttachableMember(name) ?? new XamlMember(name, declaring, true);
    }

    /// <summary>Tests whether a namespace denotes an instance member of the owner.</summary>
    /// <param name="owner">The schema type that owns the member.</param>
    /// <param name="ns">The namespace URI.</param>
    /// <returns>True if the requested condition holds.</returns>
    private bool NamespaceMatchesType(XamlType owner, string ns)
    {
        if (ns.Length == 0)
        {
            return true;
        }

        var expanded = ExpandLocalNamespace(ns);
        foreach (var candidate in owner.GetXamlNamespaces())
        {
            if (candidate == expanded)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Rejects ordinary attributes on property elements at read time.</summary>
    /// <param name="start">The captured opening XML token.</param>
    private void ValidatePropertyAttributes(XmlToken start)
    {
        foreach (var attribute in start.Attributes)
        {
            if (!PropertyAttributeAllowed(attribute, start.Scope))
            {
                throw Unexpected("ATTRIBUTE", "NonemptyPropertyElement ::= . PROPERTYELEMENT Content? ENDTAG.");
            }
        }
    }

    /// <summary>Tests whether a property-element attribute is permitted by the settings.</summary>
    /// <param name="attribute">The captured source attribute.</param>
    /// <param name="scope">The lexical namespace and compatibility scope.</param>
    /// <returns>True if the requested condition holds.</returns>
    private bool PropertyAttributeAllowed(XmlAttributeToken attribute, XmlScope scope) =>
        attribute.IsNamespace || IgnoreAttribute(attribute, scope) ||
        (_settings.IgnoreUidsOnPropertyElements && attribute.Namespace == XamlLanguage.Xaml2006Namespace && attribute.Name == "Uid");

    /// <summary>Emits scalar or collection contents within a nonempty property element.</summary>
    /// <param name="start">The captured opening XML token.</param>
    /// <param name="member">The schema member to emit.</param>
    /// <param name="owner">The type owning the property element.</param>
    /// <param name="isRoot">Whether the property belongs to the document root.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> PropertyContent(XmlToken start, XamlMember member, XamlType owner, bool isRoot)
    {
        var collection = IsCollection(member.Type) && HasContent() && !IsExplicitCollectionValue(member, owner, isRoot);
        if (collection)
        {
            yield return Node(XamlNodeType.GetObject, null, _token.Location);
            yield return Node(XamlNodeType.StartMember, XamlLanguage.Items, _token.Location);
        }

        while (HasContent())
        {
            foreach (var node in ParseContent(start.Scope.PreserveSpace))
            {
                yield return node;
            }

            SkipWhitespace(start.Scope.PreserveSpace);
        }

        if (!collection)
        {
            yield break;
        }

        yield return Node(XamlNodeType.EndMember, null, _token.Location);
        yield return Node(XamlNodeType.EndObject, null, _token.Location);
    }

    /// <summary>Checks whether a property element supplies its writable collection as an object value.</summary>
    /// <param name="member">The property receiving the collection.</param>
    /// <param name="owner">The type owning the property element.</param>
    /// <param name="isRoot">Whether the property belongs to the document root.</param>
    /// <returns>Whether the next element is a collection value rather than an item.</returns>
    private bool IsExplicitCollectionValue(XamlMember member, XamlType owner, bool isRoot)
    {
        Type accessingType = isRoot && _settings.AllowProtectedMembersOnRoot ? owner.UnderlyingType : null;
        if (!member.IsWriteVisibleTo(_settings.LocalAssembly, accessingType) || _token.Kind != XmlNodeType.Element)
        {
            return false;
        }

        var valueType = ResolveObjectType(_token);
        return valueType.CanAssignTo(member.Type) ||
            (valueType.IsMarkupExtension && valueType != XamlLanguage.Array && !_token.HasAttribute(XamlLanguage.Xaml2006Namespace, "Key"));
    }

    /// <summary>Emits one implicit member and its scalar, object or collection content.</summary>
    /// <param name="type">The schema type being read.</param>
    /// <param name="preserveSpace">Whether XML whitespace is preserved.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> ParseImplicitContent(XamlType type, bool preserveSpace)
    {
        var member = IsCollection(type)
            ? XamlLanguage.Items
            : type.ContentProperty ?? XamlLanguage.Initialization;
        var collection = member == XamlLanguage.Items || IsCollection(member.Type);
        var getObject = collection && member != XamlLanguage.Items;
        yield return Node(XamlNodeType.StartMember, member, _token.Location);
        if (getObject)
        {
            yield return Node(XamlNodeType.GetObject, null, _token.Location);
            yield return Node(XamlNodeType.StartMember, XamlLanguage.Items, _token.Location);
        }

        do
        {
            foreach (var node in ParseContent(preserveSpace))
            {
                yield return node;
            }

            SkipWhitespace(preserveSpace);
        }
        while (CanContinueCollection(collection));

        if (getObject)
        {
            yield return Node(XamlNodeType.EndMember, null, _token.Location);
            yield return Node(XamlNodeType.EndObject, null, _token.Location);
        }

        yield return Node(XamlNodeType.EndMember, null, _token.Location);
    }

    /// <summary>Tests whether the current token can begin content.</summary>
    /// <returns>True if the requested condition holds.</returns>
    private bool HasContent() => _token.Kind is not XmlNodeType.EndElement and not XmlNodeType.None;

    /// <summary>Consumes formatting whitespace outside preserved text.</summary>
    /// <param name="preserveSpace">Whether XML whitespace is preserved.</param>
    private void SkipWhitespace(bool preserveSpace)
    {
        while (!preserveSpace && IsWhitespace(_token))
        {
            Advance();
        }
    }

    /// <summary>Emits the settings preamble before the source attributes.</summary>
    /// <param name="start">The captured opening XML token.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> RootPreamble(XmlToken start)
    {
        var baseUri = _settings.BaseUri?.ToString();
        if (string.IsNullOrEmpty(baseUri) && !start.HasAttribute(XmlNamespace, "base"))
        {
            baseUri = start.BaseUri;
        }

        (XamlMember Member, string Value)[] directives =
        [
            (XamlLanguage.Space, _settings.XmlSpacePreserve ? "preserve" : null),
            (XamlLanguage.Lang, _settings.XmlLang),
            (XamlLanguage.Base, baseUri),
        ];
        foreach (var (member, value) in directives)
        {
            if (string.IsNullOrEmpty(value))
            {
                continue;
            }

            foreach (var node in ScalarMember(member, value, start.Location))
            {
                yield return node;
            }
        }
    }

    /// <summary>Emits source attribute members and their literal or markup values.</summary>
    /// <param name="start">The captured opening XML token.</param>
    /// <param name="type">The schema type being read.</param>
    /// <param name="isRoot">Whether the object is the document root.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> AttributeMembers(XmlToken start, XamlType type, bool isRoot)
    {
        foreach (var attribute in start.Attributes)
        {
            if (SkipObjectAttribute(attribute, start.Scope))
            {
                continue;
            }

            var member = ResolveMember(type, AttributeNamespace(attribute, start.Scope), attribute.Name, isRoot);
            yield return Node(XamlNodeType.StartMember, member, attribute.Location);
            foreach (var node in attribute.ExpandedValue ?? AttributeValue(attribute.Value, start.Scope, attribute.Location))
            {
                yield return node;
            }

            yield return Node(XamlNodeType.EndMember, null, attribute.Location);
            if (attribute.BufferError is not null)
            {
                yield return new XamlBufferNode(isEof: true);
            }
        }
    }

    /// <summary>Tests whether an attribute is represented outside ordinary member nodes.</summary>
    /// <param name="attribute">The captured source attribute.</param>
    /// <param name="scope">The lexical namespace and compatibility scope.</param>
    /// <returns>True if the requested condition holds.</returns>
    private bool SkipObjectAttribute(XmlAttributeToken attribute, XmlScope scope) =>
        attribute.IsNamespace || IgnoreAttribute(attribute, scope) || IsTypeArguments(attribute);

    /// <summary>Tests whether an implicit collection can consume the next token.</summary>
    /// <param name="collection">Whether the current member accepts collection items.</param>
    /// <returns>True if the next token belongs to this implicit collection.</returns>
    private bool CanContinueCollection(bool collection) => collection && HasContent() && !IsPropertyElement(_token);

    /// <summary>Emits source namespace declarations before their object.</summary>
    /// <param name="start">The captured opening XML token.</param>
    /// <returns>The namespace declaration nodes in source order.</returns>
    private IEnumerable<XamlBufferNode> NamespaceNodes(XmlToken start)
    {
        foreach (var attribute in start.Attributes)
        {
            if (attribute.IsNamespace)
            {
                var prefix = attribute.Prefix == XmlnsPrefix ? attribute.Name : string.Empty;
                var declaration = new NamespaceDeclaration(ExpandLocalNamespace(attribute.Value), prefix);
                yield return Node(XamlNodeType.NamespaceDeclaration, declaration, attribute.Location);
            }
        }
    }

    /// <summary>A source location independent of the public line-info setting.</summary>
    /// <param name="Line">The physical source line.</param>
    /// <param name="Position">The physical position within the line.</param>
    private readonly record struct XmlLocation(int Line, int Position);

    /// <summary>A single start, end or text token retained during parsing.</summary>
    private sealed class XmlToken
    {
        /// <summary>Gets or sets the physical XML node kind.</summary>
        internal XmlNodeType Kind { get; init; }

        /// <summary>Gets or sets the local XML name.</summary>
        internal string Name { get; init; } = string.Empty;

        /// <summary>Gets or sets the namespace URI.</summary>
        internal string Namespace { get; init; } = string.Empty;

        /// <summary>Gets or sets the text content.</summary>
        internal string Value { get; init; } = string.Empty;

        /// <summary>Gets or sets the XML document's base URI.</summary>
        internal string BaseUri { get; init; } = string.Empty;

        /// <summary>Gets or sets the physical XML depth.</summary>
        internal int Depth { get; init; }

        /// <summary>Gets or sets a value indicating whether the start tag is an empty element.</summary>
        internal bool IsEmpty { get; init; }

        /// <summary>Gets or sets the start of the physical token.</summary>
        internal XmlLocation Location { get; init; }

        /// <summary>Gets or sets the lexical namespace and compatibility scope.</summary>
        internal XmlScope Scope { get; init; }

        /// <summary>Gets or sets the schema type cached during bounded construction read-ahead.</summary>
        internal XamlType ResolvedType { get; set; }

        /// <summary>Gets the attributes in source order.</summary>
        internal List<XmlAttributeToken> Attributes { get; } = [];

        /// <summary>Tests whether this start tag has a qualified attribute.</summary>
        /// <param name="ns">The namespace URI.</param>
        /// <param name="name">The local or qualified schema name.</param>
        /// <returns>The parsed or resolved result.</returns>
        internal bool HasAttribute(string ns, string name) => Attributes.Exists(attribute => attribute.Namespace == ns && attribute.Name == name);
    }

    /// <summary>An XML attribute with its independent source position.</summary>
    private sealed class XmlAttributeToken
    {
        /// <summary>Gets or sets the attribute's local name.</summary>
        internal string Name { get; init; }

        /// <summary>Gets or sets the attribute's prefix.</summary>
        internal string Prefix { get; init; }

        /// <summary>Gets or sets the attribute's namespace URI.</summary>
        internal string Namespace { get; init; }

        /// <summary>Gets or sets the decoded attribute value.</summary>
        internal string Value { get; init; }

        /// <summary>Gets or sets the attribute's physical location.</summary>
        internal XmlLocation Location { get; init; }

        /// <summary>Gets or sets a value indicating whether this is a namespace declaration.</summary>
        internal bool IsNamespace { get; init; }

        /// <summary>Gets or sets the root attribute's markup nodes validated during construction.</summary>
        internal IEnumerable<XamlBufferNode> ExpandedValue { get; set; }

        /// <summary>Gets or sets the buffered markup error that terminates the partial node sequence.</summary>
        internal XamlParseException BufferError { get; set; }
    }

    /// <summary>A lexical namespace resolver retained across scanner lookahead.</summary>
    private sealed class XmlScope : IXamlNamespaceResolver
    {
        /// <summary>The enclosing compatibility scope used for namespace-specific fallback.</summary>
        private readonly XmlScope _parent;

        /// <summary>The current prefix bindings.</summary>
        private readonly Dictionary<string, NamespaceDeclaration> _namespaces = [with(comparer: StringComparer.Ordinal)];

        /// <summary>The inherited ignorable namespace identifiers.</summary>
        private readonly HashSet<string> _ignorable = [with(comparer: StringComparer.Ordinal)];

        /// <summary>Namespaces declared ignorable directly on this element.</summary>
        private HashSet<string> _localIgnorable;

        /// <summary>ProcessContent rules declared directly on this element.</summary>
        private Dictionary<string, ProcessContentSet> _processContent;

        /// <summary>Initializes a new instance of the <see cref="XmlScope"/> class.</summary>
        /// <param name="parent">The enclosing lexical scope, or null for the document root.</param>
        internal XmlScope(XmlScope parent)
        {
            _parent = parent;
            if (parent is not null)
            {
                foreach (var item in parent._namespaces)
                {
                    _namespaces[item.Key] = item.Value;
                }

                _ignorable.UnionWith(parent._ignorable);
            }

            SetNamespace("xml", XmlNamespace);
            _ = _namespaces.TryAdd(string.Empty, new(string.Empty, string.Empty));
        }

        /// <summary>Gets or sets a value indicating whether XML whitespace is preserved.</summary>
        internal bool PreserveSpace { get; set; }

        /// <inheritdoc/>
        public string GetNamespace(string prefix) =>
            prefix == XmlnsPrefix ? XmlnsNamespace : _namespaces.GetValueOrDefault(prefix)?.Namespace;

        /// <inheritdoc/>
        public IEnumerable<NamespaceDeclaration> GetNamespacePrefixes() => _namespaces.Values;

        /// <summary>Updates one binding within this lexical scope.</summary>
        /// <param name="prefix">The bound namespace prefix.</param>
        /// <param name="value">The namespace URI.</param>
        internal void SetNamespace(string prefix, string value) => _namespaces[prefix] = new(value, prefix);

        /// <summary>Marks one namespace as ignorable in this lexical scope.</summary>
        /// <param name="ns">The namespace URI.</param>
        internal void AddIgnorable(string ns) => _ = _ignorable.Add(ns);

        /// <summary>Marks a namespace as locally declared ignorable, including supported namespaces.</summary>
        /// <param name="ns">The namespace URI.</param>
        internal void AddLocalIgnorable(string ns) => _ = (_localIgnorable ??= [with(comparer: StringComparer.Ordinal)]).Add(ns);

        /// <summary>Tests whether a namespace is ignorable in this lexical scope.</summary>
        /// <param name="ns">The namespace URI.</param>
        /// <returns>True if the namespace is ignorable.</returns>
        internal bool IsIgnorable(string ns) => _ignorable.Contains(ns);

        /// <summary>Adds one ProcessContent element name to its namespace's local rule set.</summary>
        /// <param name="ns">The namespace URI.</param>
        /// <param name="name">The local element name or wildcard.</param>
        /// <param name="location">The attribute source location used for diagnostics.</param>
        internal void AddProcessContent(string ns, string name, XmlLocation location)
        {
            _processContent ??= [with(comparer: StringComparer.Ordinal)];
            ref ProcessContentSet set = ref CollectionsMarshal.GetValueRefOrAddDefault(_processContent, ns, out _);
            set ??= new();
            set.Add(ns, name, location);
        }

        /// <summary>Tests whether this or an eligible parent scope processes the element content.</summary>
        /// <param name="ns">The element namespace URI.</param>
        /// <param name="name">The element local name.</param>
        /// <returns>True when the element is a transparent wrapper.</returns>
        internal bool ShouldProcessContent(string ns, string name)
        {
            return _processContent?.TryGetValue(ns, out var set) == true
                ? set.Contains(name)
                : _parent?.ShouldProcessContent(ns, name) == true;
        }

        /// <summary>Checks that every ProcessContent namespace was declared ignorable on this element.</summary>
        /// <param name="location">The ProcessContent attribute source location.</param>
        internal void VerifyProcessContent(XmlLocation location)
        {
            if (_processContent is null)
            {
                return;
            }

            foreach (var ns in _processContent.Keys)
            {
                if (_localIgnorable?.Contains(ns) != true)
                {
                    throw CompatibilityError($"ProcessContent namespace '{ns}' is not declared Ignorable at this scope.", location);
                }
            }
        }
    }

    /// <summary>Stores ProcessContent names with the markup compatibility duplicate rules.</summary>
    private sealed class ProcessContentSet
    {
        /// <summary>The explicitly named elements.</summary>
        private readonly HashSet<string> _names = [with(comparer: StringComparer.Ordinal)];

        /// <summary>Whether every element name in the namespace is selected.</summary>
        private bool _all;

        /// <summary>Adds one name, rejecting duplicate and mixed wildcard declarations.</summary>
        /// <param name="ns">The namespace URI.</param>
        /// <param name="name">The local element name or wildcard.</param>
        /// <param name="location">The attribute source location used for diagnostics.</param>
        internal void Add(string ns, string name, XmlLocation location)
        {
            if (Contains(name))
            {
                var detail = name == "*" ? $"duplicate wildcard for '{ns}'" : $"duplicate element '{name}' in '{ns}'";
                throw CompatibilityError($"ProcessContent contains a {detail}.", location);
            }

            if (name == "*")
            {
                if (_names.Count != 0)
                {
                    throw CompatibilityError($"ProcessContent wildcard cannot be combined with names in '{ns}'.", location);
                }

                _all = true;
                return;
            }

            _ = _names.Add(name);
        }

        /// <summary>Tests whether a name or wildcard has already been declared.</summary>
        /// <param name="name">The local element name or wildcard.</param>
        /// <returns>True if the name matches this set.</returns>
        internal bool Contains(string name) => _all || _names.Contains(name);
    }
}
