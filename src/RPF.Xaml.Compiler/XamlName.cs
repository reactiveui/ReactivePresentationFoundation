// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>A namespace-qualified XML name.</summary>
/// <param name="NamespaceName">The namespace URI, or an empty string for no namespace.</param>
/// <param name="LocalName">The unprefixed local name.</param>
internal readonly record struct XamlName(string NamespaceName, string LocalName)
{
    /// <summary>Gets the name's namespace.</summary>
    public XamlNamespace Namespace => new(NamespaceName);

    /// <summary>Treats a plain string as a name without a namespace.</summary>
    /// <param name="localName">The local name.</param>
    public static implicit operator XamlName(string localName) => new(string.Empty, localName);

    /// <summary>Formats the name as <c>{namespace}local</c>, or just the local name without a namespace.</summary>
    /// <returns>The formatted name.</returns>
    public override string ToString() => NamespaceName.Length == 0 ? LocalName : $"{{{NamespaceName}}}{LocalName}";

    /// <summary>Creates a qualified name.</summary>
    /// <param name="localName">The local name.</param>
    /// <param name="namespaceName">The namespace URI.</param>
    /// <returns>The qualified name.</returns>
    internal static XamlName Get(string localName, string namespaceName) => new(namespaceName, localName);
}
