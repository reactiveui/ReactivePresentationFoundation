// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.XamlSchemaTypesAot.Tests;

/// <summary>A generic type discovered through a direct XamlType constructor.</summary>
/// <typeparam name="T">The generic argument.</typeparam>
public sealed class ConstructorGenerated<T>
{
    /// <summary>Gets or sets a fixture value.</summary>
    public T Value { get; set; } = default!;
}
