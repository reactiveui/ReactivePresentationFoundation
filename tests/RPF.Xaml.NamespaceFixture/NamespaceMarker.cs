// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.NamespaceFixture;

/// <summary>Supplies an isolated assembly for explicit XAML assembly-path loading tests.</summary>
public sealed class NamespaceMarker
{
    /// <summary>Gets or sets a value when the namespace fixture is instantiated by a reader.</summary>
    public string Value { get; set; } = string.Empty;
}
