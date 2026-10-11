// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.XamlSchemaTypesAot.Tests;

/// <summary>A fixture type whose constructed identities are explicitly registered.</summary>
/// <typeparam name="T">The generic argument.</typeparam>
public sealed class Sample<T>
{
    /// <summary>Gets or sets a value of the generic argument type.</summary>
    public T Value { get; set; } = default!;
}
