// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Markup compatibility rules adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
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

    /// <summary>The preserve elements markup compatibility directive.</summary>
    private const string PreserveElementsDirective = "PreserveElements";

    /// <summary>The preserve attributes markup compatibility directive.</summary>
    private const string PreserveAttributesDirective = "PreserveAttributes";

    /// <summary>The process content markup compatibility directive.</summary>
    private const string ProcessContentDirective = "ProcessContent";

    /// <summary>The source XML reader; its lifetime belongs to the caller.</summary>
    private readonly XmlReader _xml;

    /// <summary>The schema descriptor authority.</summary>
    private readonly XamlSchemaContext _schema;

    /// <summary>The construction-time settings snapshot.</summary>
    private readonly XamlXmlReaderSettings _settings;

    /// <summary>Namespace and compatibility scopes indexed by XML element depth.</summary>
    private readonly Dictionary<int, XmlScope> _scopes = [];

    /// <summary>Alternate-content grammar state indexed by physical element depth.</summary>
    private readonly Dictionary<int, AlternateContentState> _alternateContent = [];

    /// <summary>Alternate-content states delegated through transparent ProcessContent wrappers.</summary>
    private readonly Dictionary<int, AlternateContentState> _delegatedAlternateContent = [];

    /// <summary>Selected branch depths that delimit delegated content from alternate-content branches.</summary>
    private readonly Dictionary<int, AlternateContentState> _alternateContentBranches = [];

    /// <summary>Element depths whose local MC scope masks enclosing alternate-content state.</summary>
    private readonly HashSet<int> _alternateContentMasks = [];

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
        SkipWhitespace(false);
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
            if (SkipObjectAttribute(attribute, _root.Scope))
            {
                continue;
            }

            var member = ResolveAttributeMember(_root, _root.ResolvedType, attribute, true);
            var text = GetAttributeText(attribute, member);
            if (ShouldBufferMarkup(attribute))
            {
                attribute.ExpandedValue = BufferMarkup(attribute, _root.Scope, text);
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

    /// <summary>Gets the normalized source text used for an object's attribute value.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="member">The schema member resolved for the attribute.</param>
    /// <returns>The normalized attribute text with its leading markup escape removed.</returns>
    private static string GetAttributeText(XmlAttributeToken attribute, XamlMember member)
    {
        if (attribute.AttributeText is not null)
        {
            return attribute.AttributeText;
        }

        var convertCRLFtoLF = member.Name != "UnicodeString" || member.DeclaringType?.Name != "Glyphs";
        var text = new XamlText(true);
        text.Paste(attribute.Value, false, convertCRLFtoLF);
        attribute.AttributeText = text.AttributeText;
        attribute.LooksLikeMarkupExtension = text.LooksLikeAMarkupExtension;
        return attribute.AttributeText;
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
            foreach (var error in PrepareChildAttributes(start, type))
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
        var context = new TextContext(type, null, false) { ForcedToUseConstructor = start.ForcesConstructor };
        while (HasContent())
        {
            if (PrepareWhitespace(context, start.Scope.PreserveSpace))
            {
                continue;
            }

            if (!HasContent())
            {
                yield break;
            }

            bool isProperty = _pendingText is null && IsPropertyElement(_token) && !_token.Attributes.Exists(static attribute => attribute.IsNamespace);
            var nodes = isProperty
                ? ParseProperty(type, start.Depth == _root.Depth, context)
                : ParseImplicitContent(type, start.Scope.PreserveSpace, context);
            foreach (var node in nodes)
            {
                yield return node;
            }

            if (isProperty)
            {
                context.Member = null;
                context.InContainer = false;
                context.PreviousChildType = null;
                context.CurrentlyInContent = false;
            }
            else
            {
                context.Member = null;
                context.InContainer = false;
                context.PreviousChildType = null;
            }
        }
    }

    /// <summary>Emits an explicit property element without treating it as an object.</summary>
    /// <param name="owner">The schema type that owns the member.</param>
    /// <param name="isRoot">Whether the object is the document root.</param>
    /// <param name="ownerContext">The visible parent's active text context.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> ParseProperty(XamlType owner, bool isRoot, TextContext ownerContext)
    {
        var start = _token;
        var member = ResolveMember(owner, start.Namespace, start.Name, isRoot);
        if (!member.IsAttachable)
        {
            ownerContext.ForcedToUseConstructor = true;
        }

        yield return Node(XamlNodeType.StartMember, member, start.Location);
        ValidatePropertyAttributes(start);
        Advance();
        if (start.IsEmpty)
        {
            yield return Node(XamlNodeType.EndMember, null, _token.Location);
            yield break;
        }

        var context = new TextContext(owner, member, false)
        {
            ForcedToUseConstructor = ownerContext.ForcedToUseConstructor,
        };
        _ = PrepareWhitespace(context, start.Scope.PreserveSpace);
        foreach (var node in PropertyContent(start, member, owner, isRoot, context))
        {
            yield return node;
        }

        var end = _token.Location;
        Advance();
        yield return Node(XamlNodeType.EndMember, null, end);
    }

    /// <summary>Emits one nested object or one contiguous text run.</summary>
    /// <param name="preserveSpace">Whether XML whitespace is preserved.</param>
    /// <param name="context">The visible parent's current content context.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> ParseContent(bool preserveSpace, TextContext context)
    {
        if (_pendingText is null && _token.Kind == XmlNodeType.Element)
        {
            var start = _token;
            Advance();
            foreach (var node in ParseObject(start, false))
            {
                yield return node;
            }

            context.PreviousChildType = start.ResolvedType;
            context.CurrentlyInContent = true;
        }
        else
        {
            var text = ReadContentText(preserveSpace, context, out var location);
            var value = TrimSurroundingText(text.Text, context, preserveSpace);
            if (value.Length != 0)
            {
                yield return Node(XamlNodeType.Value, value, location);
            }
        }
    }

    /// <summary>Consumes pending text or accumulates the current contiguous source text.</summary>
    /// <param name="preserveSpace">Whether XML whitespace is preserved.</param>
    /// <param name="context">The visible parent's current content context.</param>
    /// <param name="location">The source location of the text run.</param>
    /// <returns>The accumulated text.</returns>
    private XamlText ReadContentText(bool preserveSpace, TextContext context, out XmlLocation location)
    {
        if (_pendingText is not null)
        {
            var text = _pendingText;
            location = _pendingTextLocation;
            _pendingText = null;
            _pendingTextLocation = default;
            return text;
        }

        location = _token.Location;
        var result = CreateContentText(preserveSpace);
        do
        {
            var token = _token;
            result.Paste(token.Value, !context.CurrentlyInContent);
            if (token.Kind is XmlNodeType.Text or XmlNodeType.CDATA)
            {
                context.CurrentlyInContent = true;
            }

            Advance();
        }
        while (IsText(_token));

        return result;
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
    /// <param name="context">The visible parent's current content context.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> PropertyContent(XmlToken start, XamlMember member, XamlType owner, bool isRoot, TextContext context)
    {
        var collection = IsCollection(member.Type) && HasContent() && !IsExplicitCollectionValue(member, owner, isRoot);
        context.InContainer = collection;
        if (collection)
        {
            yield return Node(XamlNodeType.GetObject, null, CurrentContentLocation);
            yield return Node(XamlNodeType.StartMember, XamlLanguage.Items, CurrentContentLocation);
        }

        while (HasContent())
        {
            foreach (var node in ParseContent(start.Scope.PreserveSpace, context))
            {
                yield return node;
            }

            SkipWhitespace(start.Scope.PreserveSpace, context);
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
        if (_pendingText is not null || !member.IsWriteVisibleTo(_settings.LocalAssembly, accessingType) || _token.Kind != XmlNodeType.Element)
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
    /// <param name="context">The visible parent's current content context.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> ParseImplicitContent(XamlType type, bool preserveSpace, TextContext context)
    {
        var member = IsCollection(type)
            ? XamlLanguage.Items
            : type.ContentProperty ?? XamlLanguage.Initialization;
        var collection = member == XamlLanguage.Items || IsCollection(member.Type);
        var getObject = collection && member != XamlLanguage.Items;
        yield return Node(XamlNodeType.StartMember, member, CurrentContentLocation);
        if (getObject)
        {
            yield return Node(XamlNodeType.GetObject, null, CurrentContentLocation);
            yield return Node(XamlNodeType.StartMember, XamlLanguage.Items, CurrentContentLocation);
        }

        do
        {
            context.Member = member;
            context.InContainer = collection;
            foreach (var node in ParseContent(preserveSpace, context))
            {
                yield return node;
            }

            SkipWhitespace(preserveSpace, context);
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
    private bool HasContent() => _pendingText is not null || _token.Kind is not XmlNodeType.EndElement and not XmlNodeType.None;

    /// <summary>Classifies whitespace following visible content before reading another value.</summary>
    /// <param name="preserveSpace">Whether XML whitespace is preserved.</param>
    /// <param name="context">The visible parent's current content context.</param>
    private void SkipWhitespace(bool preserveSpace, TextContext context)
    {
        if (!IsWhitespace(_token))
        {
            return;
        }

        _ = PrepareWhitespace(context, preserveSpace);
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

            var member = ResolveAttributeMember(start, type, attribute, isRoot);
            if (!member.IsAttachable && !member.IsDirective)
            {
                start.ForcesConstructor = true;
            }

            yield return Node(XamlNodeType.StartMember, member, attribute.Location);
            foreach (var node in ObjectAttributeValue(attribute, member))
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

    /// <summary>Resolves and retains the schema member associated with a source attribute.</summary>
    /// <param name="start">The object whose start tag contains the attribute.</param>
    /// <param name="type">The resolved object type.</param>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="isRoot">Whether the object is the document root.</param>
    /// <returns>The resolved schema member.</returns>
    private XamlMember ResolveAttributeMember(XmlToken start, XamlType type, XmlAttributeToken attribute, bool isRoot) =>
        attribute.ResolvedMember ??= ResolveMember(type, AttributeNamespace(attribute, start.Scope), attribute.Name, isRoot);

    /// <summary>Emits buffered markup or a normalized literal without interpreting its removed escape again.</summary>
    /// <param name="attribute">The prepared source attribute.</param>
    /// <param name="member">The resolved attribute member.</param>
    /// <returns>The expanded markup nodes or one literal value node.</returns>
    private IEnumerable<XamlBufferNode> ObjectAttributeValue(XmlAttributeToken attribute, XamlMember member)
    {
        if (attribute.ExpandedValue is { } nodes)
        {
            foreach (var node in nodes)
            {
                yield return node;
            }
        }
        else
        {
            yield return Node(XamlNodeType.Value, GetAttributeText(attribute, member), attribute.Location);
        }
    }

    /// <summary>Tests whether an implicit collection can consume the next token.</summary>
    /// <param name="collection">Whether the current member accepts collection items.</param>
    /// <returns>True if the next token belongs to this implicit collection.</returns>
    private bool CanContinueCollection(bool collection) =>
        collection && HasContent() && (_pendingText is not null || !IsPropertyElement(_token));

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

        /// <summary>Gets or sets whether a source member forces constructor-based initialization.</summary>
        internal bool ForcesConstructor { get; set; }

        /// <summary>Gets the attributes in source order.</summary>
        internal List<XmlAttributeToken> Attributes { get; } = [];

        /// <summary>Gets compatibility attributes ignored when their source position was scanned.</summary>
        internal HashSet<XmlAttributeToken> IgnoredCompatibilityAttributes { get; } = [];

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

        /// <summary>Gets or sets the physical namespace URI before compatibility substitution.</summary>
        internal string RawNamespace { get; init; }

        /// <summary>Gets or sets the decoded attribute value.</summary>
        internal string Value { get; init; }

        /// <summary>Gets or sets the attribute's physical location.</summary>
        internal XmlLocation Location { get; init; }

        /// <summary>Gets or sets a value indicating whether this is a namespace declaration.</summary>
        internal bool IsNamespace { get; init; }

        /// <summary>Gets or sets the root attribute's markup nodes validated during construction.</summary>
        internal IEnumerable<XamlBufferNode> ExpandedValue { get; set; }

        /// <summary>Gets or sets the schema member resolved for this source attribute.</summary>
        internal XamlMember ResolvedMember { get; set; }

        /// <summary>Gets or sets the normalized attribute text used for object values.</summary>
        internal string AttributeText { get; set; }

        /// <summary>Gets or sets whether normalized source text begins with a markup extension.</summary>
        internal bool LooksLikeMarkupExtension { get; set; }

        /// <summary>Gets or sets the buffered markup error that terminates the partial node sequence.</summary>
        internal XamlParseException BufferError { get; set; }
    }
}
