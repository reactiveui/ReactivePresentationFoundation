// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.XamlSchemaTypesAot.Tests.Mapped;

/// <summary>A fixture type that only the generated namespace registration makes known to the schema.</summary>
public sealed class MappedSample
{
    /// <summary>Gets or sets a fixture value.</summary>
    public string Value { get; set; } = string.Empty;
}
