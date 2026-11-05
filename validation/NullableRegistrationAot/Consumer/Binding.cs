// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Data;

/// <summary>Minimal sentinel used by the linked converter.</summary>
public sealed class Binding
{
    /// <summary>Gets the sentinel for an unchanged value.</summary>
    public static object DoNothing { get; } = new();

    /// <summary>Gets or sets the source in the registration fixture.</summary>
    public object? Source { get; set; }
}
