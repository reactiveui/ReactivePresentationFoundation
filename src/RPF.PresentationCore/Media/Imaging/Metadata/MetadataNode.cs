// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Media.Imaging;

/// <summary>Owns the ordered metadata entries of one block.</summary>
internal sealed class MetadataNode
{
    /// <summary>Gets the ordered entries, keyed by block name or bracketed item identifier.</summary>
    internal Dictionary<string, object> Values { get; } = [with(comparer: StringComparer.OrdinalIgnoreCase)];

    /// <summary>Gets or sets the WIC short name of the block, or null when the owner supplies it.</summary>
    internal string? Format { get; set; }

    /// <summary>Builds the identifier of an item addressed by a numeric identifier.</summary>
    /// <param name="type">The WIC identifier type, such as <c>ushort</c>.</param>
    /// <param name="id">The numeric identifier.</param>
    /// <returns>The bracketed identifier.</returns>
    internal static string ItemKey(string type, long id) => string.Create(CultureInfo.InvariantCulture, $"{{{type}={id}}}");

    /// <summary>Builds the identifier of an item addressed by a string identifier.</summary>
    /// <param name="name">The string identifier.</param>
    /// <returns>The bracketed identifier.</returns>
    internal static string StringKey(string name) => $"{{str={name}}}";

    /// <summary>Adds a block, numbering repeated names as <c>name[1]</c>, <c>name[2]</c>.</summary>
    /// <param name="name">The block name.</param>
    /// <param name="block">The block.</param>
    internal void AddBlock(string name, MetadataNode block)
    {
        block.Format ??= name;
        var key = name;
        for (var index = 1; Values.ContainsKey(key); index++)
        {
            key = string.Create(CultureInfo.InvariantCulture, $"{name}[{index}]");
        }

        Values.Add(key, block);
    }

    /// <summary>Adds an item unless an item with the same identifier already exists.</summary>
    /// <param name="key">The item identifier.</param>
    /// <param name="value">The item value.</param>
    internal void AddItem(string key, object value) => _ = Values.TryAdd(key, value);

    /// <summary>Copies a block and every nested block without sharing mutable dictionaries.</summary>
    /// <returns>The independent block.</returns>
    internal MetadataNode Copy()
    {
        var result = new MetadataNode { Format = Format };
        foreach (var (name, value) in Values)
        {
            result.Values.Add(name, value is MetadataNode child ? child.Copy() : value);
        }

        return result;
    }
}
