// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>A schema type used by the generator fixture.</summary>
public sealed class XamlType
{
    /// <summary>Initializes a new instance of the <see cref="XamlType"/> class.</summary>
    public XamlType() { }

    /// <summary>Initializes a new instance of the <see cref="XamlType"/> class from a CLR type.</summary>
    /// <param name="underlyingType">The CLR type.</param>
    /// <param name="schemaContext">The schema context.</param>
    public XamlType(Type underlyingType, XamlSchemaContext schemaContext)
    {
        ArgumentNullException.ThrowIfNull(underlyingType);
        ArgumentNullException.ThrowIfNull(schemaContext);
    }

    /// <summary>Gets a placeholder value.</summary>
    public bool Value => true;
}
