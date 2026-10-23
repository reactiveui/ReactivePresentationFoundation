// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Markup compatibility rules adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Xml;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Implements markup compatibility wrapper grammar.</summary>
internal sealed partial class XamlXmlParser
{
    /// <summary>The diagnostic for a block without a Choice.</summary>
    private const string ChoiceRequiredMessage = "AlternateContent must contain a Choice element.";

    /// <summary>Cached mappings for XML namespace identifiers, including unsupported callback results.</summary>
    private readonly Dictionary<string, string> _namespaceMap = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Namespaces whose compatibility callback has succeeded.</summary>
    private readonly HashSet<string> _knownNamespaces = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Namespaces that currently subsume another namespace.</summary>
    private readonly HashSet<string> _subsumingNamespaces = [with(comparer: StringComparer.Ordinal)];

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

    /// <summary>Parses qualified compatibility item names using their shared directive grammar.</summary>
    /// <param name="attribute">The captured compatibility attribute.</param>
    /// <param name="scope">The lexical namespace scope.</param>
    /// <param name="directive">The directive name used in diagnostics.</param>
    /// <returns>The namespace and local-name pairs.</returns>
    private static IEnumerable<(string Namespace, string Name)> ParseCompatibilityPairs(XmlAttributeToken attribute, XmlScope scope, string directive)
    {
        foreach (var pair in attribute.Value.Trim().Split(' '))
        {
            if (pair.Length == 0)
            {
                continue;
            }

            var colon = pair.IndexOf(':');
            if (colon <= 0 || colon >= pair.Length - 1 || colon != pair.LastIndexOf(':'))
            {
                var detail = directive == ProcessContentDirective
                    ? "ProcessContent contains an invalid namespace and element pair."
                    : $"{directive} contains an invalid namespace and item pair.";
                throw CompatibilityError(detail, attribute.Location);
            }

            var prefix = pair[..colon];
            var name = pair[(colon + 1)..];
            var ns = RequiredNamespace(scope, prefix, attribute.Location);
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

            yield return (ns, name);
        }
    }

    /// <summary>Parses scoped ProcessContent element names and validates their ignorable namespaces.</summary>
    /// <param name="token">The captured XML token.</param>
    /// <param name="attribute">The captured ProcessContent attribute.</param>
    private static void ReadProcessContent(XmlToken token, XmlAttributeToken attribute)
    {
        foreach (var (ns, name) in ParseCompatibilityPairs(attribute, token.Scope, ProcessContentDirective))
        {
            token.Scope.AddProcessContent(ns, name, attribute.Location);
        }
    }

    /// <summary>Validates the locally declared preserve directive items.</summary>
    /// <param name="token">The captured XML token.</param>
    /// <param name="attribute">The captured preserve attribute.</param>
    private static void ReadPreserveItems(XmlToken token, XmlAttributeToken attribute)
    {
        string directive = attribute.Name;
        foreach (var (ns, name) in ParseCompatibilityPairs(attribute, token.Scope, directive))
        {
            if (directive == PreserveElementsDirective)
            {
                token.Scope.AddPreserveElement(ns, name, attribute.Location);
            }
            else
            {
                token.Scope.AddPreserveAttribute(ns, name, attribute.Location);
            }
        }
    }

    /// <summary>Counts source attributes that remain visible after compatibility filtering.</summary>
    /// <param name="token">The compatibility element.</param>
    /// <returns>The number of exposed attributes.</returns>
    private static int ExposedAttributeCount(XmlToken token)
    {
        var count = 0;
        foreach (var attribute in token.Attributes)
        {
            if (!token.IgnoredCompatibilityAttributes.Contains(attribute))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Rechecks attributes preceding a newly encountered Ignorable declaration.</summary>
    /// <param name="token">The captured XML token.</param>
    /// <param name="position">The Ignorable attribute position.</param>
    private static void RecomputePriorIgnoredAttributes(XmlToken token, int position)
    {
        token.IgnoredCompatibilityAttributes.Clear();
        for (var index = 0; index < position; index++)
        {
            var attribute = token.Attributes[index];
            if (attribute.RawNamespace == CompatibilityNamespace || token.Scope.IsIgnorable(attribute.RawNamespace))
            {
                _ = token.IgnoredCompatibilityAttributes.Add(attribute);
            }
        }
    }

    /// <summary>Tests whether a namespace has predefined compatibility support.</summary>
    /// <param name="ns">The namespace URI.</param>
    /// <returns>Whether the namespace is predefined.</returns>
    private static bool IsPredefinedNamespace(string ns) =>
        ns is XmlNamespace or XmlnsNamespace or XmlSchemaInstanceNamespace or CompatibilityNamespace;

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
            Namespace = MapNamespace(_xml.NamespaceURI),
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

    /// <summary>Captures a start tag, its source attributes and lexical scope.</summary>
    /// <returns>The parsed or resolved result.</returns>
    private XmlToken CaptureStart()
    {
        var parent = _scopes.GetValueOrDefault(_xml.Depth - 1);
        var scope = new XmlScope(parent, MapNamespace) { PreserveSpace = parent?.PreserveSpace ?? _settings.XmlSpacePreserve };
        var token = new XmlToken
        {
            Kind = XmlNodeType.Element,
            Name = _xml.LocalName,
            Namespace = MapNamespace(_xml.NamespaceURI),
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
        if (token.Namespace != CompatibilityNamespace)
        {
            ReadCompatibilityAttributes(token);
        }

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
                token.Scope.SetNamespace(attribute.Prefix == XmlnsPrefix ? attribute.Name : string.Empty, _xml.Value);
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
        Namespace = MapNamespace(_xml.NamespaceURI),
        RawNamespace = _xml.NamespaceURI,
        Prefix = _xml.Prefix,
        Value = _xml.NamespaceURI == XmlnsNamespace ? MapNamespace(_xml.Value) : _xml.Value,
        Location = Location(),
        IsNamespace = _xml.NamespaceURI == XmlnsNamespace,
    };

    /// <summary>Resolves ignorable prefix names in the captured lexical scope.</summary>
    /// <param name="token">The captured XML token.</param>
    /// <param name="ignorable">The captured Ignorable attribute.</param>
    private void ReadIgnorableNamespaces(XmlToken token, XmlAttributeToken ignorable)
    {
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
    /// <param name="attribute">The captured MustUnderstand attribute.</param>
    private void ReadMustUnderstand(XmlToken token, XmlAttributeToken attribute)
    {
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

    /// <summary>Processes compatibility attributes in source order before verifying their scope.</summary>
    /// <param name="token">The captured XML token.</param>
    private void ReadCompatibilityAttributes(XmlToken token)
    {
        if (_settings.SkipXmlCompatibilityProcessing || token.Attributes.Count == 0)
        {
            return;
        }

        for (var index = 0; index < token.Attributes.Count; index++)
        {
            ProcessCompatibilityAttribute(token, token.Attributes[index], index);
        }

        XmlLocation location = token.Attributes[^1].Location;
        token.Scope.VerifyProcessContent(location);
        token.Scope.VerifyPreserveItems(location);
    }

    /// <summary>Applies compatibility handling to one captured attribute.</summary>
    /// <param name="token">The captured XML token.</param>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="position">The attribute's source position.</param>
    private void ProcessCompatibilityAttribute(XmlToken token, XmlAttributeToken attribute, int position)
    {
        var ignored = IgnoreAttribute(attribute, token.Scope);
        if (attribute.Namespace == CompatibilityNamespace)
        {
            ReadCompatibilityAttribute(token, attribute);
            if (attribute.Name == "Ignorable" && token.IgnoredCompatibilityAttributes.Count < position)
            {
                RecomputePriorIgnoredAttributes(token, position);
            }
        }

        if (!ignored)
        {
            return;
        }

        _ = token.IgnoredCompatibilityAttributes.Add(attribute);
    }

    /// <summary>Dispatches one recognized compatibility attribute or reports an unknown name.</summary>
    /// <param name="token">The captured XML token.</param>
    /// <param name="attribute">The compatibility attribute to process.</param>
    private void ReadCompatibilityAttribute(XmlToken token, XmlAttributeToken attribute)
    {
        if (attribute.Name == "MustUnderstand")
        {
            ReadMustUnderstand(token, attribute);
        }
        else if (attribute.Name == "Ignorable")
        {
            token.Scope.HasCompatibilityScope = true;
            ReadIgnorableNamespaces(token, attribute);
        }
        else if (attribute.Name == ProcessContentDirective)
        {
            token.Scope.HasCompatibilityScope = true;
            ReadProcessContent(token, attribute);
        }
        else if (attribute.Name is PreserveElementsDirective or PreserveAttributesDirective)
        {
            token.Scope.HasCompatibilityScope = true;
            ReadPreserveItems(token, attribute);
        }
        else
        {
            throw CompatibilityError($"Unrecognized Compatibility attribute '{attribute.Name}'.", attribute.Location);
        }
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

        var mapped = MapNamespace(ns);
        return mapped is not null && _knownNamespaces.Contains(mapped);
    }

    /// <summary>Maps one namespace URI through the schema compatibility rules.</summary>
    /// <param name="ns">The source namespace URI.</param>
    /// <returns>The namespace URI after compatibility substitution.</returns>
    private string MapNamespace(string ns)
    {
        if (_settings.SkipXmlCompatibilityProcessing)
        {
            return ns;
        }

        if (_namespaceMap.TryGetValue(ns, out var mapped))
        {
            // A null entry is the canonical negative cache: unsupported namespaces
            // remain visible as themselves, and their support callback is not repeated.
            return mapped ?? ns;
        }

        if (IsPredefinedNamespace(ns))
        {
            _ = _knownNamespaces.Add(ns);
            _namespaceMap[ns] = ns;
            return ns;
        }

        if (!TryGetReplacementNamespace(ns, out var replacement))
        {
            _namespaceMap[ns] = null;
            return ns;
        }

        _ = _knownNamespaces.Add(ns);
        return ResolveReplacementNamespace(ns, replacement);
    }

    /// <summary>Consults the local assembly or schema for a namespace replacement.</summary>
    /// <param name="ns">The source namespace URI.</param>
    /// <param name="replacement">The replacement URI.</param>
    /// <returns>Whether the namespace is supported.</returns>
    private bool TryGetReplacementNamespace(string ns, out string replacement)
    {
        if (_settings.LocalAssembly is not null &&
            XamlSchemaContext.TryParseClrNamespace(ns, out var clrNamespace, out var assemblyName) &&
            string.IsNullOrEmpty(assemblyName))
        {
            replacement = $"clr-namespace:{clrNamespace};assembly={_settings.LocalAssembly.FullName}";
            return true;
        }

        var supported = _schema.TryGetCompatibleXamlNamespace(ns, out replacement);
        replacement ??= string.Empty;
        return supported;
    }

    /// <summary>Resolves a supported namespace replacement and checks for cycles.</summary>
    /// <param name="ns">The source namespace URI.</param>
    /// <param name="replacement">The replacement URI.</param>
    /// <returns>The final replacement URI.</returns>
    private string ResolveReplacementNamespace(string ns, string replacement)
    {
        if (string.IsNullOrEmpty(replacement) || ns == replacement)
        {
            _namespaceMap[ns] = ns;
            return ns;
        }

        if (!_namespaceMap.TryGetValue(replacement, out var resolved))
        {
            // A known namespace without a map is currently being resolved recursively.
            if (_knownNamespaces.Contains(replacement))
            {
                throw CompatibilityError($"Circular namespace compatibility mapping involving '{replacement}'.", Location());
            }

            resolved = MapNamespace(replacement);
        }

        DeclareNamespaceCompatibility(resolved, ns);
        return resolved;
    }

    /// <summary>Registers a subsuming namespace and updates existing chains to the newest URI.</summary>
    /// <param name="newNamespace">The namespace that subsumes the old namespace.</param>
    /// <param name="oldNamespace">The namespace being subsumed.</param>
    private void DeclareNamespaceCompatibility(string newNamespace, string oldNamespace)
    {
        if (newNamespace != oldNamespace)
        {
            _ = _subsumingNamespaces.Add(newNamespace);
            if (_namespaceMap.TryGetValue(newNamespace, out var newest))
            {
                newNamespace = newest;
            }

            if (_subsumingNamespaces.Contains(oldNamespace))
            {
                var keysToUpdate = new List<string>();
                foreach (var pair in _namespaceMap)
                {
                    if (pair.Value == oldNamespace)
                    {
                        keysToUpdate.Add(pair.Key);
                    }
                }

                foreach (var key in keysToUpdate)
                {
                    _namespaceMap[key] = newNamespace;
                }
            }
        }

        _namespaceMap[oldNamespace] = newNamespace;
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

    /// <summary>Suppresses the physical closing tag of a compatibility wrapper.</summary>
    /// <returns>True when the closing tag does not appear in the XAML stream.</returns>
    private bool SkipCompatibilityEnd()
    {
        _ = _alternateContentMasks.Remove(_xml.Depth);
        if (_processContentEnds.Remove(_xml.Depth))
        {
            _ = _delegatedAlternateContent.Remove(_xml.Depth);
            return true;
        }

        if (_alternateContentBranches.Remove(_xml.Depth, out var branchState))
        {
            branchState.BranchActive = false;
            return true;
        }

        if (MapNamespace(_xml.NamespaceURI) != CompatibilityNamespace)
        {
            return false;
        }

        return !_alternateContent.Remove(_xml.Depth, out var state) || state.ChoiceSeen
            ? true
            : throw CompatibilityError(ChoiceRequiredMessage, _location);
    }

    /// <summary>Processes compatibility-only start elements and suppresses their wrappers.</summary>
    /// <param name="next">The captured opening XML token.</param>
    /// <returns>True when this physical element is omitted.</returns>
    private bool SkipCompatibilityElement(XmlToken next)
    {
        if (_settings.SkipXmlCompatibilityProcessing)
        {
            return false;
        }

        if (next.Namespace != CompatibilityNamespace && next.Scope.IsIgnorable(next.Namespace))
        {
            return SkipIgnorableElement(next);
        }

        if (next.Namespace != CompatibilityNamespace)
        {
            ProcessOrdinaryElement(next);
            return false;
        }

        if (next.Name == "AlternateContent")
        {
            return HandleAlternateContentStart(next);
        }

        if (next.Name is "Choice" or "Fallback")
        {
            ProcessCompatibilityBranch(next);
            return true;
        }

        throw CompatibilityError($"Unrecognized Compatibility element '{next.Name}'.", next.Location);
    }

    /// <summary>Tracks compatibility scope boundaries for an ordinary element.</summary>
    /// <param name="token">The captured element.</param>
    private void ProcessOrdinaryElement(XmlToken token)
    {
        var processContent = token.Scope.ShouldProcessContent(token.Namespace, token.Name);
        if (!token.IsEmpty && token.Scope.HasCompatibilityScope && !processContent)
        {
            _ = _alternateContentMasks.Add(token.Depth);
        }

        var parentState = FindDirectAlternateContent(token.Depth - 1);
        if (parentState?.BranchActive != false || token.Scope.HasCompatibilityScope || processContent)
        {
            return;
        }

        throw CompatibilityError("AlternateContent may contain only Choice or Fallback elements.", token.Location);
    }

    /// <summary>Skips an ignorable element or delegates its content transparently.</summary>
    /// <param name="token">The ignorable element.</param>
    /// <returns>Always true because the wrapper is omitted.</returns>
    private bool SkipIgnorableElement(XmlToken token)
    {
        if (!token.Scope.ShouldProcessContent(token.Namespace, token.Name))
        {
            SkipElement();
            return true;
        }

        if (token.IsEmpty)
        {
            return true;
        }

        _ = _processContentEnds.Add(token.Depth);
        var delegated = FindDirectAlternateContent(token.Depth - 1);
        if (delegated is null)
        {
            return true;
        }

        _delegatedAlternateContent[token.Depth] = delegated;

        return true;
    }

    /// <summary>Validates and records an AlternateContent start tag.</summary>
    /// <param name="token">The AlternateContent element.</param>
    /// <returns>True because the wrapper is omitted.</returns>
    private bool HandleAlternateContentStart(XmlToken token)
    {
        var directParentState = FindDirectAlternateContent(token.Depth - 1);
        var enclosingState = FindAlternateContent(token.Depth - 1);
        if (directParentState?.BranchActive == false ||
            (directParentState is null && enclosingState?.BranchActive == false))
        {
            throw CompatibilityError("AlternateContent may not be a direct child of AlternateContent.", token.Location);
        }

        if (token.IsEmpty)
        {
            throw CompatibilityError(ChoiceRequiredMessage, token.Location);
        }

        ReadCompatibilityAttributes(token);
        _alternateContent[token.Depth] = new();
        return true;
    }

    /// <summary>Validates and selects one Choice or Fallback branch.</summary>
    /// <param name="token">The captured branch element.</param>
    private void ProcessCompatibilityBranch(XmlToken token)
    {
        var state = FindDirectAlternateContent(token.Depth - 1) ??
            throw CompatibilityError($"{token.Name} must be a child of AlternateContent.", token.Location);

        if (token.Name == "Choice")
        {
            ProcessChoice(token, state);
        }
        else
        {
            ProcessFallback(token, state);
        }
    }

    /// <summary>Validates a Choice and selects it when all required namespaces are supported.</summary>
    /// <param name="token">The Choice element.</param>
    /// <param name="state">Its enclosing alternate-content state.</param>
    private void ProcessChoice(XmlToken token, AlternateContentState state)
    {
        var requires = ValidateChoice(token, state);
        if (state.ChoiceTaken)
        {
            SkipElement();
            return;
        }

        if (AreRequiredNamespacesSupported(requires, token))
        {
            state.ChoiceTaken = true;
            SetBranchState(token, state);
            return;
        }

        SkipElement();
    }

    /// <summary>Validates Choice structure and records that the branch was encountered.</summary>
    /// <param name="token">The Choice element.</param>
    /// <param name="state">Its enclosing alternate-content state.</param>
    /// <returns>The required namespace prefixes.</returns>
    private XmlAttributeToken ValidateChoice(XmlToken token, AlternateContentState state)
    {
        if (state.FallbackSeen)
        {
            throw CompatibilityError("Choice cannot occur after Fallback.", token.Location);
        }

        var requires = token.Attributes.Find(static attribute => attribute.Name == "Requires" && attribute.Namespace.Length == 0) ??
            throw CompatibilityError("Choice must contain a Requires attribute.", token.Location);
        if (requires.Value.Length == 0)
        {
            throw CompatibilityError("Requires attribute may not be empty.", token.Location);
        }

        ReadCompatibilityAttributes(token);
        if (ExposedAttributeCount(token) != 1)
        {
            throw CompatibilityError("Choice may contain only a Requires attribute.", token.Location);
        }

        state.ChoiceSeen = true;
        return requires;
    }

    /// <summary>Tests whether every nonempty required prefix names a supported namespace.</summary>
    /// <param name="requires">The Choice Requires attribute.</param>
    /// <param name="token">The Choice element and its lexical scope.</param>
    /// <returns>True when all required namespaces are supported.</returns>
    private bool AreRequiredNamespacesSupported(XmlAttributeToken requires, XmlToken token)
    {
        var found = false;
        foreach (var prefix in SplitPrefixes(requires.Value))
        {
            if (prefix.Length == 0)
            {
                continue;
            }

            found = true;
            if (!NamespaceSupported(RequiredNamespace(token.Scope, prefix, token.Location)))
            {
                return false;
            }
        }

        return found ? true : throw CompatibilityError("Requires attribute may not be empty.", token.Location);
    }

    /// <summary>Validates the unique Fallback and selects it when no Choice was selected.</summary>
    /// <param name="token">The Fallback element.</param>
    /// <param name="state">Its enclosing alternate-content state.</param>
    private void ProcessFallback(XmlToken token, AlternateContentState state)
    {
        if (!state.ChoiceSeen)
        {
            throw CompatibilityError(ChoiceRequiredMessage, token.Location);
        }

        if (state.FallbackSeen)
        {
            throw CompatibilityError("AlternateContent may contain only one Fallback element.", token.Location);
        }

        state.FallbackSeen = true;
        ReadCompatibilityAttributes(token);
        if (ExposedAttributeCount(token) != 0)
        {
            throw CompatibilityError("Fallback may not contain exposed attributes.", token.Location);
        }

        if (state.ChoiceTaken)
        {
            SkipElement();
            return;
        }

        SetBranchState(token, state);
    }

    /// <summary>Marks a nonempty selected branch as the active logical content scope.</summary>
    /// <param name="token">The selected Choice or Fallback element.</param>
    /// <param name="state">Its enclosing alternate-content state.</param>
    private void SetBranchState(XmlToken token, AlternateContentState state)
    {
        if (token.IsEmpty)
        {
            return;
        }

        state.BranchActive = true;
        _alternateContentBranches[token.Depth] = state;
    }

    /// <summary>Finds the nearest still-open alternate-content state at a shallower depth.</summary>
    /// <param name="depth">The physical parent depth.</param>
    /// <returns>The enclosing state, if present.</returns>
    private AlternateContentState FindAlternateContent(int depth)
    {
        while (depth >= 0)
        {
            if (_alternateContentMasks.Contains(depth))
            {
                return null;
            }

            if (_alternateContent.TryGetValue(depth, out var state))
            {
                return state;
            }

            if (_delegatedAlternateContent.TryGetValue(depth, out state))
            {
                return state;
            }

            depth--;
        }

        return null;
    }

    /// <summary>Finds state attached directly to this parent or through transparent wrappers.</summary>
    /// <param name="depth">The physical parent depth.</param>
    /// <returns>The direct alternate-content state, if present.</returns>
    private AlternateContentState FindDirectAlternateContent(int depth)
    {
        return _alternateContent.GetValueOrDefault(depth) ?? _delegatedAlternateContent.GetValueOrDefault(depth);
    }

    /// <summary>Stores grammar facts for one AlternateContent element.</summary>
    private sealed class AlternateContentState
    {
        /// <summary>Gets or sets whether at least one Choice was encountered.</summary>
        internal bool ChoiceSeen { get; set; }

        /// <summary>Gets or sets whether a supported Choice was selected.</summary>
        internal bool ChoiceTaken { get; set; }

        /// <summary>Gets or sets whether a Fallback was encountered.</summary>
        internal bool FallbackSeen { get; set; }

        /// <summary>Gets or sets whether a selected branch is currently exposing content.</summary>
        internal bool BranchActive { get; set; }
    }
}
