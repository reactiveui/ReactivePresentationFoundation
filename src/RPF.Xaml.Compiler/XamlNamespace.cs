// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Identifies an XML namespace by its URI, with the empty URI meaning no namespace.</summary>
/// <param name="uri">The namespace URI, or null for no namespace.</param>
internal readonly struct XamlNamespace(string? uri) : IEquatable<XamlNamespace>
{
    /// <summary>Gets the namespace that has no URI.</summary>
    internal static XamlNamespace None => default;

    /// <summary>Gets the namespace URI, or an empty string when there is no namespace.</summary>
    internal string NamespaceName => uri ?? string.Empty;

    /// <summary>Wraps a URI string as a namespace.</summary>
    /// <param name="uri">The namespace URI.</param>
    public static implicit operator XamlNamespace(string uri) => new(uri);

    /// <summary>Qualifies a local name with a namespace.</summary>
    /// <param name="namespace">The namespace.</param>
    /// <param name="localName">The local name.</param>
    /// <returns>The qualified name.</returns>
    public static XamlName operator +(XamlNamespace @namespace, string localName) => new(@namespace.NamespaceName, localName);

    /// <summary>Compares two namespaces for URI equality.</summary>
    /// <param name="left">The first namespace.</param>
    /// <param name="right">The second namespace.</param>
    /// <returns>Whether both namespaces have the same URI.</returns>
    public static bool operator ==(XamlNamespace left, XamlNamespace right) => left.Equals(right);

    /// <summary>Compares two namespaces for URI inequality.</summary>
    /// <param name="left">The first namespace.</param>
    /// <param name="right">The second namespace.</param>
    /// <returns>Whether the namespaces have different URIs.</returns>
    public static bool operator !=(XamlNamespace left, XamlNamespace right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(XamlNamespace other) => string.Equals(NamespaceName, other.NamespaceName, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is XamlNamespace other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => NamespaceName.GetHashCode(StringComparison.Ordinal);

    /// <inheritdoc/>
    public override string ToString() => NamespaceName;
}
