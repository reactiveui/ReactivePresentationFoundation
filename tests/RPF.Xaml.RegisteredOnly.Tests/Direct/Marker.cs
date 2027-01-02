// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.XamlSchemaTypesAot.Tests.Direct;

/// <summary>A fixture type whose vector appears directly in a namespace manifest.</summary>
public sealed class Marker
{
    /// <summary>Gets or sets a fixture value.</summary>
    public string Value { get; set; } = string.Empty;
}
