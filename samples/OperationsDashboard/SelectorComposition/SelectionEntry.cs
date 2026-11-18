// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace SelectorCompositionSample;

/// <summary>Provides data that can be shared without sharing visual container instances.</summary>
/// <param name="id">The stable selected-value key.</param>
/// <param name="name">The visible label.</param>
/// <param name="description">The selected tab's detailed content.</param>
public sealed class SelectionEntry(int id, string name, string description)
{
    /// <summary>Gets the stable selected-value key.</summary>
    public int Id { get; } = id;

    /// <summary>Gets the visible label.</summary>
    public string Name { get; } = name;

    /// <summary>Gets the detailed content.</summary>
    public string Description { get; } = description;

    /// <summary>Returns a useful label when a host uses its default text presentation.</summary>
    /// <returns>The visible label.</returns>
    public override string ToString() => Name;
}
