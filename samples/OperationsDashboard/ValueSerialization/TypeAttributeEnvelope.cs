// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace SerializerContext;

/// <summary>Supplies a type-level attribute for the serialization showcase.</summary>
[Description("Original")]
public sealed class TypeAttributeEnvelope
{
    /// <summary>Gets or sets a sample value.</summary>
    public string Value { get; set; } = string.Empty;
}
