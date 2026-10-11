// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Resolves a XAML type name using the namespace context of a markup consumer.</summary>
public interface IXamlTypeResolver
{
    /// <summary>Resolves a name with an optional XML namespace prefix.</summary>
    /// <param name="qualifiedTypeName">The type name in the current XAML namespace context.</param>
    /// <returns>The resolved CLR type.</returns>
#nullable disable annotations
    Type Resolve(string qualifiedTypeName);
#nullable restore annotations
}
