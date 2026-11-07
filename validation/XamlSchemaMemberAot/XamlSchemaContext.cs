// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>A schema context used by the generator fixture.</summary>
public class XamlSchemaContext
{
    /// <summary>Gets a schema type for the specified CLR type.</summary>
    /// <param name="type">The CLR type.</param>
    /// <returns>A placeholder schema type.</returns>
    public virtual XamlType GetXamlType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return new();
    }
}
