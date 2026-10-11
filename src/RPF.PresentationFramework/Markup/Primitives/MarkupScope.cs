// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/MarkupWriter.cs.
#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Tracks the namespace prefixes and the xml:space state that are visible at one element of the output.</summary>
internal sealed class MarkupScope
{
    /// <summary>The scope of the parent element, or null for the root.</summary>
    private readonly MarkupScope _containingScope;

    /// <summary>The xml:space="preserve" state set by this scope, or null when it inherits.</summary>
    private bool? _xmlnsSpacePreserve;

    /// <summary>The prefix of each namespace declared in this scope.</summary>
    private Dictionary<string, string> _uriToPrefix;

    /// <summary>The namespace of each prefix declared in this scope.</summary>
    private Dictionary<string, string> _prefixToUri;

    /// <summary>Initializes a new instance of the <see cref="MarkupScope"/> class.</summary>
    /// <param name="containingScope">The scope of the parent element, or null.</param>
    internal MarkupScope(MarkupScope containingScope) => _containingScope = containingScope;

    /// <summary>Gets or sets a value indicating whether whitespace is preserved in this scope.</summary>
    internal bool XmlnsSpacePreserve
    {
        get => _xmlnsSpacePreserve ?? (_containingScope?.XmlnsSpacePreserve == true);
        set => _xmlnsSpacePreserve = value;
    }

    /// <summary>Gets a value indicating whether this scope is the top of a space preservation scope.</summary>
    internal bool IsTopOfSpacePreservationScope => _containingScope is null || (_xmlnsSpacePreserve is { } preserve && preserve != _containingScope.XmlnsSpacePreserve);

    /// <summary>Gets the namespace declarations made in this scope.</summary>
    /// <returns>The prefix and URI pairs.</returns>
    internal IEnumerable<KeyValuePair<string, string>> EnumerateLocalMappings()
    {
        if (_uriToPrefix is null)
        {
            yield break;
        }

        foreach (var mapping in _uriToPrefix)
        {
            yield return new KeyValuePair<string, string>(mapping.Value, mapping.Key);
        }
    }

    /// <summary>Gets the prefix that is bound to a namespace.</summary>
    /// <param name="uri">The namespace URI.</param>
    /// <returns>The prefix, or null when the namespace is not declared.</returns>
    internal string GetPrefixOf(string uri)
    {
        return _uriToPrefix?.TryGetValue(uri, out var result) == true ? result : _containingScope?.GetPrefixOf(uri);
    }

    /// <summary>Gets the namespace that is bound to a prefix.</summary>
    /// <param name="prefix">The prefix.</param>
    /// <returns>The namespace URI, or null when the prefix is not declared.</returns>
    internal string GetUriOf(string prefix)
    {
        return _prefixToUri?.TryGetValue(prefix, out var result) == true ? result : _containingScope?.GetUriOf(prefix);
    }

    /// <summary>Declares a prefix for a namespace in this scope.</summary>
    /// <param name="prefix">The prefix.</param>
    /// <param name="uri">The namespace URI.</param>
    internal void RecordMapping(string prefix, string uri)
    {
        _uriToPrefix ??= [];
        _prefixToUri ??= [];
        _uriToPrefix[uri] = prefix;
        _prefixToUri[prefix] = uri;
    }

    /// <summary>Makes every type in a sequence addressable with a prefix.</summary>
    /// <param name="types">The types, or null.</param>
    internal void MakeAddressable(IEnumerable<Type> types)
    {
        if (types is null)
        {
            return;
        }

        foreach (var type in types)
        {
            _ = MakeAddressable(type);
        }
    }

    /// <summary>Makes a type addressable with a prefix.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The namespace URI of the type.</returns>
    internal string MakeAddressable(Type type) => MakeAddressable(MarkupNamespaceCache.GetNamespaceUriFor(type));

    /// <summary>Makes a namespace addressable with a prefix, declaring a new one when needed.</summary>
    /// <param name="uri">The namespace URI.</param>
    /// <returns>The same namespace URI, which is bound to a prefix on return.</returns>
    internal string MakeAddressable(string uri)
    {
        if (GetPrefixOf(uri) is not null)
        {
            return uri;
        }

        var basePrefix = MarkupNamespaceCache.GetDefaultPrefixFor(uri);
        var prefix = basePrefix;
        for (var i = 0; GetUriOf(prefix) is not null; i++)
        {
            prefix = string.Concat(basePrefix, i.ToString(Globalization.CultureInfo.InvariantCulture));
        }

        RecordMapping(prefix, uri);
        return uri;
    }
}
