// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Markup compatibility rules adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Runtime.InteropServices;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Retains lexical namespace bindings and compatibility declaration sets.</summary>
internal sealed partial class XamlXmlParser
{
    /// <summary>A lexical namespace resolver retained across scanner lookahead.</summary>
    private sealed class XmlScope : IXamlNamespaceResolver
    {
        /// <summary>Maps a physical namespace URI when a binding is resolved.</summary>
        private readonly Func<string, string> _mapNamespace;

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

        /// <summary>Preserved element names declared directly on this element.</summary>
        private Dictionary<string, PreserveItemSet> _preserveElements;

        /// <summary>Preserved attribute names declared directly on this element.</summary>
        private Dictionary<string, PreserveItemSet> _preserveAttributes;

        /// <summary>Initializes a new instance of the <see cref="XmlScope"/> class.</summary>
        /// <param name="parent">The enclosing lexical scope, or null for the document root.</param>
        /// <param name="mapNamespace">Maps physical namespace URIs to their compatible identifiers.</param>
        internal XmlScope(XmlScope parent, Func<string, string> mapNamespace)
        {
            _parent = parent;
            _mapNamespace = mapNamespace;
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

        /// <summary>Gets or sets the local XML whitespace mode declared on this element.</summary>
        internal bool? XmlSpaceOverride { get; set; }

        /// <summary>Gets or sets whether a local compatibility directive opened a nested MC scope.</summary>
        internal bool HasCompatibilityScope { get; set; }

        /// <inheritdoc/>
        public string GetNamespace(string prefix)
        {
            if (prefix == XmlnsPrefix)
            {
                return XmlnsNamespace;
            }

            return _namespaces.TryGetValue(prefix, out var declaration)
                ? _mapNamespace(declaration.Namespace)
                : null;
        }

        /// <inheritdoc/>
        public IEnumerable<NamespaceDeclaration> GetNamespacePrefixes()
        {
            foreach (var declaration in _namespaces.Values)
            {
                yield return new(_mapNamespace(declaration.Namespace), declaration.Prefix);
            }
        }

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

        /// <summary>Adds one preserved element name to its namespace's local rule set.</summary>
        /// <param name="ns">The namespace URI.</param>
        /// <param name="name">The local element name or wildcard.</param>
        /// <param name="location">The attribute source location used for diagnostics.</param>
        internal void AddPreserveElement(string ns, string name, XmlLocation location) => AddPreserveItem(ref _preserveElements, ns, name, location, PreserveElementsDirective);

        /// <summary>Adds one preserved attribute name to its namespace's local rule set.</summary>
        /// <param name="ns">The namespace URI.</param>
        /// <param name="name">The local attribute name or wildcard.</param>
        /// <param name="location">The attribute source location used for diagnostics.</param>
        internal void AddPreserveAttribute(string ns, string name, XmlLocation location) => AddPreserveItem(ref _preserveAttributes, ns, name, location, PreserveAttributesDirective);

        /// <summary>Checks that every preserve namespace was declared ignorable on this element.</summary>
        /// <param name="location">The preserve attribute source location.</param>
        internal void VerifyPreserveItems(XmlLocation location)
        {
            VerifyPreserveNamespaces(_preserveElements, location);
            VerifyPreserveNamespaces(_preserveAttributes, location);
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

        /// <summary>Adds a preserve rule to the selected local directive set.</summary>
        /// <param name="items">The directive-specific rule sets.</param>
        /// <param name="ns">The namespace URI.</param>
        /// <param name="name">The local name or wildcard.</param>
        /// <param name="location">The attribute source location.</param>
        /// <param name="directive">The preserve directive name.</param>
        private static void AddPreserveItem(ref Dictionary<string, PreserveItemSet> items, string ns, string name, XmlLocation location, string directive)
        {
            items ??= [with(comparer: StringComparer.Ordinal)];
            ref PreserveItemSet set = ref CollectionsMarshal.GetValueRefOrAddDefault(items, ns, out _);
            set ??= new();
            set.Add(ns, name, location, directive);
        }

        /// <summary>Validates each namespace in a local preserve rule set.</summary>
        /// <param name="items">The directive-specific rule sets.</param>
        /// <param name="location">The attribute source location.</param>
        private void VerifyPreserveNamespaces(Dictionary<string, PreserveItemSet> items, XmlLocation location)
        {
            if (items is null)
            {
                return;
            }

            foreach (var ns in items.Keys)
            {
                if (_localIgnorable?.Contains(ns) != true)
                {
                    throw CompatibilityError($"Preserve namespace '{ns}' is not declared Ignorable at this scope.", location);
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

    /// <summary>Stores preserve names with the markup compatibility duplicate rules.</summary>
    private sealed class PreserveItemSet
    {
        /// <summary>The explicitly named elements or attributes.</summary>
        private readonly HashSet<string> _names = [with(comparer: StringComparer.Ordinal)];

        /// <summary>Whether every name in the namespace is selected.</summary>
        private bool _all;

        /// <summary>Adds one name, rejecting duplicates and mixed wildcard declarations.</summary>
        /// <param name="ns">The namespace URI.</param>
        /// <param name="name">The local name or wildcard.</param>
        /// <param name="location">The attribute source location.</param>
        /// <param name="directive">The preserve directive name.</param>
        internal void Add(string ns, string name, XmlLocation location, string directive)
        {
            if (_all || _names.Contains(name))
            {
                var detail = name == "*" ? $"duplicate wildcard for '{ns}'" : $"duplicate name '{name}' in '{ns}'";
                throw CompatibilityError($"{directive} contains a {detail}.", location);
            }

            if (name == "*")
            {
                if (_names.Count != 0)
                {
                    throw CompatibilityError($"{directive} wildcard cannot be combined with names in '{ns}'.", location);
                }

                _all = true;
                return;
            }

            _ = _names.Add(name);
        }
    }
}
