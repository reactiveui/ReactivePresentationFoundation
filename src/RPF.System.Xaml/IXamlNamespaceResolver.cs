// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Provides namespace mappings available to a XAML operation.</summary>
public interface IXamlNamespaceResolver
{
    /// <summary>Gets the namespace associated with the specified prefix.</summary>
    /// <param name="prefix">The prefix to resolve.</param>
    /// <returns>The namespace associated with the prefix.</returns>
#nullable disable annotations
    string GetNamespace(string prefix);
#nullable restore annotations

    /// <summary>Gets the namespace declarations available to the operation.</summary>
    /// <returns>The available namespace declarations.</returns>
#nullable disable annotations
    IEnumerable<NamespaceDeclaration> GetNamespacePrefixes();
#nullable restore annotations
}
