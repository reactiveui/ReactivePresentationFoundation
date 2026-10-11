// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Stores a XAML namespace and its associated prefix.</summary>
/// <param name="ns">The namespace to retain.</param>
/// <param name="prefix">The prefix to retain.</param>
#nullable disable annotations
public class NamespaceDeclaration(string ns, string prefix)
#nullable restore annotations
{
    /// <summary>The supplied namespace, including a possible null value.</summary>
    private readonly string? _namespace = ns;

    /// <summary>The supplied prefix, including a possible null value.</summary>
    private readonly string? _prefix = prefix;

    /// <summary>Gets the supplied namespace.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST1420",
        Justification = "The explicit getter preserves the canonical public API without a compiler-generated accessor attribute.")]
#nullable disable annotations
    public string Namespace
#nullable restore annotations
    {
        get => _namespace;
    }

    /// <summary>Gets the supplied prefix.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST1420",
        Justification = "The explicit getter preserves the canonical public API without a compiler-generated accessor attribute.")]
#nullable disable annotations
    public string Prefix
#nullable restore annotations
    {
        get => _prefix;
    }
}
